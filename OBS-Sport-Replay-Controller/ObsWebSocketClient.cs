using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace OBS_Sport_Replay_Controller
{
    public sealed class ObsWebSocketClient : IAsyncDisposable, IDisposable
    {
        private const int HelloOpcode = 0;
        private const int IdentifyOpcode = 1;
        private const int IdentifiedOpcode = 2;
        private const int EventOpcode = 5;
        private const int RequestOpcode = 6;
        private const int RequestResponseOpcode = 7;
        private const int ProtocolVersion = 1;
        private const int ReceiveBufferSize = 4096;
        private const int EventSubscriptions = (1 << 12) - 1 | (1 << 17);
        private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(2);
        private static readonly TimeSpan HandshakeTimeout = TimeSpan.FromSeconds(10);

        // Never disposed, so waiting or releasing operations cannot hit an ObjectDisposedException.
        private readonly SemaphoreSlim lifecycleGate = new(1, 1);

        // Guards activeConnection, state and disposed. Never held across an await.
        private readonly object stateLock = new();
        private ConnectionContext? activeConnection;
        private ObsWebSocketConnectionState state = ObsWebSocketConnectionState.Disconnected;
        private bool disposed;
        private long nextConnectionId;

        public event EventHandler<ObsWebSocketConnectionStateChangedEventArgs>? ConnectionStateChanged;
        public event EventHandler<ObsWebSocketEventArgs>? ObsEventReceived;

        public ObsWebSocketConnectionState State
        {
            get
            {
                lock (stateLock)
                {
                    return state;
                }
            }
        }

        public bool IsConnected => State == ObsWebSocketConnectionState.Connected;

        public long ConnectionId
        {
            get
            {
                lock (stateLock)
                {
                    return state == ObsWebSocketConnectionState.Connected ? activeConnection?.Id ?? 0 : 0;
                }
            }
        }

        public long EventRevision
        {
            get
            {
                lock (stateLock)
                {
                    return activeConnection == null ? 0 : Interlocked.Read(ref activeConnection.EventRevision);
                }
            }
        }

        public bool IsSceneCollectionChanging
        {
            get
            {
                lock (stateLock)
                {
                    return activeConnection != null && Volatile.Read(ref activeConnection.SceneCollectionChanging) != 0;
                }
            }
        }

        public async Task<bool> GetSourceActiveAsync(string sourceUuid, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(sourceUuid);
            JsonElement response = await RequestAsync(
                "GetSourceActive",
                new Dictionary<string, object> { ["sourceUuid"] = sourceUuid },
                cancellationToken).ConfigureAwait(false);
            return response.GetProperty("videoActive").GetBoolean();
        }

        public async Task<IReadOnlyList<ObsInput>> GetInputListAsync(CancellationToken cancellationToken = default)
        {
            JsonElement response = await RequestAsync(
                "GetInputList",
                new Dictionary<string, object> { ["inputKind"] = "obs_sport_replay_player" },
                cancellationToken).ConfigureAwait(false);
            if (!response.TryGetProperty("inputs", out JsonElement inputs) || inputs.ValueKind != JsonValueKind.Array)
            {
                throw new JsonException("OBS GetInputList response does not contain an inputs array.");
            }

            List<ObsInput> sources = new();
            foreach (JsonElement input in inputs.EnumerateArray())
            {
                string inputName = input.GetProperty("inputName").GetString()
                    ?? throw new JsonException("OBS inputName is missing.");
                string inputUuid = input.GetProperty("inputUuid").GetString()
                    ?? throw new JsonException("OBS inputUuid is missing.");
                sources.Add(new ObsInput(inputName, inputUuid));
            }

            return sources;
        }

        public async Task SetInputSettingsAsync(
            string inputName,
            string file,
            bool autoPlayLatest,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(inputName);
            ArgumentException.ThrowIfNullOrWhiteSpace(file);

            await RequestAsync(
                "SetInputSettings",
                new Dictionary<string, object>
                {
                    ["inputName"] = inputName,
                    ["inputSettings"] = new Dictionary<string, object>
                    {
                        ["file"] = file,
                        ["auto_play_latest_replay"] = autoPlayLatest
                    },
                    ["overlay"] = true
                },
                cancellationToken).ConfigureAwait(false);
        }

        public async Task TriggerHotkeyByNameAsync(
            string hotkeyName,
            string contextName,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(hotkeyName);
            ArgumentException.ThrowIfNullOrWhiteSpace(contextName);
            await RequestAsync(
                "TriggerHotkeyByName",
                new Dictionary<string, object>
                {
                    ["hotkeyName"] = hotkeyName,
                    ["contextName"] = contextName
                },
                cancellationToken).ConfigureAwait(false);
        }

        public async Task<JsonElement> RequestAsync(
            string requestType,
            IReadOnlyDictionary<string, object>? requestData = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(requestType);
            ThrowIfDisposed();

            string requestId = Guid.NewGuid().ToString("N");
            TaskCompletionSource<JsonElement> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
            ConnectionContext connection;
            lock (stateLock)
            {
                ObjectDisposedException.ThrowIf(disposed, this);
                if (state != ObsWebSocketConnectionState.Connected || activeConnection == null)
                {
                    throw new InvalidOperationException("The OBS WebSocket connection is not connected.");
                }

                connection = activeConnection;
                if (!connection.PendingRequests.TryAdd(requestId, completion))
                {
                    throw new InvalidOperationException("Could not register the OBS WebSocket request.");
                }
            }

            try
            {
                using MemoryStream payload = new();
                using (Utf8JsonWriter writer = new(payload))
                {
                    writer.WriteStartObject();
                    writer.WriteNumber("op", RequestOpcode);
                    writer.WriteStartObject("d");
                    writer.WriteString("requestType", requestType);
                    writer.WriteString("requestId", requestId);
                    if (requestData != null)
                    {
                        writer.WriteStartObject("requestData");
                        foreach (KeyValuePair<string, object> entry in requestData)
                        {
                            WriteRequestValue(writer, entry.Key, entry.Value);
                        }

                        writer.WriteEndObject();
                    }

                    writer.WriteEndObject();
                    writer.WriteEndObject();
                }

                await SendAsync(connection, payload.ToArray(), cancellationToken).ConfigureAwait(false);
                return await completion.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                connection.PendingRequests.TryRemove(requestId, out _);
            }
        }

        private static void WriteRequestValue(Utf8JsonWriter writer, string name, object value)
        {
            switch (value)
            {
                case string stringValue:
                    writer.WriteString(name, stringValue);
                    break;
                case bool boolValue:
                    writer.WriteBoolean(name, boolValue);
                    break;
                case int intValue:
                    writer.WriteNumber(name, intValue);
                    break;
                case long longValue:
                    writer.WriteNumber(name, longValue);
                    break;
                case IReadOnlyDictionary<string, object> objectValues:
                    writer.WriteStartObject(name);
                    foreach (KeyValuePair<string, object> entry in objectValues)
                    {
                        WriteRequestValue(writer, entry.Key, entry.Value);
                    }
                    writer.WriteEndObject();
                    break;
                default:
                    JsonSerializer.Serialize(writer, value, value.GetType());
                    break;
            }
        }

        public async Task ConnectAsync(
            string host = "localhost",
            int port = 4455,
            string? password = null,
            CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            ArgumentException.ThrowIfNullOrWhiteSpace(host);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(port);
            Uri endpoint = new($"ws://{host}:{port}");

            lock (stateLock)
            {
                ThrowIfConnectionActiveLocked();
            }

            await lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                ConnectionContext connection;
                ObsWebSocketConnectionStateChangedEventArgs? connectingArgs;
                lock (stateLock)
                {
                    ObjectDisposedException.ThrowIf(disposed, this);
                    ThrowIfConnectionActiveLocked();
                    connection = new ConnectionContext(++nextConnectionId, password, cancellationToken);
                    activeConnection = connection;
                    connectingArgs = ChangeStateLocked(ObsWebSocketConnectionState.Connecting);
                }

                ObsWebSocketConnectionStateChangedEventArgs? connectedArgs;
                try
                {
                    RaiseStateChanged(connectingArgs);
                    await connection.Socket.ConnectAsync(endpoint, connection.Token).ConfigureAwait(false);
                    connection.ReceiveLoop = ReceiveLoopAsync(connection);
                    await connection.Handshake.Task.WaitAsync(HandshakeTimeout, connection.Token).ConfigureAwait(false);
                    connectedArgs = CommitConnected(connection);
                }
                catch (ObjectDisposedException exception) when (IsDisposed)
                {
                    await AbandonConnectionAsync(connection).ConfigureAwait(false);
                    throw new OperationCanceledException("The OBS WebSocket client was disposed while connecting.", exception);
                }
                catch
                {
                    await AbandonConnectionAsync(connection).ConfigureAwait(false);
                    throw;
                }

                RaiseStateChanged(connectedArgs);
            }
            finally
            {
                lifecycleGate.Release();
            }
        }

        public async Task DisconnectAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            CancelPendingConnection();

            await lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                ConnectionContext? connection;
                ObsWebSocketConnectionStateChangedEventArgs? disconnectingArgs;
                lock (stateLock)
                {
                    connection = activeConnection;
                    disconnectingArgs = connection == null
                        ? ChangeStateLocked(ObsWebSocketConnectionState.Disconnected)
                        : ChangeStateLocked(ObsWebSocketConnectionState.Disconnecting);
                }

                RaiseStateChanged(disconnectingArgs);
                if (connection == null)
                {
                    return;
                }

                ExceptionDispatchInfo? failure = null;
                try
                {
                    await SendCloseFrameAsync(connection.Socket).ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    failure = ExceptionDispatchInfo.Capture(exception);
                }

                await WaitForReceiveLoopAsync(connection).ConfigureAwait(false);
                connection.Cancel();
                await WaitForReceiveLoopAsync(connection).ConfigureAwait(false);

                ObsWebSocketConnectionStateChangedEventArgs? disconnectedArgs;
                lock (stateLock)
                {
                    disconnectedArgs = DetachLocked(connection);
                }

                try
                {
                    connection.Dispose();
                }
                catch (Exception exception)
                {
                    failure ??= ExceptionDispatchInfo.Capture(exception);
                }

                RaiseStateChanged(disconnectedArgs);
                failure?.Throw();
            }
            finally
            {
                lifecycleGate.Release();
            }
        }

        public void Dispose()
        {
            ConnectionContext? connection;
            ObsWebSocketConnectionStateChangedEventArgs? args;
            lock (stateLock)
            {
                if (disposed)
                {
                    return;
                }

                disposed = true;
                connection = activeConnection;
                if (connection != null)
                {
                    foreach (KeyValuePair<string, TaskCompletionSource<JsonElement>> request in connection.PendingRequests)
                    {
                        request.Value.TrySetException(new ObjectDisposedException(nameof(ObsWebSocketClient)));
                    }

                    connection.PendingRequests.Clear();
                }

                activeConnection = null;
                args = ChangeStateLocked(ObsWebSocketConnectionState.Disconnected);
            }

            connection?.Dispose();
            RaiseStateChanged(args);
        }

        public async ValueTask DisposeAsync()
        {
            if (IsDisposed)
            {
                return;
            }

            try
            {
                await DisconnectAsync().ConfigureAwait(false);
            }
            catch (Exception)
            {
                // Best-effort graceful close; resources are released by Dispose regardless of the outcome.
            }

            Dispose();
        }

        private async Task ReceiveLoopAsync(ConnectionContext connection)
        {
            ClientWebSocket socket = connection.Socket;
            CancellationToken cancellationToken = connection.Token;
            byte[] receiveBuffer = new byte[ReceiveBufferSize];
            using MemoryStream messageBuffer = new();
            Exception? receiveFailure = null;
            try
            {
                while (socket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
                {
                    WebSocketReceiveResult result;
                    do
                    {
                        result = await socket.ReceiveAsync(receiveBuffer, cancellationToken).ConfigureAwait(false);
                        if (result.MessageType == WebSocketMessageType.Close)
                        {
                            return;
                        }

                        if (result.MessageType != WebSocketMessageType.Text)
                        {
                            throw new WebSocketException("OBS WebSocket messages must be text messages.");
                        }

                        messageBuffer.Write(receiveBuffer, 0, result.Count);
                    }
                    while (!result.EndOfMessage);

                    string message = Encoding.UTF8.GetString(messageBuffer.GetBuffer(), 0, checked((int)messageBuffer.Length));
                    messageBuffer.SetLength(0);
                    await HandleMessageAsync(connection, message).ConfigureAwait(false);
                }
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                receiveFailure = exception;
                connection.Handshake.TrySetException(exception);
            }
            finally
            {
                Exception requestFailure = receiveFailure
                    ?? new WebSocketException("The OBS WebSocket connection closed before the request completed.");
                connection.Handshake.TrySetException(new WebSocketException("The OBS WebSocket connection closed before the handshake completed."));

                ObsWebSocketConnectionStateChangedEventArgs? args;
                lock (stateLock)
                {
                    foreach (KeyValuePair<string, TaskCompletionSource<JsonElement>> request in connection.PendingRequests)
                    {
                        request.Value.TrySetException(requestFailure);
                    }

                    connection.PendingRequests.Clear();
                    args = DetachLocked(connection);
                }

                connection.Dispose();
                RaiseStateChanged(args);
            }
        }

        private async Task HandleMessageAsync(ConnectionContext connection, string message)
        {
            using JsonDocument document = JsonDocument.Parse(message);
            JsonElement root = document.RootElement;
            if (!root.TryGetProperty("op", out JsonElement opcodeElement) || opcodeElement.ValueKind != JsonValueKind.Number)
            {
                throw new JsonException("OBS WebSocket message does not contain a valid opcode.");
            }

            int opcode = opcodeElement.GetInt32();
            switch (opcode)
            {
                case HelloOpcode:
                    await HandleHelloAsync(connection, root).ConfigureAwait(false);
                    break;
                case IdentifiedOpcode:
                    connection.Handshake.TrySetResult();
                    break;
                case EventOpcode:
                    HandleEvent(connection, root);
                    break;
                case RequestResponseOpcode:
                    HandleRequestResponse(connection, root);
                    break;
            }
        }

        private void HandleEvent(ConnectionContext connection, JsonElement root)
        {
            JsonElement data = root.GetProperty("d");
            string? type = data.GetProperty("eventType").GetString();
            if (type is not ("InputActiveStateChanged" or "InputNameChanged" or "InputRemoved" or
                "InputCreated" or "CurrentSceneCollectionChanging" or "CurrentSceneCollectionChanged"))
            {
                return;
            }

            JsonElement eventData = data.TryGetProperty("eventData", out JsonElement value)
                ? value.Clone()
                : default;
            if (type == "CurrentSceneCollectionChanging")
            {
                Volatile.Write(ref connection.SceneCollectionChanging, 1);
            }
            else if (type == "CurrentSceneCollectionChanged")
            {
                Volatile.Write(ref connection.SceneCollectionChanging, 0);
            }

            long revision = Interlocked.Increment(ref connection.EventRevision);
            ObsEventReceived?.Invoke(this, new ObsWebSocketEventArgs(connection.Id, revision, type, eventData));
        }

        private static void HandleRequestResponse(ConnectionContext connection, JsonElement root)
        {
            JsonElement data = root.GetProperty("d");
            string requestId = data.GetProperty("requestId").GetString()
                ?? throw new JsonException("OBS WebSocket response requestId is missing.");
            if (!connection.PendingRequests.TryGetValue(requestId, out TaskCompletionSource<JsonElement>? completion))
            {
                return;
            }

            JsonElement status = data.GetProperty("requestStatus");
            bool succeeded = status.GetProperty("result").GetBoolean();
            int code = status.GetProperty("code").GetInt32();
            string? error = null;
            if (!succeeded)
            {
                error = status.TryGetProperty("comment", out JsonElement comment)
                    ? comment.GetString() ?? "OBS rejected the request."
                    : "OBS rejected the request.";
            }

            JsonElement responseData;
            if (data.TryGetProperty("responseData", out JsonElement responseElement))
            {
                responseData = responseElement.Clone();
            }
            else
            {
                using JsonDocument emptyResponse = JsonDocument.Parse("{}");
                responseData = emptyResponse.RootElement.Clone();
            }

            if (!connection.PendingRequests.TryRemove(requestId, out completion))
            {
                return;
            }

            if (succeeded)
            {
                completion.TrySetResult(responseData);
            }
            else
            {
                completion.TrySetException(new ObsWebSocketRequestException(code, error));
            }
        }

        private static async Task HandleHelloAsync(ConnectionContext connection, JsonElement root)
        {
            JsonElement data = root.GetProperty("d");
            int rpcVersion = data.TryGetProperty("rpcVersion", out JsonElement rpcVersionElement)
                ? rpcVersionElement.GetInt32()
                : ProtocolVersion;
            string? authentication = null;
            if (data.TryGetProperty("authentication", out JsonElement authenticationElement))
            {
                if (connection.Password == null)
                {
                    throw new InvalidOperationException("The OBS WebSocket server requires a password.");
                }

                string salt = authenticationElement.GetProperty("salt").GetString()
                    ?? throw new JsonException("OBS WebSocket authentication salt is missing.");
                string challenge = authenticationElement.GetProperty("challenge").GetString()
                    ?? throw new JsonException("OBS WebSocket authentication challenge is missing.");
                authentication = CalculateAuthentication(connection.Password, salt, challenge);
            }

            using MemoryStream payload = new();
            using (Utf8JsonWriter writer = new(payload))
            {
                writer.WriteStartObject();
                writer.WriteNumber("op", IdentifyOpcode);
                writer.WriteStartObject("d");
                writer.WriteNumber("rpcVersion", rpcVersion);
                writer.WriteNumber("eventSubscriptions", EventSubscriptions);
                if (authentication != null)
                {
                    writer.WriteString("authentication", authentication);
                }

                writer.WriteEndObject();
                writer.WriteEndObject();
            }

            await SendAsync(connection, payload.ToArray(), connection.Token).ConfigureAwait(false);
        }

        private static async Task SendAsync(ConnectionContext connection, byte[] payload, CancellationToken cancellationToken)
        {
            await connection.SendGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (connection.Socket.State != WebSocketState.Open)
                {
                    throw new InvalidOperationException("The OBS WebSocket connection is not open.");
                }

                await connection.Socket.SendAsync(payload, WebSocketMessageType.Text, true, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                connection.SendGate.Release();
            }
        }

        private static string CalculateAuthentication(string password, string salt, string challenge)
        {
            byte[] secretHash = SHA256.HashData(Encoding.UTF8.GetBytes(password + salt));
            string secret = Convert.ToBase64String(secretHash);
            byte[] authenticationHash = SHA256.HashData(Encoding.UTF8.GetBytes(secret + challenge));
            return Convert.ToBase64String(authenticationHash);
        }

        private bool IsDisposed
        {
            get
            {
                lock (stateLock)
                {
                    return disposed;
                }
            }
        }

        private void ThrowIfDisposed()
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);
        }

        private void ThrowIfConnectionActiveLocked()
        {
            if (activeConnection != null)
            {
                throw new InvalidOperationException("An OBS WebSocket connection is already active or being established.");
            }
        }

        private ObsWebSocketConnectionStateChangedEventArgs? ChangeStateLocked(ObsWebSocketConnectionState newState)
        {
            if (state == newState)
            {
                return null;
            }

            ObsWebSocketConnectionState previousState = state;
            state = newState;
            return new ObsWebSocketConnectionStateChangedEventArgs(previousState, newState);
        }

        // Clears the active connection only if it is still the given one, so a stale loop cannot detach a newer connection.
        private ObsWebSocketConnectionStateChangedEventArgs? DetachLocked(ConnectionContext connection)
        {
            if (!ReferenceEquals(activeConnection, connection))
            {
                return null;
            }

            activeConnection = null;
            return ChangeStateLocked(ObsWebSocketConnectionState.Disconnected);
        }

        private ObsWebSocketConnectionStateChangedEventArgs? CommitConnected(ConnectionContext connection)
        {
            lock (stateLock)
            {
                ObjectDisposedException.ThrowIf(disposed, this);
                if (!ReferenceEquals(activeConnection, connection))
                {
                    throw new WebSocketException("The OBS WebSocket connection closed before it was established.");
                }

                return ChangeStateLocked(ObsWebSocketConnectionState.Connected);
            }
        }

        private void CancelPendingConnection()
        {
            ConnectionContext? connection;
            lock (stateLock)
            {
                connection = state == ObsWebSocketConnectionState.Connecting ? activeConnection : null;
            }

            connection?.Cancel();
        }

        private void RaiseStateChanged(ObsWebSocketConnectionStateChangedEventArgs? args)
        {
            if (args != null)
            {
                ConnectionStateChanged?.Invoke(this, args);
            }
        }

        private async Task AbandonConnectionAsync(ConnectionContext connection)
        {
            ObsWebSocketConnectionStateChangedEventArgs? args;
            lock (stateLock)
            {
                args = DetachLocked(connection);
            }

            connection.Cancel();
            await WaitForReceiveLoopAsync(connection).ConfigureAwait(false);
            connection.Dispose();
            RaiseStateChanged(args);
        }

        // Bounded wait that never cancels the loop; loop failures are already reported through the handshake or state events.
        private static async Task WaitForReceiveLoopAsync(ConnectionContext connection)
        {
            Task? receiveLoop = connection.ReceiveLoop;
            if (receiveLoop == null)
            {
                return;
            }

            try
            {
                await receiveLoop.WaitAsync(CloseTimeout).ConfigureAwait(false);
            }
            catch (Exception)
            {
            }
        }

        // CloseOutputAsync is used instead of CloseAsync so it can run while the receive loop is pending.
        private static async Task SendCloseFrameAsync(ClientWebSocket socket)
        {
            if (socket.State is not (WebSocketState.Open or WebSocketState.CloseReceived))
            {
                return;
            }

            using CancellationTokenSource timeout = new(CloseTimeout);
            try
            {
                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Closing", timeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (WebSocketException) when (socket.State is WebSocketState.Aborted or WebSocketState.Closed)
            {
            }
        }

        // One instance per connection attempt. Owns its socket, cancellation source and handshake signal.
        private sealed class ConnectionContext : IDisposable
        {
            private readonly CancellationTokenSource cancellation;
            private readonly object sync = new();
            private bool released;
            public long EventRevision;
            public int SceneCollectionChanging;

            public ConnectionContext(long id, string? password, CancellationToken cancellationToken)
            {
                Id = id;
                Password = password;
                cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                Token = cancellation.Token;
            }

            public long Id { get; }

            public ClientWebSocket Socket { get; } = new();

            public SemaphoreSlim SendGate { get; } = new(1, 1);

            public ConcurrentDictionary<string, TaskCompletionSource<JsonElement>> PendingRequests { get; } = new();

            public string? Password { get; }

            public CancellationToken Token { get; }

            public TaskCompletionSource Handshake { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

            public Task? ReceiveLoop { get; set; }

            public void Cancel()
            {
                lock (sync)
                {
                    if (!released)
                    {
                        cancellation.Cancel();
                    }
                }
            }

            public void Dispose()
            {
                lock (sync)
                {
                    if (released)
                    {
                        return;
                    }

                    released = true;
                    try
                    {
                        cancellation.Cancel();
                    }
                    finally
                    {
                        try
                        {
                            Socket.Dispose();
                        }
                        finally
                        {
                            cancellation.Dispose();
                        }
                    }
                }
            }
        }
    }

    public sealed record ObsInput(string InputName, string InputUuid);

    public sealed class ObsWebSocketRequestException(int code, string? message) : InvalidOperationException(message)
    {
        public int Code { get; } = code;
    }

    public sealed class ObsWebSocketEventArgs(long connectionId, long revision, string eventType, JsonElement eventData) : EventArgs
    {
        public long ConnectionId { get; } = connectionId;
        public long Revision { get; } = revision;
        public string EventType { get; } = eventType;
        public JsonElement EventData { get; } = eventData;
    }

    public enum ObsWebSocketConnectionState
    {
        Disconnected,
        Connecting,
        Connected,
        Disconnecting
    }

    public sealed class ObsWebSocketConnectionStateChangedEventArgs : EventArgs
    {
        public ObsWebSocketConnectionStateChangedEventArgs(
            ObsWebSocketConnectionState previousState,
            ObsWebSocketConnectionState currentState)
        {
            PreviousState = previousState;
            CurrentState = currentState;
        }

        public ObsWebSocketConnectionState PreviousState { get; }

        public ObsWebSocketConnectionState CurrentState { get; }
    }
}
