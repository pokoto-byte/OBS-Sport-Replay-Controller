using System.Globalization;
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
        private const int ThumbnailFrameCount = 3;
        private const int VisibleReplayCount = 5;
        private const int CompactLayoutVersion = 2;
        private static readonly string SortSettingsFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OBS Sport Replay Controller",
            "replay-browser-sort.json");

        private readonly ObsWebSocketClient obsWebSocketClient;
        private readonly Func<string?> selectedInputUuidProvider;
        private readonly Func<string?> replayFolderPathProvider;
        private readonly System.Threading.CancellationTokenSource refreshCancellation = new();
        private readonly ThumbnailService thumbnailService = new();
        private readonly Dictionary<ReplayEntry, Bitmap[]> displayedThumbnails = new(ReferenceEqualityComparer.Instance);
        private readonly System.Windows.Forms.Timer thumbnailAnimationTimer = new() { Interval = 1000 };
        private CancellationTokenSource? thumbnailCancellation;
        private Bitmap? thumbnailPlaceholder;
        private int thumbnailFrameIndex;
        private bool resourcesDisposed;
        private bool hasBeenShown;
        private bool restoringSortOption;
        private bool windowSizeChangedByUser;
        private bool infoWidthChangedByUser;
        private bool settingsDirty;
        private bool settingsReadable = true;
        private bool restoredDimensions;
        private SortSettings browserSettings = new();
        private int loadingReplay;
        private int refreshGeneration;
        private string? lastReplayDirectory;
        private string? lastPreviewClickPath;
        private Point lastPreviewClickPosition;
        private long lastPreviewClickTime;
        private bool adjustingColumnWidth;
        private bool compactLayoutReady;
        private bool adjustingCompactLayout;
        private bool userAdjustedHeight;
        private int preferredWindowHeight;
        private bool draggingInfoDivider;
        private int infoDividerDragGeneration;
        private int infoDividerStartX;
        private int infoDividerStartWidth;

        public ReplayBrowserForm(
            ObsWebSocketClient obsWebSocketClient,
            Func<string?> selectedInputUuidProvider,
            Func<string?> replayFolderPathProvider)
        {
            InitializeComponent();
            components ??= new System.ComponentModel.Container();
            ToolTip statusToolTip = new(components);
            statusToolTip.SetToolTip(statusLabel, statusLabel.Text);
            statusLabel.TextChanged += (_, _) =>
            {
                statusToolTip.SetToolTip(statusLabel, statusLabel.Text);
                statusPanel.AutoScrollPosition = Point.Empty;
                UpdateCompactLayout();
            };
            statusPanel.SizeChanged += (_, _) => UpdateCompactLayout();
            infoColumn.DataPropertyName = nameof(ReplayEntry.Info);
            this.obsWebSocketClient = obsWebSocketClient;
            this.selectedInputUuidProvider = selectedInputUuidProvider;
            this.replayFolderPathProvider = replayFolderPathProvider;
            thumbnailAnimationTimer.Tick += ThumbnailAnimationTimer_Tick;
            RestoreSortOption();
            sortComboBox.SelectedIndexChanged += SortComboBox_SelectedIndexChanged;
            replayDataGridView.SizeChanged += ReplayDataGridView_SizeChanged;
            replayDataGridView.MouseDown += ReplayDataGridView_MouseDown;
            replayDataGridView.MouseUp += ReplayDataGridView_MouseUp;
            replayDataGridView.MouseCaptureChanged += ReplayDataGridView_MouseCaptureChanged;
            obsWebSocketClient.ConnectionStateChanged += ObsWebSocketClient_ConnectionStateChanged;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            RestoreBrowserDimensions();
            preferredWindowHeight = browserSettings.Height.HasValue ? Height : 0;
            compactLayoutReady = true;
            UpdateCompactLayout();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (restoredDimensions)
            {
                Rectangle workingArea = Screen.FromControl(this).WorkingArea;
                Location = new Point(
                    Math.Clamp(Left, workingArea.Left, Math.Max(workingArea.Left, workingArea.Right - Width)),
                    Math.Clamp(Top, workingArea.Top, Math.Max(workingArea.Top, workingArea.Bottom - Height)));
            }
            hasBeenShown = true;
            _ = RefreshReplaysAsync();
        }

        protected override void WndProc(ref Message m)
        {
            const int WmSizing = 0x0214;
            if (m.Msg == WmSizing && hasBeenShown && Visible && WindowState == FormWindowState.Normal)
            {
                windowSizeChangedByUser = true;
                int edge = m.WParam.ToInt32();
                userAdjustedHeight |= edge >= 3 && edge <= 8;
            }
            base.WndProc(ref m);
        }

        protected override void OnResizeEnd(EventArgs e)
        {
            base.OnResizeEnd(e);
            FitInfoColumnToGrid();
            SavePendingDimensions();
        }

        private void ReplayDataGridView_SizeChanged(object? sender, EventArgs e)
        {
            if (windowSizeChangedByUser && !adjustingColumnWidth && !adjustingCompactLayout)
            {
                FitInfoColumnToGrid();
            }
        }

        private void FitInfoColumnToGrid()
        {
            if (!hasBeenShown || !windowSizeChangedByUser || IsDisposed || Disposing)
            {
                return;
            }
            int maxWidth = Math.Max(infoColumn.MinimumWidth,
                replayDataGridView.ClientSize.Width - previewColumn.Width - GetRequiredScrollbarWidth() - 1);
            if (infoColumn.Width > maxWidth)
            {
                infoColumn.Width = maxWidth;
                infoWidthChangedByUser = true;
            }
        }

        protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
        {
            bool wasAdjusting = adjustingColumnWidth;
            bool wasAdjustingLayout = adjustingCompactLayout;
            adjustingColumnWidth = true;
            adjustingCompactLayout = true;
            try
            {
                base.ScaleControl(factor, specified);
                if (previewColumn == null || infoColumn == null || replayDataGridView == null)
                {
                    return;
                }

                if (factor.Width != 1F && (specified & BoundsSpecified.Width) != 0)
                {
                    int infoWidth = ScaleGridMetric(infoColumn.Width, factor.Width);
                    previewColumn.Width = ScaleGridMetric(previewColumn.Width, factor.Width);
                    infoColumn.MinimumWidth = ScaleGridMetric(infoColumn.MinimumWidth, factor.Width);
                    infoColumn.Width = Math.Max(infoWidth, infoColumn.MinimumWidth);
                }
                if (factor.Height != 1F && (specified & BoundsSpecified.Height) != 0)
                {
                    replayDataGridView.RowTemplate.Height = ScaleGridMetric(replayDataGridView.RowTemplate.Height, factor.Height);
                    foreach (DataGridViewRow row in replayDataGridView.Rows)
                    {
                        row.Height = ScaleGridMetric(row.Height, factor.Height);
                    }
                    if (preferredWindowHeight > 0)
                    {
                        preferredWindowHeight = ScaleGridMetric(preferredWindowHeight, factor.Height);
                    }
                }
            }
            finally
            {
                adjustingColumnWidth = wasAdjusting;
                adjustingCompactLayout = wasAdjustingLayout;
                UpdateCompactLayout();
            }
        }

        private static int ScaleGridMetric(int value, float factor)
        {
            return Math.Max(2, (int)Math.Round(value * (double)factor, MidpointRounding.AwayFromZero));
        }

        private void UpdateCompactLayout()
        {
            if (!compactLayoutReady || adjustingCompactLayout || IsDisposed || Disposing || !IsHandleCreated ||
                WindowState != FormWindowState.Normal || statusPanel.Width <= 0)
            {
                return;
            }

            adjustingCompactLayout = true;
            try
            {
                Rectangle workingArea = Screen.FromControl(hasBeenShown ? this : Owner ?? this).WorkingArea;
                int chromeWidth = Width - ClientSize.Width;
                int chromeHeight = Height - ClientSize.Height;
                int sortWidth = sortLabel.PreferredSize.Width + sortLabel.Margin.Horizontal +
                    sortComboBox.Width + sortComboBox.Margin.Horizontal;
                int buttonWidth = refreshButton.Width + refreshButton.Margin.Horizontal +
                    closeButton.Width + closeButton.Margin.Horizontal;
                int minimumContentWidth = Math.Max(previewColumn.Width + infoColumn.MinimumWidth + 1,
                    Math.Max(sortWidth, buttonWidth));
                int minimumWidth = Math.Min(workingArea.Width, chromeWidth + browserLayout.Padding.Horizontal + minimumContentWidth);

                int minimumStatusHeight = Math.Max(1, (int)Math.Ceiling(22D * DeviceDpi / 96D));
                int[] rows = browserLayout.GetRowHeights();
                int gridHeight = (replayDataGridView.ColumnHeadersVisible ? replayDataGridView.ColumnHeadersHeight : 0) +
                    VisibleReplayCount * replayDataGridView.RowTemplate.Height + replayDataGridView.Margin.Vertical;
                int otherHeight = chromeHeight + browserLayout.Padding.Vertical + gridHeight + rows[2] + rows[3] + statusPanel.Margin.Vertical;
                int maximumStatusHeight = Math.Max(minimumStatusHeight, workingArea.Height - otherHeight);
                int contentWidth = statusPanel.Width;
                int textHeight = MeasureStatusHeight(contentWidth);
                int desiredStatusHeight = Math.Max(minimumStatusHeight, textHeight);
                int statusHeight = Math.Min(desiredStatusHeight, maximumStatusHeight);
                if (desiredStatusHeight > maximumStatusHeight)
                {
                    contentWidth = Math.Max(1, contentWidth - GetScrollbarWidth());
                    textHeight = MeasureStatusHeight(contentWidth);
                }
                statusLabel.Size = new Size(contentWidth, textHeight);
                statusPanel.AutoScrollMinSize = new Size(0, textHeight);
                browserLayout.RowStyles[1].Height = statusHeight;
                int minimumHeight = Math.Min(workingArea.Height, otherHeight + statusHeight);
                MinimumSize = new Size(minimumWidth, minimumHeight);
                int targetHeight = Math.Clamp(Math.Max(preferredWindowHeight, minimumHeight), minimumHeight, workingArea.Height);
                if (Height != targetHeight)
                {
                    Height = targetHeight;
                }
                if (Visible && (Right > workingArea.Right || Bottom > workingArea.Bottom))
                {
                    Location = new Point(
                        Math.Min(Left, Math.Max(workingArea.Left, workingArea.Right - Width)),
                        Math.Min(Top, Math.Max(workingArea.Top, workingArea.Bottom - Height)));
                }
            }
            finally
            {
                adjustingCompactLayout = false;
            }
        }

        private int MeasureStatusHeight(int width)
        {
            Size textSize = TextRenderer.MeasureText(statusLabel.Text, statusLabel.Font,
                new Size(Math.Max(1, width), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            return Math.Max(1, textSize.Height + Math.Max(2, DeviceDpi / 48));
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!hasBeenShown || IsDisposed || Disposing)
            {
                return;
            }

            if (Visible)
            {
                _ = RefreshReplaysAsync();
            }
            else
            {
                SavePendingDimensions();
                CancelThumbnailLoading();
                ClearDisplayedThumbnails();
            }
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
                CancelThumbnailLoading();
                ClearDisplayedThumbnails();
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
            CancelThumbnailLoading();
            ClearDisplayedThumbnails();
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
                SetThumbnailPlaceholders();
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
                StartThumbnailLoading(entries, generation);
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

        private void SetThumbnailPlaceholders()
        {
            if (replayDataGridView.Rows.Count == 0)
            {
                return;
            }

            if (thumbnailPlaceholder == null)
            {
                thumbnailPlaceholder = new Bitmap(160, 90);
                using Graphics graphics = Graphics.FromImage(thumbnailPlaceholder);
                graphics.Clear(Color.FromArgb(38, 43, 50));
            }

            foreach (DataGridViewRow row in replayDataGridView.Rows)
            {
                row.Cells[previewColumn.Index].Value = thumbnailPlaceholder;
                if (row.DataBoundItem is ReplayEntry replay)
                {
                    row.Cells[infoColumn.Index].ToolTipText = replay.Filename;
                }
            }
        }

        private void StartThumbnailLoading(IReadOnlyList<ReplayEntry> entries, int generation)
        {
            if (entries.Count == 0)
            {
                return;
            }

            CancellationTokenSource cancellation = new();
            thumbnailCancellation = cancellation;
            _ = LoadThumbnailsAsync(entries, generation, cancellation);
        }

        private async Task LoadThumbnailsAsync(IReadOnlyList<ReplayEntry> entries, int generation, CancellationTokenSource cancellation)
        {
            CancellationToken token = cancellation.Token;
            try
            {
                foreach (ReplayEntry replay in entries)
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        using PendingThumbnailFrames pending = await Task.Run(async () =>
                        {
                            IReadOnlyList<byte[]> thumbnails = await thumbnailService.GetThumbnailsAsync(replay.FullPath, token).ConfigureAwait(false);
                            return DecodeThumbnailFrames(thumbnails, token);
                        }, token);
                        if (token.IsCancellationRequested || generation != refreshGeneration || !Visible || IsDisposed || Disposing)
                        {
                            return;
                        }

                        DataGridViewRow? row = FindReplayRow(replay);
                        if (row == null)
                        {
                            continue;
                        }

                        Bitmap[]? frames = pending.Take();
                        if (frames == null)
                        {
                            return;
                        }

                        bool added = false;
                        bool attached = false;
                        try
                        {
                            displayedThumbnails.Add(replay, frames);
                            added = true;
                            row.Cells[previewColumn.Index].Value = frames[thumbnailFrameIndex];
                            attached = true;
                        }
                        finally
                        {
                            if (!attached)
                            {
                                if (added)
                                {
                                    displayedThumbnails.Remove(replay);
                                    row.Cells[previewColumn.Index].Value = thumbnailPlaceholder;
                                }
                                foreach (Bitmap frame in frames)
                                {
                                    frame.Dispose();
                                }
                            }
                        }
                        if (!thumbnailAnimationTimer.Enabled)
                        {
                            thumbnailAnimationTimer.Start();
                        }
                    }
                    catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or
                        TimeoutException or System.ComponentModel.Win32Exception or ArgumentException or
                        InvalidOperationException or System.Runtime.InteropServices.ExternalException or
                        System.Security.SecurityException or NotSupportedException or OutOfMemoryException)
                    {
                        System.Diagnostics.Trace.TraceWarning("Thumbnail unavailable for {0}: {1}", replay.FullPath, exception);
                        if (!token.IsCancellationRequested && generation == refreshGeneration && Visible && !IsDisposed && !Disposing)
                        {
                            DataGridViewRow? row = FindReplayRow(replay);
                            if (row != null)
                            {
                                row.Cells[previewColumn.Index].ToolTipText = "Preview unavailable.";
                            }
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
            finally
            {
                if (ReferenceEquals(thumbnailCancellation, cancellation))
                {
                    thumbnailCancellation = null;
                }
                cancellation.Dispose();
            }
        }

        private DataGridViewRow? FindReplayRow(ReplayEntry replay)
        {
            foreach (DataGridViewRow row in replayDataGridView.Rows)
            {
                if (row.DataBoundItem is ReplayEntry current && ReferenceEquals(current, replay) &&
                    string.Equals(current.FullPath, replay.FullPath, StringComparison.OrdinalIgnoreCase))
                {
                    return row;
                }
            }
            return null;
        }

        private static PendingThumbnailFrames DecodeThumbnailFrames(IReadOnlyList<byte[]> thumbnails, CancellationToken token)
        {
            if (thumbnails.Count != ThumbnailFrameCount)
            {
                throw new InvalidDataException("The replay does not have a complete thumbnail set.");
            }

            List<Bitmap> frames = new(ThumbnailFrameCount);
            try
            {
                foreach (byte[] thumbnail in thumbnails)
                {
                    token.ThrowIfCancellationRequested();
                    using MemoryStream stream = new(thumbnail, writable: false);
                    using Image decoded = Image.FromStream(stream);
                    frames.Add(new Bitmap(decoded));
                }

                PendingThumbnailFrames pending = new(frames.ToArray(), token);
                frames.Clear();
                return pending;
            }
            finally
            {
                foreach (Bitmap frame in frames)
                {
                    frame.Dispose();
                }
            }
        }

        private void ThumbnailAnimationTimer_Tick(object? sender, EventArgs e)
        {
            if (!Visible || IsDisposed || Disposing || displayedThumbnails.Count == 0)
            {
                thumbnailAnimationTimer.Stop();
                return;
            }

            thumbnailFrameIndex = (thumbnailFrameIndex + 1) % ThumbnailFrameCount;
            foreach (DataGridViewRow row in replayDataGridView.Rows)
            {
                if (row.DataBoundItem is ReplayEntry replay && displayedThumbnails.TryGetValue(replay, out Bitmap[]? frames))
                {
                    row.Cells[previewColumn.Index].Value = frames[thumbnailFrameIndex];
                }
            }
        }

        private void CancelThumbnailLoading()
        {
            CancellationTokenSource? cancellation = thumbnailCancellation;
            thumbnailCancellation = null;
            cancellation?.Cancel();
        }

        private void ClearDisplayedThumbnails()
        {
            thumbnailAnimationTimer.Stop();
            thumbnailFrameIndex = 0;
            foreach (DataGridViewRow row in replayDataGridView.Rows)
            {
                row.Cells[previewColumn.Index].Value = thumbnailPlaceholder;
                row.Cells[previewColumn.Index].ToolTipText = string.Empty;
            }
            foreach (Bitmap[] frames in displayedThumbnails.Values)
            {
                foreach (Bitmap frame in frames)
                {
                    frame.Dispose();
                }
            }
            displayedThumbnails.Clear();
        }

        private sealed class PendingThumbnailFrames : IDisposable
        {
            private readonly object sync = new();
            private readonly CancellationTokenRegistration cancellationRegistration;
            private Bitmap[]? frames;

            public PendingThumbnailFrames(Bitmap[] frames, CancellationToken token)
            {
                this.frames = frames;
                cancellationRegistration = token.Register(static state => ((PendingThumbnailFrames)state!).Discard(), this);
            }

            public Bitmap[]? Take()
            {
                lock (sync)
                {
                    Bitmap[]? result = frames;
                    frames = null;
                    return result;
                }
            }

            public void Dispose()
            {
                cancellationRegistration.Dispose();
                Discard();
            }

            private void Discard()
            {
                Bitmap[]? discarded;
                lock (sync)
                {
                    discarded = frames;
                    frames = null;
                }
                if (discarded != null)
                {
                    foreach (Bitmap frame in discarded)
                    {
                        frame.Dispose();
                    }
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
            try
            {
                using JsonDocument document = JsonDocument.Parse(File.ReadAllText(SortSettingsFilePath));
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    throw new JsonException("Replay browser settings must be a JSON object.");
                }
                if (root.TryGetProperty(nameof(SortSettings.SortOption), out JsonElement sort) &&
                    sort.ValueKind == JsonValueKind.String && IsValidSortOption(sort.GetString()))
                {
                    browserSettings.SortOption = sort.GetString()!;
                }
                browserSettings.Width = ReadDimension(root, nameof(SortSettings.Width));
                browserSettings.Height = ReadDimension(root, nameof(SortSettings.Height));
                browserSettings.InfoColumnWidth = ReadDimension(root, nameof(SortSettings.InfoColumnWidth));
                browserSettings.LayoutVersion = ReadDimension(root, nameof(SortSettings.LayoutVersion));
            }
            catch (FileNotFoundException)
            {
            }
            catch (DirectoryNotFoundException)
            {
            }
            catch (JsonException exception)
            {
                System.Diagnostics.Trace.TraceWarning("Invalid replay browser settings: {0}", exception.Message);
            }
            catch (IOException exception)
            {
                settingsReadable = false;
                System.Diagnostics.Trace.TraceWarning("Could not read replay browser settings: {0}", exception.Message);
            }
            catch (UnauthorizedAccessException exception)
            {
                settingsReadable = false;
                System.Diagnostics.Trace.TraceWarning("Could not read replay browser settings: {0}", exception.Message);
            }

            restoringSortOption = true;
            try
            {
                int index = sortComboBox.Items.IndexOf(browserSettings.SortOption);
                sortComboBox.SelectedIndex = index >= 0 ? index : 0;
            }
            finally
            {
                restoringSortOption = false;
            }
        }

        private void SaveSortOption()
        {
            browserSettings.SortOption = GetSelectedSortOption();
            settingsDirty = true;
            SaveSettings();
        }

        private void SaveSettings()
        {
            if (!settingsDirty)
            {
                return;
            }
            if (!settingsReadable)
            {
                System.Diagnostics.Trace.TraceWarning("Replay browser settings were not saved because the existing settings could not be read.");
                return;
            }

            try
            {
                string directory = Path.GetDirectoryName(SortSettingsFilePath)!;
                Directory.CreateDirectory(directory);
                browserSettings.LayoutVersion = CompactLayoutVersion;
                string json = JsonSerializer.Serialize(
                    browserSettings,
                    new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SortSettingsFilePath, json);
                settingsDirty = false;
            }
            catch (JsonException exception)
            {
                System.Diagnostics.Trace.TraceWarning("Could not serialize replay browser settings: {0}", exception.Message);
            }
            catch (IOException exception)
            {
                System.Diagnostics.Trace.TraceWarning("Could not save replay browser settings: {0}", exception.Message);
            }
            catch (UnauthorizedAccessException exception)
            {
                System.Diagnostics.Trace.TraceWarning("Could not save replay browser settings: {0}", exception.Message);
            }
        }

        private static int? ReadDimension(JsonElement root, string name)
        {
            if (!root.TryGetProperty(name, out JsonElement value) || value.ValueKind == JsonValueKind.Null)
            {
                return null;
            }
            if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int dimension) && dimension > 0)
            {
                return dimension;
            }
            System.Diagnostics.Trace.TraceWarning("Invalid replay browser setting: {0}", name);
            return null;
        }

        private void RestoreBrowserDimensions()
        {
            if (browserSettings.Width == null && browserSettings.Height == null && browserSettings.InfoColumnWidth == null)
            {
                return;
            }

            Rectangle workingArea = Screen.FromControl(Owner ?? this).WorkingArea;
            int maxWidth = Math.Max(MinimumSize.Width, workingArea.Width);
            int maxHeight = Math.Max(MinimumSize.Height, workingArea.Height);
            int savedInfoWidth = browserSettings.InfoColumnWidth.HasValue
                ? ScaleSavedDimension(browserSettings.InfoColumnWidth.Value, infoColumn.MinimumWidth, maxWidth)
                : infoColumn.Width;
            int width = browserSettings.Width.HasValue
                ? ScaleSavedDimension(browserSettings.Width.Value, MinimumSize.Width, maxWidth)
                : Math.Clamp(Width, MinimumSize.Width, maxWidth);
            int height = browserSettings.Height.HasValue
                ? ScaleSavedDimension(browserSettings.Height.Value, MinimumSize.Height, maxHeight)
                : Math.Clamp(Height, MinimumSize.Height, maxHeight);
            bool migrated = false;
            if (browserSettings.LayoutVersion.GetValueOrDefault() < CompactLayoutVersion)
            {
                int chromeWidth = Width - ClientSize.Width;
                int chromeHeight = Height - ClientSize.Height;
                int tolerance = Math.Max(1, (int)Math.Ceiling(DeviceDpi / 96D));
                int oldDefaultWidth = (int)Math.Round(334D * DeviceDpi / 96D) + chromeWidth;
                int oldPadding = 2 * (int)Math.Round(4D * DeviceDpi / 96D) +
                    2 * (int)Math.Round(3D * DeviceDpi / 96D);
                int oldAutoWidth = previewColumn.Width + savedInfoWidth + GetScrollbarWidth() + oldPadding + chromeWidth;
                if (browserSettings.Width.HasValue &&
                    (Math.Abs(width - oldDefaultWidth) <= tolerance || Math.Abs(width - oldAutoWidth) <= tolerance))
                {
                    width = Math.Clamp(chromeWidth + browserLayout.Padding.Horizontal + replayDataGridView.Margin.Horizontal +
                        previewColumn.Width + savedInfoWidth + 1, MinimumSize.Width, maxWidth);
                    browserSettings.Width = ToLogicalDimension(width);
                    migrated = true;
                }

                int oldDefaultHeight = (int)Math.Round(680D * DeviceDpi / 96D) + chromeHeight;
                int olderDefaultHeight = (int)Math.Round(690D * DeviceDpi / 96D) + chromeHeight;
                if (browserSettings.Height.HasValue &&
                    (Math.Abs(height - oldDefaultHeight) <= tolerance || Math.Abs(height - olderDefaultHeight) <= tolerance))
                {
                    height = Math.Clamp(Height, MinimumSize.Height, maxHeight);
                    browserSettings.Height = null;
                    migrated = true;
                }
            }
            Size = new Size(width, height);
            browserLayout.PerformLayout();

            int maxInfoWidth = Math.Max(infoColumn.MinimumWidth,
                replayDataGridView.ClientSize.Width - previewColumn.Width - GetRequiredScrollbarWidth() - 1);
            int infoWidth = browserSettings.InfoColumnWidth.HasValue
                ? ScaleSavedDimension(browserSettings.InfoColumnWidth.Value, infoColumn.MinimumWidth, maxInfoWidth)
                : Math.Clamp(infoColumn.Width, infoColumn.MinimumWidth, maxInfoWidth);
            infoColumn.Width = infoWidth;
            restoredDimensions = true;
            if (migrated)
            {
                settingsDirty = true;
                SaveSettings();
            }
        }

        private int GetScrollbarWidth()
        {
            return replayDataGridView.Controls.OfType<VScrollBar>().FirstOrDefault()?.Width
                ?? SystemInformation.VerticalScrollBarWidth;
        }

        private int GetRequiredScrollbarWidth()
        {
            int requiredHeight = (replayDataGridView.ColumnHeadersVisible ? replayDataGridView.ColumnHeadersHeight : 0) +
                VisibleReplayCount * replayDataGridView.RowTemplate.Height;
            return replayDataGridView.ClientSize.Height < requiredHeight ? GetScrollbarWidth() : 0;
        }

        private int ScaleSavedDimension(int logicalValue, int minimum, int maximum)
        {
            double scaled = logicalValue * (double)DeviceDpi / 96D;
            return (int)Math.Round(Math.Clamp(scaled, minimum, maximum), MidpointRounding.AwayFromZero);
        }

        private int ToLogicalDimension(int value)
        {
            return (int)Math.Round(value * 96D / DeviceDpi, MidpointRounding.AwayFromZero);
        }

        private void SavePendingDimensions()
        {
            if (!hasBeenShown)
            {
                return;
            }
            if (windowSizeChangedByUser)
            {
                Rectangle normalBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                if (normalBounds.Width > 0 && normalBounds.Height > 0)
                {
                    if (userAdjustedHeight)
                    {
                        preferredWindowHeight = normalBounds.Height;
                    }
                    browserSettings.Width = ToLogicalDimension(normalBounds.Width);
                    browserSettings.Height = preferredWindowHeight > 0 ? ToLogicalDimension(preferredWindowHeight) : null;
                    settingsDirty = true;
                }
                windowSizeChangedByUser = false;
                userAdjustedHeight = false;
            }
            if (infoWidthChangedByUser)
            {
                browserSettings.InfoColumnWidth = ToLogicalDimension(infoColumn.Width);
                infoWidthChangedByUser = false;
                settingsDirty = true;
            }
            SaveSettings();
        }

        private static bool IsValidSortOption(string? sortOption)
        {
            return sortOption is SortNewestFirst or SortOldestFirst or
                SortFilenameAscending or SortFilenameDescending;
        }

        private sealed class SortSettings
        {
            public string SortOption { get; set; } = SortNewestFirst;
            public int? Width { get; set; }
            public int? Height { get; set; }
            public int? InfoColumnWidth { get; set; }
            public int? LayoutVersion { get; set; }
        }

        private void ReplayDataGridView_MouseDown(object? sender, MouseEventArgs e)
        {
            infoDividerDragGeneration++;
            Rectangle header = replayDataGridView.GetCellDisplayRectangle(infoColumn.Index, -1, false);
            draggingInfoDivider = e.Button == MouseButtons.Left && e.Y >= header.Top && e.Y < header.Bottom &&
                e.X >= header.Right - 4 && e.X < header.Right;
            if (draggingInfoDivider)
            {
                infoDividerStartX = replayDataGridView.PointToScreen(e.Location).X;
                infoDividerStartWidth = infoColumn.Width;
            }
        }

        private void ReplayDataGridView_MouseUp(object? sender, MouseEventArgs e)
        {
            if (draggingInfoDivider && e.Button == MouseButtons.Left && infoColumn.Width == infoDividerStartWidth)
            {
                int distance = replayDataGridView.PointToScreen(e.Location).X - infoDividerStartX;
                if (distance > 0)
                {
                    int otherWidth = Width - replayDataGridView.ClientSize.Width + previewColumn.Width +
                        GetRequiredScrollbarWidth() + 1;
                    int maxInfoWidth = Math.Max(infoColumn.MinimumWidth,
                        Screen.FromControl(this).WorkingArea.Width - otherWidth);
                    int newWidth = (int)Math.Min((long)infoDividerStartWidth + distance, maxInfoWidth);
                    if (newWidth > infoColumn.Width)
                    {
                        infoColumn.Width = newWidth;
                        infoWidthChangedByUser = true;
                        windowSizeChangedByUser = true;
                        ResizeForInfoColumn();
                    }
                }
            }
            draggingInfoDivider = false;
            if (infoWidthChangedByUser)
            {
                SavePendingDimensions();
            }
        }

        private void ReplayDataGridView_MouseCaptureChanged(object? sender, EventArgs e)
        {
            if (!replayDataGridView.Capture && infoWidthChangedByUser)
            {
                SavePendingDimensions();
            }
            if (!replayDataGridView.Capture && draggingInfoDivider && IsHandleCreated && !IsDisposed && !Disposing)
            {
                int generation = infoDividerDragGeneration;
                BeginInvoke(new Action(() =>
                {
                    if (generation == infoDividerDragGeneration)
                    {
                        draggingInfoDivider = false;
                    }
                }));
            }
        }

        private void ReplayDataGridView_ColumnWidthChanged(object? sender, DataGridViewColumnEventArgs e)
        {
            if (e.Column != infoColumn || !hasBeenShown || !replayDataGridView.Capture || adjustingColumnWidth || IsDisposed || Disposing)
            {
                return;
            }

            infoWidthChangedByUser = true;
            windowSizeChangedByUser = true;
            ResizeForInfoColumn();
        }

        private void ResizeForInfoColumn()
        {
            int desiredGridWidth = previewColumn.Width + infoColumn.Width + GetRequiredScrollbarWidth() + 1;
            int desiredWidth = Width + desiredGridWidth - replayDataGridView.ClientSize.Width;
            int maximumWidth = Math.Max(MinimumSize.Width, Screen.FromControl(this).WorkingArea.Width);
            try
            {
                adjustingColumnWidth = true;
                Width = Math.Clamp(desiredWidth, MinimumSize.Width, maximumWidth);
            }
            finally
            {
                adjustingColumnWidth = false;
            }
        }

        private async void ReplayDataGridView_CellMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || e.Clicks != 1 || e.RowIndex < 0 ||
                e.ColumnIndex != previewColumn.Index || e.RowIndex >= replayDataGridView.Rows.Count ||
                replayDataGridView.Rows[e.RowIndex].DataBoundItem is not ReplayEntry replay)
            {
                return;
            }

            Rectangle cell = replayDataGridView.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, false);
            Point position = replayDataGridView.PointToScreen(new Point(cell.Left + e.X, cell.Top + e.Y));
            long now = Environment.TickCount64;
            Size doubleClickSize = SystemInformation.DoubleClickSize;
            if (string.Equals(lastPreviewClickPath, replay.FullPath, StringComparison.OrdinalIgnoreCase) &&
                now - lastPreviewClickTime <= SystemInformation.DoubleClickTime &&
                Math.Abs((long)position.X - lastPreviewClickPosition.X) * 2 <= doubleClickSize.Width &&
                Math.Abs((long)position.Y - lastPreviewClickPosition.Y) * 2 <= doubleClickSize.Height)
            {
                return;
            }

            lastPreviewClickPath = replay.FullPath;
            lastPreviewClickPosition = position;
            lastPreviewClickTime = now;
            await LoadReplayAsync(replay);
        }

        private async void ReplayDataGridView_CellMouseDoubleClick(object? sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || e.RowIndex < 0 ||
                e.ColumnIndex != infoColumn.Index || e.RowIndex >= replayDataGridView.Rows.Count)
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

        private sealed record ReplayEntry(string Filename, DateTime DateTime, string FileSize, string FullPath)
        {
            public string Info
            {
                get
                {
                    if (System.DateTime.TryParseExact(Filename, "'Replay 'yyyy-MM-dd HH-mm-ss'.mp4'",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime timestamp))
                    {
                        return $"Replay{Environment.NewLine}{timestamp.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}{Environment.NewLine}{timestamp.ToString("HH:mm:ss", CultureInfo.InvariantCulture)}";
                    }

                    return $"{Filename}{Environment.NewLine}{DateTime:yyyy-MM-dd HH:mm:ss}";
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !resourcesDisposed)
            {
                SavePendingDimensions();
                resourcesDisposed = true;
                obsWebSocketClient.ConnectionStateChanged -= ObsWebSocketClient_ConnectionStateChanged;
                CancelThumbnailLoading();
                ClearDisplayedThumbnails();
                thumbnailAnimationTimer.Dispose();
                replayDataGridView.DataSource = null;
                thumbnailPlaceholder?.Dispose();
                thumbnailPlaceholder = null;
                refreshCancellation.Cancel();
                refreshCancellation.Dispose();
                components?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
