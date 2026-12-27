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
        private readonly Func<string?> replayFolderPathProvider;
        private readonly System.Threading.CancellationTokenSource refreshCancellation = new();
        private bool restoringSortOption;
        private int loadingReplay;
        private int refreshGeneration;
        private string? lastReplayDirectory;

        public ReplayBrowserForm(
            ObsWebSocketClient obsWebSocketClient,
            Func<string?> selectedInputUuidProvider,
            Func<string?> replayFolderPathProvider)
        {
            InitializeComponent();
            this.obsWebSocketClient = obsWebSocketClient;
            this.selectedInputUuidProvider = selectedInputUuidProvider;
            this.replayFolderPathProvider = replayFolderPathProvider;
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
                replayDataGridView.DataSource = null;
                replayDataGridView.Rows.Clear();
                refreshButton.Enabled = state == ObsWebSocketConnectionState.Disconnected;
                statusLabel.Text = state == ObsWebSocketConnectionState.Disconnected
                    ? "Disconnected. Refresh can use the configured Replay Folder."
                    : "Disconnecting from OBS...";
                if (state == ObsWebSocketConnectionState.Disconnected && Visible)
                {
                    _ = RefreshReplaysAsync();
                }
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
            bool obsConnected = obsWebSocketClient.IsConnected;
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
                if (obsConnected)
                {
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
                            if (IsValidMp4File(savedReplayPath) &&
                                TryGetUsableDirectory(Path.GetDirectoryName(savedReplayPath), out string replayDirectory))
                            {
                                directory = replayDirectory;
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
                }

                if (obsConnected && directory == null)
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
                            if (TryGetUsableDirectory(recordDirectory, out string usableRecordDirectory))
                            {
                                directory = usableRecordDirectory;
                            }
                        }
                        recordDirectoryDiagnostic = $"GetRecordDirectory: succeeded; code/comment unavailable; usable path {(directory != null ? "yes" : "no")}";
                    }
                    catch (Exception exception) when (!refreshCancellation.IsCancellationRequested &&
                        exception is OperationCanceledException or TimeoutException or ObsWebSocketRequestException)
                    {
                        recordDirectoryPending = false;
                        recordDirectoryDiagnostic = FormatDiscoveryFailure("GetRecordDirectory", exception);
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
                bool usingConfiguredDirectory = false;
                if (directory == null)
                {
                    if (TryGetUsableDirectory(lastReplayDirectory, out string cachedDirectory))
                    {
                        directory = cachedDirectory;
                        usingCachedDirectory = true;
                    }
                    else
                    {
                        lastReplayDirectory = null;
                    }
                }

                if (directory == null && TryGetUsableDirectory(replayFolderPathProvider(), out string configuredDirectory))
                {
                    directory = configuredDirectory;
                    usingConfiguredDirectory = true;
                }

                if (directory == null)
                {
                    string? configuredFolder = replayFolderPathProvider();
                    statusLabel.Text = !string.IsNullOrWhiteSpace(configuredFolder)
                        ? "Configured Replay Folder is missing or inaccessible. Choose a valid folder in Setup."
                        : obsConnected && (lastReplayDiagnostic.Contains("failed", StringComparison.OrdinalIgnoreCase) ||
                            recordDirectoryDiagnostic.Contains("failed", StringComparison.OrdinalIgnoreCase))
                            ? "OBS directory discovery failed. Configure a Replay Folder in Setup."
                            : obsConnected
                                ? "No usable Replay Buffer directory was found. Configure a Replay Folder in Setup."
                                : "Disconnected. Connect to OBS or configure a Replay Folder in Setup.";
                    refreshButton.Enabled = true;
                    if (obsConnected)
                    {
                        ShowDiscoveryDiagnostic(lastReplayDiagnostic, recordDirectoryDiagnostic);
                    }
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

                if (!usingConfiguredDirectory)
                {
                    lastReplayDirectory = directory;
                }
                replayDataGridView.DataSource = entries;
                statusLabel.Text = entries.Count == 0
                    ? "No MP4 replay files found."
                    : entries.Count == 1
                        ? "1 replay file found."
                        : $"{entries.Count} replay files found.";
                if (usingConfiguredDirectory)
                {
                    statusLabel.Text += " Using the configured Replay Folder.";
                }
                else if (usingCachedDirectory)
                {
                    statusLabel.Text += " Using the last available directory.";
                }
                if ((usingCachedDirectory || usingConfiguredDirectory) && obsConnected && discoveryFailed)
                {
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

        private static bool TryGetUsableDirectory(string? directory, out string usableDirectory)
        {
            usableDirectory = string.Empty;
            if (string.IsNullOrWhiteSpace(directory))
            {
                return false;
            }

            try
            {
                if (!Path.IsPathFullyQualified(directory) || !Directory.Exists(directory))
                {
                    return false;
                }

                using IEnumerator<string> files = Directory.EnumerateFiles(
                    directory,
                    "*.mp4",
                    SearchOption.TopDirectoryOnly).GetEnumerator();
                files.MoveNext();
                usableDirectory = directory;
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException or NotSupportedException)
            {
                return false;
            }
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
            return (sortComboBox.SelectedItem as string) switch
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

                if (!TryAcceptVendorResponse(vendorResponse, out string error))
                {
                    statusLabel.Text = $"OSRP did not accept the replay request: {error} The browser remains open.";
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
                statusLabel.Text = exception.Code == 207
                    ? $"OBS is not ready to load {replay.Filename}. Wait for OBS to finish loading, then try again. The browser remains open."
                    : $"OBS rejected the OSRP vendor replay request (the vendor may be unavailable): {exception.Message}. The browser remains open.";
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

        private static bool TryAcceptVendorResponse(JsonElement response, out string error)
        {
            error = "The vendor response is missing a valid success value.";
            if (response.ValueKind != JsonValueKind.Object ||
                !response.TryGetProperty("responseData", out JsonElement responseData) ||
                responseData.ValueKind != JsonValueKind.Object ||
                !responseData.TryGetProperty("success", out JsonElement success))
            {
                return false;
            }

            if (success.ValueKind == JsonValueKind.True)
            {
                error = string.Empty;
                return true;
            }

            if (success.ValueKind == JsonValueKind.False)
            {
                error = responseData.TryGetProperty("error", out JsonElement errorElement) &&
                    errorElement.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(errorElement.GetString())
                        ? errorElement.GetString()!
                        : "The vendor did not provide an error message.";
            }

            return false;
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
