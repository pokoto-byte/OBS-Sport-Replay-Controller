using System.Text;
using System.Text.Json;

namespace OBS_Sport_Replay_Controller
{
    public partial class ReplayBrowserForm : Form
    {
        private const string SortNewestFirst = "Date (Newest first)";
        private const string SortOldestFirst = "Date (Oldest first)";
        private const string SortFilenameAscending = "Filename (A-Z)";
        private const string SortFilenameDescending = "Filename (Z-A)";
        private const string ReplayVendorName = "PokotoReplayPlayer";
        private const string LoadTemporaryReplayRequest = "LoadTemporaryReplay";
        private static readonly string SortSettingsFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OBS Sport Replay Controller",
            "replay-browser-sort.json");

        private readonly ObsWebSocketClient obsWebSocketClient;
        private readonly Func<string?> selectedInputUuidProvider;
        private readonly System.Threading.CancellationTokenSource refreshCancellation = new();
        private bool restoringSortOption;
        private int loadingReplay;
        private int refreshGeneration;
        private string? lastReplayDirectory;

        public ReplayBrowserForm(ObsWebSocketClient obsWebSocketClient, Func<string?> selectedInputUuidProvider)
        {
            InitializeComponent();
            this.obsWebSocketClient = obsWebSocketClient;
            this.selectedInputUuidProvider = selectedInputUuidProvider;
            RestoreSortOption();
            sortComboBox.SelectedIndexChanged += SortComboBox_SelectedIndexChanged;
            obsWebSocketClient.ConnectionStateChanged += ObsWebSocketClient_ConnectionStateChanged;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _ = RefreshReplaysAsync();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                if (Volatile.Read(ref loadingReplay) != 0)
                {
                    statusLabel.Text = "Loading replay. Please wait.";
                }
                else
                {
                    Hide();
                }
                return;
            }

            base.OnFormClosing(e);
        }

        private void ObsWebSocketClient_ConnectionStateChanged(
            object? sender,
            ObsWebSocketConnectionStateChangedEventArgs e)
        {
            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(new Action(() => ApplyConnectionState(e.CurrentState)));
                }
                catch (InvalidOperationException) when (IsDisposed || Disposing || !IsHandleCreated)
                {
                }
            }
            else
            {
                ApplyConnectionState(e.CurrentState);
            }
        }

        private void ApplyConnectionState(ObsWebSocketConnectionState state)
        {
            if (state != ObsWebSocketConnectionState.Connected)
            {
                refreshGeneration++;
                lastReplayDirectory = null;
                replayDataGridView.DataSource = null;
                replayDataGridView.Rows.Clear();
                refreshButton.Enabled = false;
                statusLabel.Text = "Disconnected. Connect to OBS to refresh replay files.";
            }
            else
            {
                refreshButton.Enabled = true;
                if (Visible)
                {
                    _ = RefreshReplaysAsync();
                }
            }
        }

        private async void RefreshButton_Click(object? sender, EventArgs e)
        {
            await RefreshReplaysAsync();
        }

        private void CloseButton_Click(object? sender, EventArgs e)
        {
            Close();
        }

        private async void SortComboBox_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (restoringSortOption)
            {
                return;
            }

            SaveSortOption();
            if (Visible)
            {
                await RefreshReplaysAsync();
            }
        }

        private async Task RefreshReplaysAsync()
        {
            if (!obsWebSocketClient.IsConnected)
            {
                replayDataGridView.DataSource = null;
                replayDataGridView.Rows.Clear();
                refreshButton.Enabled = false;
                statusLabel.Text = "Disconnected. Connect to OBS to refresh replay files.";
                return;
            }

            refreshButton.Enabled = false;
            replayDataGridView.DataSource = null;
            replayDataGridView.Rows.Clear();
            statusLabel.Text = "Discovering Replay Buffer directory...";

            int generation = ++refreshGeneration;
            string lastReplayDiagnostic = "GetLastReplayBufferReplay: not attempted; code/comment/path unavailable";
            string recordDirectoryDiagnostic = "GetRecordDirectory: not attempted; code/comment/path unavailable";
            bool discoveryFailed = true;
            try
            {
                string? directory = null;
                bool lastReplayPending = false;
                try
                {
                    lastReplayDiagnostic = "GetLastReplayBufferReplay: result pending; code/comment/path unavailable";
                    using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(refreshCancellation.Token);
                    timeout.CancelAfter(TimeSpan.FromSeconds(10));
                    lastReplayPending = true;
                    JsonElement lastReplayResponse = await obsWebSocketClient.RequestAsync(
                        "GetLastReplayBufferReplay",
                        null,
                        timeout.Token);
                    lastReplayPending = false;
                    lastReplayDiagnostic = "GetLastReplayBufferReplay: succeeded; code/comment unavailable; usable path unknown";
                    if (lastReplayResponse.TryGetProperty("savedReplayPath", out JsonElement savedReplayPathElement) &&
                        savedReplayPathElement.ValueKind == JsonValueKind.String)
                    {
                        string? savedReplayPath = savedReplayPathElement.GetString();
                        if (IsValidMp4File(savedReplayPath))
                        {
                            directory = Path.GetDirectoryName(savedReplayPath);
                        }
                    }
                    lastReplayDiagnostic = $"GetLastReplayBufferReplay: succeeded; code/comment unavailable; usable path {(directory != null ? "yes" : "no")}";
                }
                catch (Exception exception) when (exception is OperationCanceledException or TimeoutException or ObsWebSocketRequestException)
                {
                    lastReplayPending = false;
                    lastReplayDiagnostic = FormatDiscoveryFailure("GetLastReplayBufferReplay", exception);
                }
                finally
                {
                    if (lastReplayPending)
                    {
                        lastReplayDiagnostic = "GetLastReplayBufferReplay: failed; code/comment/usable path unavailable";
                    }
                }

                Exception? recordDirectoryFailure = null;
                if (directory == null)
                {
                    bool recordDirectoryPending = false;
                    try
                    {
                        recordDirectoryDiagnostic = "GetRecordDirectory: result pending; code/comment/path unavailable";
                        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(refreshCancellation.Token);
                        timeout.CancelAfter(TimeSpan.FromSeconds(10));
                        recordDirectoryPending = true;
                        JsonElement recordDirectoryResponse = await obsWebSocketClient.RequestAsync(
                            "GetRecordDirectory",
                            null,
                            timeout.Token);
                        recordDirectoryPending = false;
                        recordDirectoryDiagnostic = "GetRecordDirectory: succeeded; code/comment unavailable; usable path unknown";
                        if (recordDirectoryResponse.TryGetProperty("recordDirectory", out JsonElement recordDirectoryElement) &&
                            recordDirectoryElement.ValueKind == JsonValueKind.String)
                        {
                            string? recordDirectory = recordDirectoryElement.GetString();
                            if (IsValidDirectory(recordDirectory))
                            {
                                directory = recordDirectory;
                            }
                        }
                        recordDirectoryDiagnostic = $"GetRecordDirectory: succeeded; code/comment unavailable; usable path {(directory != null ? "yes" : "no")}";
                    }
                    catch (Exception exception) when (!refreshCancellation.IsCancellationRequested &&
                        exception is OperationCanceledException or TimeoutException or ObsWebSocketRequestException)
                    {
                        recordDirectoryPending = false;
                        recordDirectoryDiagnostic = FormatDiscoveryFailure("GetRecordDirectory", exception);
                        recordDirectoryFailure = exception;
                    }
                    finally
                    {
                        if (recordDirectoryPending)
                        {
                            recordDirectoryDiagnostic = "GetRecordDirectory: failed; code/comment/usable path unavailable";
                        }
                    }
                }

                discoveryFailed = directory == null;
                if (generation != refreshGeneration || !Visible)
                {
                    return;
                }

                bool usingCachedDirectory = false;
                if (directory == null)
                {
                    if (IsValidDirectory(lastReplayDirectory))
                    {
                        directory = lastReplayDirectory;
                        usingCachedDirectory = true;
                    }
                    else
                    {
                        lastReplayDirectory = null;
                    }
                }

                if (directory == null)
                {
                    if (recordDirectoryFailure != null)
                    {
                        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(recordDirectoryFailure).Throw();
                    }

                    statusLabel.Text = "No usable Replay Buffer directory was found.";
                    refreshButton.Enabled = obsWebSocketClient.IsConnected;
                    ShowDiscoveryDiagnostic(lastReplayDiagnostic, recordDirectoryDiagnostic);
                    return;
                }

                string sortOption = GetSelectedSortOption();
                IReadOnlyList<ReplayEntry> entries;
                try
                {
                    entries = await Task.Run(
                        () => EnumerateRecentMp4Files(directory, sortOption),
                        refreshCancellation.Token);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    if (generation == refreshGeneration && lastReplayDirectory == directory)
                    {
                        lastReplayDirectory = null;
                    }
                    throw;
                }

                if (generation != refreshGeneration || !Visible)
                {
                    return;
                }

                lastReplayDirectory = directory;
                replayDataGridView.DataSource = entries;
                statusLabel.Text = entries.Count == 0
                    ? "No MP4 replay files found."
                    : entries.Count == 1
                        ? "1 replay file found."
                        : $"{entries.Count} replay files found.";
                if (usingCachedDirectory)
                {
                    statusLabel.Text += " Using the last available directory; OBS discovery failed.";
                    ShowDiscoveryDiagnostic(lastReplayDiagnostic, recordDirectoryDiagnostic);
                }
            }
            catch (OperationCanceledException)
            {
                if (generation == refreshGeneration && Visible)
                {
                    statusLabel.Text = "Replay refresh timed out.";
                    if (discoveryFailed)
                    {
                        ShowDiscoveryDiagnostic(lastReplayDiagnostic, recordDirectoryDiagnostic);
                    }
                }
            }
            catch (ObsWebSocketRequestException exception)
            {
                if (generation == refreshGeneration && Visible)
                {
                    statusLabel.Text = $"OBS WebSocket request failed: {exception.Message}";
                    if (discoveryFailed)
                    {
                        ShowDiscoveryDiagnostic(lastReplayDiagnostic, recordDirectoryDiagnostic);
                    }
                }
            }
            catch (Exception)
            {
                if (generation == refreshGeneration && Visible)
                {
                    statusLabel.Text = "Replay files could not be read. Check OBS and the Replay Buffer directory.";
                    if (discoveryFailed)
                    {
                        ShowDiscoveryDiagnostic(lastReplayDiagnostic, recordDirectoryDiagnostic);
                    }
                }
            }
            finally
            {
                if (generation == refreshGeneration)
                {
                    refreshButton.Enabled = obsWebSocketClient.IsConnected;
                }
            }
        }

        private static string FormatDiscoveryFailure(string requestType, Exception exception)
        {
            if (exception is ObsWebSocketRequestException requestException)
            {
                return $"{requestType}: failed; code {requestException.Code}; comment: {requestException.Message}; usable path unavailable";
            }

            return $"{requestType}: failed ({(exception is TimeoutException ? "timeout" : "cancelled or timed out")}); code/comment/usable path unavailable";
        }

        private void ShowDiscoveryDiagnostic(string lastReplayDiagnostic, string recordDirectoryDiagnostic)
        {
            MessageBox.Show(
                this,
                $"{lastReplayDiagnostic}{Environment.NewLine}{recordDirectoryDiagnostic}",
                "Replay directory discovery diagnostic",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private static bool IsValidMp4File(string? path)
        {
            return !string.IsNullOrWhiteSpace(path) &&
                Path.IsPathFullyQualified(path) &&
                string.Equals(Path.GetExtension(path), ".mp4", StringComparison.OrdinalIgnoreCase) &&
                File.Exists(path);
        }

        private static bool IsValidDirectory(string? directory)
        {
            return !string.IsNullOrWhiteSpace(directory) &&
                Path.IsPathFullyQualified(directory) &&
                Directory.Exists(directory);
        }

        private static IReadOnlyList<ReplayEntry> EnumerateRecentMp4Files(string directory, string sortOption)
        {
            try
            {
                IEnumerable<FileInfo> files = Directory.EnumerateFiles(directory, "*.mp4", SearchOption.TopDirectoryOnly)
                    .Select(path => new FileInfo(path));

                IOrderedEnumerable<FileInfo> orderedFiles = sortOption switch
                {
                    SortOldestFirst => files.OrderBy(file => file.LastWriteTime)
                        .ThenBy(file => file.Name, StringComparer.OrdinalIgnoreCase),
                    SortFilenameAscending => files.OrderBy(file => file.Name, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(file => file.LastWriteTime),
                    SortFilenameDescending => files.OrderByDescending(file => file.Name, StringComparer.OrdinalIgnoreCase)
                        .ThenByDescending(file => file.LastWriteTime),
                    _ => files.OrderByDescending(file => file.LastWriteTime)
                        .ThenBy(file => file.Name, StringComparer.OrdinalIgnoreCase)
                };

                return orderedFiles
                    .Take(5)
                    .Select(file => new ReplayEntry(
                        file.Name,
                        file.LastWriteTime,
                        FormatFileSize(file.Length),
                        file.FullName))
                    .ToArray();
            }
            catch (DirectoryNotFoundException)
            {
                throw;
            }
            catch (UnauthorizedAccessException)
            {
                throw;
            }
            catch (IOException)
            {
                throw;
            }
        }

        private static string FormatFileSize(long bytes)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            double size = bytes;
            int unitIndex = 0;
            while (size >= 1024D && unitIndex < units.Length - 1)
            {
                size /= 1024D;
                unitIndex++;
            }

            return unitIndex == 0
                ? $"{bytes} {units[unitIndex]}"
                : $"{size:0.##} {units[unitIndex]}";
        }

        private string GetSelectedSortOption()
        {
            return sortComboBox.SelectedItem as string switch
            {
                SortOldestFirst => SortOldestFirst,
                SortFilenameAscending => SortFilenameAscending,
                SortFilenameDescending => SortFilenameDescending,
                _ => SortNewestFirst
            };
        }

        private void RestoreSortOption()
        {
            string sortOption = SortNewestFirst;
            try
            {
                if (File.Exists(SortSettingsFilePath))
                {
                    SortSettings? settings = JsonSerializer.Deserialize<SortSettings>(
                        File.ReadAllText(SortSettingsFilePath));
                    if (settings != null && IsValidSortOption(settings.SortOption))
                    {
                        sortOption = settings.SortOption;
                    }
                }
            }
            catch (JsonException)
            {
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }

            restoringSortOption = true;
            try
            {
                int index = sortComboBox.Items.IndexOf(sortOption);
                sortComboBox.SelectedIndex = index >= 0 ? index : 0;
            }
            finally
            {
                restoringSortOption = false;
            }
        }

        private void SaveSortOption()
        {
            try
            {
                string? directory = Path.GetDirectoryName(SortSettingsFilePath);
                if (string.IsNullOrEmpty(directory))
                {
                    return;
                }

                Directory.CreateDirectory(directory);
                string json = JsonSerializer.Serialize(
                    new SortSettings { SortOption = GetSelectedSortOption() },
                    new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SortSettingsFilePath, json);
            }
            catch (JsonException)
            {
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private static bool IsValidSortOption(string? sortOption)
        {
            return sortOption is SortNewestFirst or SortOldestFirst or
                SortFilenameAscending or SortFilenameDescending;
        }

        private sealed class SortSettings
        {
            public string SortOption { get; set; } = SortNewestFirst;
        }

        private async void ReplayDataGridView_CellContentClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != loadColumn.Index)
            {
                return;
            }

            if (replayDataGridView.Rows[e.RowIndex].DataBoundItem is ReplayEntry replay)
            {
                await LoadReplayAsync(replay);
            }
        }

        private async void ReplayDataGridView_CellMouseDoubleClick(object? sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex < 0)
            {
                return;
            }

            if (replayDataGridView.Rows[e.RowIndex].DataBoundItem is ReplayEntry replay)
            {
                await LoadReplayAsync(replay);
            }
        }

        private async Task LoadReplayAsync(ReplayEntry replay)
        {
            if (Interlocked.Exchange(ref loadingReplay, 1) != 0)
            {
                return;
            }

            try
            {
                if (!obsWebSocketClient.IsConnected)
                {
                    statusLabel.Text = "Disconnected. Reconnect to OBS before loading a replay.";
                    return;
                }

                string? sourceUuid = selectedInputUuidProvider();
                if (string.IsNullOrWhiteSpace(sourceUuid))
                {
                    statusLabel.Text = "Select an OSRP source in Setup before loading a replay.";
                    return;
                }

                if (!IsValidMp4File(replay.FullPath))
                {
                    statusLabel.Text = "Replay file is missing or invalid. Refresh the list and try again.";
                    return;
                }

                replayDataGridView.Enabled = false;
                refreshButton.Enabled = false;
                sortComboBox.Enabled = false;
                closeButton.Enabled = false;
                statusLabel.Text = $"Requesting {replay.Filename} from OSRP...";

                using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(refreshCancellation.Token);
                timeout.CancelAfter(TimeSpan.FromSeconds(10));
                JsonElement vendorResponse = await obsWebSocketClient.RequestAsync(
                    "CallVendorRequest",
                    new Dictionary<string, object>
                    {
                        ["vendorName"] = ReplayVendorName,
                        ["requestType"] = LoadTemporaryReplayRequest,
                        ["requestData"] = new Dictionary<string, object>
                        {
                            ["sourceUuid"] = sourceUuid,
                            ["file"] = replay.FullPath
                        }
                    },
                    timeout.Token);

                if (!vendorResponse.TryGetProperty("success", out JsonElement successElement) ||
                    successElement.ValueKind != JsonValueKind.True)
                {
                    statusLabel.Text = "OSRP did not accept the replay request. See diagnostic details. The browser remains open.";
                    MessageBox.Show(
                        this,
                        BuildVendorResponseDiagnostic(vendorResponse),
                        "OSRP replay request diagnostic",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return;
                }

                statusLabel.Text = "OSRP accepted the replay request. Replay decoding may still be in progress.";
                Hide();
            }
            catch (OperationCanceledException)
            {
                statusLabel.Text = "Loading replay timed out. The browser remains open.";
            }
            catch (ObsWebSocketRequestException exception)
            {
                statusLabel.Text = $"OBS rejected the OSRP vendor replay request (the vendor may be unavailable): {exception.Message}. The browser remains open.";
            }
            catch (Exception exception)
            {
                statusLabel.Text = $"Replay request failed: {exception.Message}. The browser remains open.";
            }
            finally
            {
                Interlocked.Exchange(ref loadingReplay, 0);
                replayDataGridView.Enabled = true;
                refreshButton.Enabled = obsWebSocketClient.IsConnected;
                sortComboBox.Enabled = true;
                closeButton.Enabled = true;
            }
        }

        private static string BuildVendorResponseDiagnostic(JsonElement response)
        {
            bool isEmpty = response.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null ||
                response.ValueKind == JsonValueKind.Object && !response.EnumerateObject().Any() ||
                response.ValueKind == JsonValueKind.Array && response.GetArrayLength() == 0 ||
                response.ValueKind == JsonValueKind.String && string.IsNullOrEmpty(response.GetString());

            StringBuilder diagnostic = new();
            diagnostic.AppendLine($"responseData is empty: {(isEmpty ? "Yes" : "No")}");
            diagnostic.AppendLine("Properties and values:");
            if (response.ValueKind == JsonValueKind.Object)
            {
                AppendDiagnosticProperties(diagnostic, response, string.Empty);
                if (!response.EnumerateObject().Any())
                {
                    diagnostic.AppendLine("(none)");
                }
            }
            else
            {
                diagnostic.AppendLine($"(not an object): {SerializeDiagnosticJson(response)}");
            }

            diagnostic.AppendLine("Complete responseData JSON:");
            diagnostic.Append(SerializeDiagnosticJson(response, indented: true));
            return diagnostic.ToString();
        }

        private static void AppendDiagnosticProperties(StringBuilder diagnostic, JsonElement element, string parentPath)
        {
            if (element.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty property in element.EnumerateObject())
                {
                    string propertyPath = string.IsNullOrEmpty(parentPath)
                        ? property.Name
                        : $"{parentPath}.{property.Name}";
                    string value = IsSensitiveProperty(property.Name)
                        ? "\"[REDACTED]\""
                        : SerializeDiagnosticJson(property.Value);
                    diagnostic.AppendLine($"{propertyPath}: {value}");
                    if (!IsSensitiveProperty(property.Name))
                    {
                        AppendDiagnosticProperties(diagnostic, property.Value, propertyPath);
                    }
                }
            }
            else if (element.ValueKind == JsonValueKind.Array)
            {
                int index = 0;
                foreach (JsonElement item in element.EnumerateArray())
                {
                    string itemPath = $"{parentPath}[{index}]";
                    if (item.ValueKind == JsonValueKind.Object || item.ValueKind == JsonValueKind.Array)
                    {
                        AppendDiagnosticProperties(diagnostic, item, itemPath);
                    }
                    else
                    {
                        diagnostic.AppendLine($"{itemPath}: {SerializeDiagnosticJson(item)}");
                    }
                    index++;
                }
            }
        }

        private static string SerializeDiagnosticJson(JsonElement element, bool indented = false)
        {
            using MemoryStream stream = new();
            using (Utf8JsonWriter writer = new(stream, new JsonWriterOptions { Indented = indented }))
            {
                WriteDiagnosticJson(writer, element);
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }

        private static void WriteDiagnosticJson(Utf8JsonWriter writer, JsonElement element)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Undefined:
                    writer.WriteNullValue();
                    break;
                case JsonValueKind.Object:
                    writer.WriteStartObject();
                    foreach (JsonProperty property in element.EnumerateObject())
                    {
                        writer.WritePropertyName(property.Name);
                        if (IsSensitiveProperty(property.Name))
                        {
                            writer.WriteStringValue("[REDACTED]");
                        }
                        else
                        {
                            WriteDiagnosticJson(writer, property.Value);
                        }
                    }
                    writer.WriteEndObject();
                    break;
                case JsonValueKind.Array:
                    writer.WriteStartArray();
                    foreach (JsonElement item in element.EnumerateArray())
                    {
                        WriteDiagnosticJson(writer, item);
                    }
                    writer.WriteEndArray();
                    break;
                default:
                    element.WriteTo(writer);
                    break;
            }
        }

        private static bool IsSensitiveProperty(string propertyName)
        {
            string normalizedName = propertyName.Replace("_", string.Empty, StringComparison.Ordinal)
                .Replace("-", string.Empty, StringComparison.Ordinal);
            return normalizedName.Contains("password", StringComparison.OrdinalIgnoreCase) ||
                normalizedName.Contains("passwd", StringComparison.OrdinalIgnoreCase) ||
                normalizedName.Contains("passphrase", StringComparison.OrdinalIgnoreCase) ||
                normalizedName.Contains("secret", StringComparison.OrdinalIgnoreCase) ||
                normalizedName.Contains("token", StringComparison.OrdinalIgnoreCase) ||
                normalizedName.Contains("auth", StringComparison.OrdinalIgnoreCase) ||
                normalizedName.Contains("credential", StringComparison.OrdinalIgnoreCase) ||
                normalizedName.Contains("apikey", StringComparison.OrdinalIgnoreCase) ||
                normalizedName.Contains("cookie", StringComparison.OrdinalIgnoreCase);
        }

        private sealed record ReplayEntry(string Filename, DateTime DateTime, string FileSize, string FullPath);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                obsWebSocketClient.ConnectionStateChanged -= ObsWebSocketClient_ConnectionStateChanged;
                refreshCancellation.Cancel();
                refreshCancellation.Dispose();
                components?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
