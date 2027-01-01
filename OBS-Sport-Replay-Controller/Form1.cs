using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace OBS_Sport_Replay_Controller
{
    public partial class Form1 : Form
    {
        private const int PersistedColumnCount = 4;
        private const int PersistedRowCount = 2;
        private const int ObsNotReadyStatus = 207;
        private const int DiscoveryAttempts = 4;
        private static readonly TimeSpan StartupConnectionTimeout = TimeSpan.FromSeconds(15);
        private static readonly string LayoutFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OBS Sport Replay Controller",
            "replay-layout.json");
        private static readonly string WindowSettingsFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OBS Sport Replay Controller",
            "window-settings.json");
        private static readonly string ConnectionSettingsFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OBS Sport Replay Controller",
            "connection-settings.json");
        private bool restoringWindowSettings;
        private bool restoringConnectionSettings;
        private readonly ObsWebSocketClient obsWebSocketClient = new();
        private readonly SettingsForm settingsForm;
        private readonly ReplayBrowserForm replayBrowserForm;
        private readonly TextBox hostTextBox;
        private readonly NumericUpDown portNumericUpDown;
        private readonly TextBox passwordTextBox;
        private readonly TextBox replayFolderTextBox;
        private readonly CheckBox rememberPasswordCheckBox;
        private readonly Button connectButton;
        private readonly Button disconnectButton;
        private readonly Label connectionStatusLabel;
        private readonly ComboBox osrpSourceComboBox;
        private readonly Label osrpSourcesStatusLabel;
        private readonly Label connectionSettingsStatusLabel;
        private readonly CheckBox alwaysOnTopCheckBox;
        private bool closeCleanupStarted;
        private bool allowFormClose;
        private bool startupConnectionSettingsValid = true;
        private bool startupConnectionScheduled;
        private bool manualConnectionStarted;
        private bool connectionAttemptInProgress;
        private CancellationTokenSource? startupConnectionCancellation;
        private Task? startupConnectionTask;
        private int sourceDiscoveryGeneration;
        private int activityGeneration;
        private long activityConnectionId;
        private long processedEventRevision;
        private long selectionEventRevision;
        private bool? selectedSourceActive;
        private bool sceneCollectionChanging;
        private Button? pressedReplayButton;
        private Button? draggedReplayButton;
        private Point replayButtonMouseDownLocation;

        public string? SelectedInputUuid { get; private set; }

        public string? SelectedInputName { get; private set; }

        public Form1()
        {
            InitializeComponent();
            settingsForm = new SettingsForm();
            replayFolderTextBox = settingsForm.replayFolderTextBox;
            replayBrowserForm = new ReplayBrowserForm(
                obsWebSocketClient,
                () => SelectedInputUuid,
                () => replayFolderTextBox.Text);
            hostTextBox = settingsForm.hostTextBox;
            portNumericUpDown = settingsForm.portNumericUpDown;
            passwordTextBox = settingsForm.passwordTextBox;
            rememberPasswordCheckBox = settingsForm.rememberPasswordCheckBox;
            connectButton = settingsForm.connectButton;
            disconnectButton = settingsForm.disconnectButton;
            connectionStatusLabel = settingsForm.connectionStatusLabel;
            osrpSourceComboBox = settingsForm.osrpSourceComboBox;
            osrpSourcesStatusLabel = settingsForm.osrpSourcesStatusLabel;
            connectionSettingsStatusLabel = settingsForm.connectionSettingsStatusLabel;
            alwaysOnTopCheckBox = settingsForm.alwaysOnTopCheckBox;
            alwaysOnTopCheckBox.CheckedChanged += AlwaysOnTopCheckBox_CheckedChanged;
            RestoreButtonLayout();
            RestoreWindowSettings();
            RestoreConnectionSettings();
            obsWebSocketClient.ConnectionStateChanged += ObsWebSocketClient_ConnectionStateChanged;
            obsWebSocketClient.ObsEventReceived += ObsWebSocketClient_ObsEventReceived;
            connectButton.Click += ConnectButton_Click;
            disconnectButton.Click += DisconnectButton_Click;
            osrpSourceComboBox.SelectedIndexChanged += OsrpSourceComboBox_SelectedIndexChanged;
            hostTextBox.TextChanged += ConnectionSetting_Changed;
            portNumericUpDown.ValueChanged += ConnectionSetting_Changed;
            passwordTextBox.TextChanged += ConnectionSetting_Changed;
            rememberPasswordCheckBox.CheckedChanged += ConnectionSetting_Changed;
            replayFolderTextBox.TextChanged += ReplayFolderSetting_Changed;
            foreach (Button button in GetReplayButtons())
            {
                button.Click += ReplayButton_Click;
                button.MouseMove += ReplayButton_MouseMove;
                button.MouseUp += ReplayButton_MouseUp;
            }

            Shown += Form1_Shown;
            FormClosing += Form1_FormClosing;
            UpdateConnectionControls(obsWebSocketClient.State);
        }

        internal void SetApplicationIcon(Icon icon)
        {
            Icon = icon;
            settingsForm.Icon = icon;
            replayBrowserForm.Icon = icon;
        }

        private void Form1_Load(object? sender, EventArgs e)
        {
            UpdateResponsiveLayouts();
        }

        private async void Form1_Shown(object? sender, EventArgs e)
        {
            if (startupConnectionScheduled || DesignMode ||
                System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime)
            {
                return;
            }
            startupConnectionScheduled = true;
            await Task.Yield();
            if (closeCleanupStarted || IsDisposed || Disposing || manualConnectionStarted ||
                connectionAttemptInProgress || obsWebSocketClient.State != ObsWebSocketConnectionState.Disconnected)
            {
                return;
            }
            if (!startupConnectionSettingsValid)
            {
                connectionStatusLabel.Text = "Automatic connection skipped. Check saved connection settings.";
                return;
            }

            startupConnectionTask = ConnectToObsAsync(automatic: true);
            await startupConnectionTask;
        }

        private void SetupButton_Click(object? sender, EventArgs e)
        {
            if (!settingsForm.Visible) settingsForm.Show(this);
            else { settingsForm.BringToFront(); settingsForm.Activate(); }
        }

        private void ReplayBrowserButton_Click(object? sender, EventArgs e)
        {
            replayBrowserForm.TopMost = TopMost;
            if (!replayBrowserForm.Visible)
            {
                replayBrowserForm.Show(this);
            }
            else
            {
                replayBrowserForm.BringToFront();
                replayBrowserForm.Activate();
            }
        }

        private async void ConnectButton_Click(object? sender, EventArgs e)
        {
            manualConnectionStarted = true;
            await ConnectToObsAsync(automatic: false);
        }

        private async Task ConnectToObsAsync(bool automatic)
        {
            if (closeCleanupStarted || IsDisposed || Disposing || connectionAttemptInProgress ||
                obsWebSocketClient.State != ObsWebSocketConnectionState.Disconnected)
            {
                return;
            }

            connectionAttemptInProgress = true;
            try
            {
                string host = hostTextBox.Text.Trim();
                int port = decimal.ToInt32(portNumericUpDown.Value);
                string password = passwordTextBox.Text;
                if (!automatic)
                {
                    SaveConnectionSettings();
                }
                connectButton.Enabled = false;
                disconnectButton.Enabled = false;

                if (automatic)
                {
                    using CancellationTokenSource cancellation = new();
                    startupConnectionCancellation = cancellation;
                    try
                    {
                        await ConnectAtStartupAsync(host, port, string.IsNullOrEmpty(password) ? null : password, cancellation);
                    }
                    finally
                    {
                        startupConnectionCancellation = null;
                    }
                }
                else
                {
                    await obsWebSocketClient.ConnectAsync(host, port, string.IsNullOrEmpty(password) ? null : password);
                }
            }
            catch (Exception exception)
            {
                if (!closeCleanupStarted && !IsDisposed && !Disposing)
                {
                    UpdateConnectionControls(obsWebSocketClient.State);
                    if (automatic)
                    {
                        connectionSettingsStatusLabel.Text = exception is TimeoutException
                            ? "Automatic connection timed out. Check OBS and connect manually."
                            : "Automatic connection failed. Check OBS settings and connect manually.";
                    }
                    else
                    {
                        MessageBox.Show(
                            this,
                            "Unable to connect to OBS. Check the host, port, password, and OBS WebSocket settings.",
                            "OBS Connection Error",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                }
            }
            finally
            {
                connectionAttemptInProgress = false;
                if (!closeCleanupStarted && !IsDisposed && !Disposing)
                {
                    UpdateConnectionControls(obsWebSocketClient.State);
                }
            }
        }

        private async Task ConnectAtStartupAsync(string host, int port, string? password, CancellationTokenSource cancellation)
        {
            using CancellationTokenSource deadlineCancellation = new();
            Task connectionTask = obsWebSocketClient.ConnectAsync(host, port, password, cancellation.Token);
            Task deadlineTask = Task.Delay(StartupConnectionTimeout, deadlineCancellation.Token);
            bool timedOut = false;
            try
            {
                Task completed = await Task.WhenAny(connectionTask, deadlineTask).ConfigureAwait(false);
                if (completed == deadlineTask && !connectionTask.IsCompleted && !obsWebSocketClient.IsConnected)
                {
                    timedOut = true;
                    cancellation.Cancel();
                }

                try
                {
                    await connectionTask.ConfigureAwait(false);
                }
                catch (OperationCanceledException exception) when (timedOut)
                {
                    throw new TimeoutException("The automatic OBS connection timed out.", exception);
                }
            }
            finally
            {
                deadlineCancellation.Cancel();
            }
        }

        private async void DisconnectButton_Click(object? sender, EventArgs e)
        {
            disconnectButton.Enabled = false;

            try
            {
                await obsWebSocketClient.DisconnectAsync();
            }
            catch (Exception)
            {
                if (!closeCleanupStarted)
                {
                    UpdateConnectionControls(obsWebSocketClient.State);
                    MessageBox.Show(
                        this,
                        "Unable to disconnect cleanly from OBS.",
                        "OBS Connection Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private void ObsWebSocketClient_ConnectionStateChanged(
            object? sender,
            ObsWebSocketConnectionStateChangedEventArgs e)
        {
            if (closeCleanupStarted || IsDisposed || Disposing || !IsHandleCreated)
            {
                return;
            }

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
            if (closeCleanupStarted || obsWebSocketClient.State != state)
            {
                return;
            }

            activityConnectionId = obsWebSocketClient.ConnectionId;
            processedEventRevision = obsWebSocketClient.EventRevision;
            sceneCollectionChanging = obsWebSocketClient.IsSceneCollectionChanging;
            UpdateConnectionControls(state);
            sourceDiscoveryGeneration++;
            ClearOsrpSources(state == ObsWebSocketConnectionState.Connected
                ? "Discovering OSRP sources..."
                : "Not connected to OBS.");

            if (state == ObsWebSocketConnectionState.Connected && !sceneCollectionChanging)
            {
                _ = DiscoverOsrpSourcesAsync(sourceDiscoveryGeneration);
            }
        }

        private async Task DiscoverOsrpSourcesAsync(
            int generation,
            string? preferredInputUuid = null,
            bool selectFirstIfNoPreferred = true)
        {
            long connectionId = obsWebSocketClient.ConnectionId;
            try
            {
                if (connectionId == 0 || obsWebSocketClient.IsSceneCollectionChanging)
                {
                    return;
                }

                IReadOnlyList<ObsInput> sources;
                for (int attempt = 1; ; attempt++)
                {
                    if (closeCleanupStarted || generation != sourceDiscoveryGeneration ||
                        connectionId != obsWebSocketClient.ConnectionId || obsWebSocketClient.IsSceneCollectionChanging)
                    {
                        return;
                    }

                    try
                    {
                        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
                        sources = await obsWebSocketClient.GetInputListAsync(timeout.Token);
                        break;
                    }
                    catch (ObsWebSocketRequestException exception) when (exception.Code == ObsNotReadyStatus && attempt < DiscoveryAttempts)
                    {
                        await Task.Delay(TimeSpan.FromMilliseconds(750));
                    }
                }

                if (closeCleanupStarted || generation != sourceDiscoveryGeneration ||
                    connectionId != obsWebSocketClient.ConnectionId || obsWebSocketClient.IsSceneCollectionChanging)
                {
                    return;
                }

                osrpSourceComboBox.BeginUpdate();
                try
                {
                    osrpSourceComboBox.DataSource = null;
                    osrpSourceComboBox.Items.Clear();
                    foreach (ObsInput source in sources)
                    {
                        osrpSourceComboBox.Items.Add(source);
                    }

                    osrpSourceComboBox.DisplayMember = nameof(ObsInput.InputName);
                    int preferredIndex = preferredInputUuid == null
                        ? -1
                        : sources.ToList().FindIndex(source => source.InputUuid == preferredInputUuid);
                    osrpSourceComboBox.SelectedIndex = preferredIndex >= 0
                        ? preferredIndex
                        : preferredInputUuid == null && selectFirstIfNoPreferred && sources.Count > 0
                            ? 0
                            : -1;
                }
                finally
                {
                    osrpSourceComboBox.EndUpdate();
                }

                osrpSourcesStatusLabel.Text = sources.Count == 0
                    ? "No OSRP sources found."
                    : $"Found {sources.Count} OSRP source(s).";
                osrpSourceComboBox.Enabled = sources.Count > 0;
                UpdateSelectedOsrpSource();
            }
            catch (ObsWebSocketRequestException exception) when (exception.Code == ObsNotReadyStatus)
            {
                if (!closeCleanupStarted && generation == sourceDiscoveryGeneration &&
                    connectionId == obsWebSocketClient.ConnectionId && !obsWebSocketClient.IsSceneCollectionChanging)
                {
                    osrpSourcesStatusLabel.Text = "OBS is not ready. Finish loading OBS, then reconnect.";
                }
            }
            catch (Exception)
            {
                if (!closeCleanupStarted && generation == sourceDiscoveryGeneration &&
                    connectionId == obsWebSocketClient.ConnectionId && !obsWebSocketClient.IsSceneCollectionChanging)
                {
                    osrpSourcesStatusLabel.Text = "Source discovery failed. Check the OBS connection.";
                }
            }
        }

        private void ClearOsrpSources(string status)
        {
            osrpSourceComboBox.DataSource = null;
            osrpSourceComboBox.Items.Clear();
            osrpSourceComboBox.Enabled = false;
            SelectedInputUuid = null;
            SelectedInputName = null;
            activityGeneration++;
            selectedSourceActive = null;
            UpdateSourceIndicator();
            osrpSourcesStatusLabel.Text = status;
        }

        private void OsrpSourceComboBox_SelectedIndexChanged(object? sender, EventArgs e)
        {
            UpdateSelectedOsrpSource();
        }

        private void UpdateSelectedOsrpSource()
        {
            string? previousUuid = SelectedInputUuid;
            ObsInput? selectedSource = osrpSourceComboBox.SelectedItem as ObsInput;
            SelectedInputUuid = selectedSource?.InputUuid;
            SelectedInputName = selectedSource?.InputName;
            if (previousUuid != SelectedInputUuid)
            {
                activityGeneration++;
                selectionEventRevision = obsWebSocketClient.EventRevision;
                selectedSourceActive = null;
                UpdateSourceIndicator();
                if (SelectedInputUuid != null && !sceneCollectionChanging && !obsWebSocketClient.IsSceneCollectionChanging)
                {
                    _ = RefreshSelectedSourceActivityAsync();
                }
            }
        }

        private void ObsWebSocketClient_ObsEventReceived(object? sender, ObsWebSocketEventArgs e)
        {
            if (IsDisposed || Disposing || !IsHandleCreated)
            {
                return;
            }

            try
            {
                BeginInvoke(new Action(() => ApplyObsEvent(e)));
            }
            catch (InvalidOperationException) when (IsDisposed || Disposing || !IsHandleCreated)
            {
            }
        }

        private void ApplyObsEvent(ObsWebSocketEventArgs e)
        {
            if (closeCleanupStarted || e.ConnectionId != obsWebSocketClient.ConnectionId ||
                e.ConnectionId != activityConnectionId)
            {
                return;
            }

            processedEventRevision = Math.Max(processedEventRevision, e.Revision);
            if (e.EventType == "CurrentSceneCollectionChanging")
            {
                sceneCollectionChanging = true;
                sourceDiscoveryGeneration++;
                ClearOsrpSources("OBS scene collection is changing.");
            }
            else if (e.EventType == "CurrentSceneCollectionChanged")
            {
                sceneCollectionChanging = false;
                sourceDiscoveryGeneration++;
                ClearOsrpSources("Discovering OSRP sources...");
                _ = DiscoverOsrpSourcesAsync(sourceDiscoveryGeneration);
            }
            else if (!sceneCollectionChanging && e.EventData.ValueKind == JsonValueKind.Object)
            {
                string? uuid = e.EventData.TryGetProperty("inputUuid", out JsonElement uuidValue) &&
                    uuidValue.ValueKind == JsonValueKind.String ? uuidValue.GetString() : null;
                if (e.EventType == "InputActiveStateChanged" && uuid == null)
                {
                    activityGeneration++;
                    selectedSourceActive = null;
                }
                else if (uuid == SelectedInputUuid && uuid != null)
                {
                    if (e.EventType == "InputActiveStateChanged" && e.Revision > selectionEventRevision)
                    {
                        activityGeneration++;
                        selectedSourceActive = e.EventData.TryGetProperty("videoActive", out JsonElement activeValue) &&
                            activeValue.ValueKind is JsonValueKind.True or JsonValueKind.False
                                ? activeValue.GetBoolean()
                                : null;
                        UpdateSourceIndicator();
                    }
                    else if (e.EventType == "InputRemoved")
                    {
                        sourceDiscoveryGeneration++;
                        ClearOsrpSources("Selected source was removed. Discovering sources...");
                        _ = DiscoverOsrpSourcesAsync(sourceDiscoveryGeneration, uuid, selectFirstIfNoPreferred: false);
                    }
                    else if (e.EventType == "InputNameChanged" &&
                        e.EventData.TryGetProperty("inputName", out JsonElement nameValue) &&
                        nameValue.ValueKind == JsonValueKind.String && nameValue.GetString() is string name)
                    {
                        int index = osrpSourceComboBox.SelectedIndex;
                        if (index >= 0)
                        {
                            osrpSourceComboBox.Items[index] = new ObsInput(name, uuid);
                            osrpSourceComboBox.SelectedIndex = index;
                            UpdateSelectedOsrpSource();
                        }
                    }
                }
            }
            else if (!sceneCollectionChanging && e.EventType == "InputActiveStateChanged")
            {
                activityGeneration++;
                selectedSourceActive = null;
            }

            if (selectedSourceActive == null && SelectedInputUuid != null &&
                !sceneCollectionChanging && !obsWebSocketClient.IsSceneCollectionChanging &&
                processedEventRevision == obsWebSocketClient.EventRevision)
            {
                _ = RefreshSelectedSourceActivityAsync();
            }

            UpdateSourceIndicator();
        }

        private async Task RefreshSelectedSourceActivityAsync()
        {
            string? uuid = SelectedInputUuid;
            long connectionId = obsWebSocketClient.ConnectionId;
            if (uuid == null || connectionId == 0 || connectionId != activityConnectionId ||
                sceneCollectionChanging || obsWebSocketClient.IsSceneCollectionChanging)
            {
                return;
            }

            int generation = ++activityGeneration;
            long revision = obsWebSocketClient.EventRevision;
            try
            {
                using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
                bool active = await obsWebSocketClient.GetSourceActiveAsync(uuid, timeout.Token);
                if (closeCleanupStarted || generation != activityGeneration ||
                    connectionId != obsWebSocketClient.ConnectionId || uuid != SelectedInputUuid ||
                    sceneCollectionChanging || obsWebSocketClient.IsSceneCollectionChanging)
                {
                    return;
                }

                if (revision != obsWebSocketClient.EventRevision || revision != processedEventRevision)
                {
                    if (processedEventRevision == obsWebSocketClient.EventRevision)
                    {
                        _ = RefreshSelectedSourceActivityAsync();
                    }
                    return;
                }

                selectedSourceActive = active;
                UpdateSourceIndicator();
            }
            catch (Exception)
            {
                if (!closeCleanupStarted && generation == activityGeneration &&
                    connectionId == obsWebSocketClient.ConnectionId && uuid == SelectedInputUuid &&
                    !sceneCollectionChanging && !obsWebSocketClient.IsSceneCollectionChanging)
                {
                    selectedSourceActive = null;
                    UpdateSourceIndicator();
                    osrpSourcesStatusLabel.Text = "Unable to determine source activation. Check OBS and reselect the source.";
                }
            }
        }

        private void UpdateSourceIndicator()
        {
            string status = !obsWebSocketClient.IsConnected ? "OBS disconnected"
                : IsSourceConfirmedActive() ? "OSRP source active"
                : "OSRP source inactive or unknown";
            sourceStatusPanel.AccessibleName = status;
            setupButton.AccessibleDescription = status;
            sourceStatusPanel.IndicatorColor = !obsWebSocketClient.IsConnected ? Color.Gray
                : IsSourceConfirmedActive() ? Color.LimeGreen : Color.IndianRed;
        }

        private bool IsSourceConfirmedActive()
        {
            return obsWebSocketClient.IsConnected && activityConnectionId == obsWebSocketClient.ConnectionId &&
                SelectedInputUuid != null && selectedSourceActive == true && !sceneCollectionChanging &&
                !obsWebSocketClient.IsSceneCollectionChanging && processedEventRevision == obsWebSocketClient.EventRevision;
        }

        private void UpdateConnectionControls(ObsWebSocketConnectionState state)
        {
            connectionStatusLabel.Text = $"Connection Status: {state}";
            connectButton.Enabled = !connectionAttemptInProgress && state == ObsWebSocketConnectionState.Disconnected;
            disconnectButton.Enabled = !connectionAttemptInProgress && state == ObsWebSocketConnectionState.Connected;
            osrpSourceComboBox.Enabled = state == ObsWebSocketConnectionState.Connected &&
                osrpSourceComboBox.Items.Count > 0;
        }

        private async void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (allowFormClose)
            {
                return;
            }

            e.Cancel = true;
            if (closeCleanupStarted)
            {
                return;
            }

            closeCleanupStarted = true;
            startupConnectionCancellation?.Cancel();
            SaveWindowSettings();
            connectButton.Enabled = false;
            disconnectButton.Enabled = false;
            obsWebSocketClient.ConnectionStateChanged -= ObsWebSocketClient_ConnectionStateChanged;
            obsWebSocketClient.ObsEventReceived -= ObsWebSocketClient_ObsEventReceived;

            try
            {
                if (startupConnectionTask != null)
                {
                    await startupConnectionTask;
                }
                await obsWebSocketClient.DisposeAsync();
            }
            catch (Exception)
            {
                MessageBox.Show(
                    this,
                    "Unable to cleanly close the OBS connection.",
                    "OBS Connection Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                replayBrowserForm.Dispose();
                settingsForm.Dispose();
                allowFormClose = true;
                Close();
            }
        }

        private void Form1_Resize(object? sender, EventArgs e)
        {
            UpdateResponsiveLayouts();
        }

        private void AlwaysOnTopCheckBox_CheckedChanged(object? sender, EventArgs e)
        {
            TopMost = alwaysOnTopCheckBox.Checked;
            replayBrowserForm.TopMost = TopMost;
            if (!restoringWindowSettings)
            {
                SaveWindowSettings();
            }
        }

        private void UpdateResponsiveLayouts()
        {
            UpdateReplayLayout();
        }

        private void UpdateReplayLayout()
        {
            int availableWidth = replayControlsScrollPanel.ClientSize.Width;
            if (availableWidth <= 0)
            {
                return;
            }

            float dpiScale = DeviceDpi / 96F;
            int columns = availableWidth >= 380 * dpiScale ? 4 : availableWidth >= 285 * dpiScale ? 3 : 2;
            int cellCount = GetReplayButtons().Length + 2;
            int rows = (cellCount + columns - 1) / columns;
            Button[] buttonOrder = GetLogicalButtonOrder();

            replayControlsLayout.SuspendLayout();
            replayControlsLayout.ColumnCount = columns;
            replayControlsLayout.ColumnStyles.Clear();
            for (int column = 0; column < columns; column++)
            {
                replayControlsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / columns));
            }

            replayControlsLayout.RowCount = rows;
            replayControlsLayout.RowStyles.Clear();
            for (int row = 0; row < rows; row++)
            {
                replayControlsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / rows));
            }

            ArrangeButtons(buttonOrder, columns);
            SetReplayButtonFont(availableWidth);
            replayControlsLayout.ResumeLayout(true);
        }

        private void SetReplayButtonFont(int availableWidth)
        {
            float fontSize = availableWidth < 260 ? 7.5F : 8F;
            foreach (Button button in GetReplayButtons().Append(replayBrowserButton))
            {
                if (Math.Abs(button.Font.Size - fontSize) > 0.01F)
                {
                    Font previousFont = button.Font;
                    button.Font = new Font("Segoe UI", fontSize, FontStyle.Bold);
                    previousFont.Dispose();
                }
            }
        }

        private void ArrangeButtons(IReadOnlyList<Button> buttonOrder, int columns)
        {
            replayControlsLayout.Controls.Remove(replayBrowserButton);
            replayControlsLayout.Controls.Remove(setupButton);
            foreach (Button button in GetReplayButtons())
            {
                replayControlsLayout.Controls.Remove(button);
            }

            for (int index = 0; index < buttonOrder.Count; index++)
            {
                replayControlsLayout.Controls.Add(buttonOrder[index], index % columns, index / columns);
            }

            int replayBrowserIndex = buttonOrder.Count;
            replayControlsLayout.Controls.Add(replayBrowserButton, replayBrowserIndex % columns, replayBrowserIndex / columns);

            int setupIndex = replayBrowserIndex + 1;
            replayControlsLayout.Controls.Add(setupButton, setupIndex % columns, setupIndex / columns);
        }

        private void ReplayButton_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && sender is Button button && button.Parent == replayControlsLayout)
            {
                draggedReplayButton = null;
                pressedReplayButton = button;
                replayButtonMouseDownLocation = e.Location;
            }
        }

        private void ReplayButton_MouseMove(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left ||
                sender is not Button button ||
                button != pressedReplayButton ||
                button.Parent != replayControlsLayout)
            {
                return;
            }

            Size dragSize = SystemInformation.DragSize;
            Rectangle dragBounds = new(
                replayButtonMouseDownLocation.X - dragSize.Width / 2,
                replayButtonMouseDownLocation.Y - dragSize.Height / 2,
                dragSize.Width,
                dragSize.Height);
            if (!dragBounds.Contains(e.Location))
            {
                pressedReplayButton = null;
                draggedReplayButton = button;
                DataObject data = new();
                data.SetData(typeof(Button), button);
                button.DoDragDrop(data, DragDropEffects.Move);
            }
        }

        private void ReplayButton_MouseUp(object? sender, MouseEventArgs e)
        {
            if (sender == pressedReplayButton)
            {
                pressedReplayButton = null;
            }
        }

        private async void ReplayButton_Click(object? sender, EventArgs e)
        {
            if (sender is not Button button)
            {
                return;
            }

            if (draggedReplayButton == button)
            {
                draggedReplayButton = null;
                return;
            }

            if (!obsWebSocketClient.IsConnected)
            {
                osrpSourcesStatusLabel.Text = "Connect to OBS and select an OSRP source first.";
                return;
            }

            if (osrpSourceComboBox.SelectedItem is not ObsInput selectedSource ||
                string.IsNullOrWhiteSpace(SelectedInputUuid) ||
                selectedSource.InputUuid != SelectedInputUuid)
            {
                osrpSourcesStatusLabel.Text = "Select an OSRP source before triggering a hotkey.";
                return;
            }

            string selectedInputUuid = selectedSource.InputUuid;
            long connectionId = obsWebSocketClient.ConnectionId;
            long eventRevision = obsWebSocketClient.EventRevision;
            int selectedActivityGeneration = activityGeneration;
            if (!CanTriggerReplay(selectedInputUuid, connectionId, eventRevision, selectedActivityGeneration))
            {
                osrpSourcesStatusLabel.Text = "Replay commands require an active OSRP source.";
                return;
            }

            string? hotkeyName = GetHotkeyName(button);
            if (hotkeyName == null)
            {
                return;
            }

            try
            {
                using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
                IReadOnlyList<ObsInput> currentSources = await obsWebSocketClient.GetInputListAsync(timeout.Token);
                if (!CanTriggerReplay(selectedInputUuid, connectionId, eventRevision, selectedActivityGeneration) ||
                    osrpSourceComboBox.SelectedItem is not ObsInput stillSelected ||
                    stillSelected.InputUuid != selectedInputUuid)
                {
                    return;
                }

                ObsInput[] matchingSources = currentSources
                    .Where(source => source.InputUuid == selectedInputUuid)
                    .ToArray();
                if (matchingSources.Length != 1)
                {
                    await RediscoverAfterTargetFailureAsync(selectedInputUuid);
                    return;
                }

                ObsInput resolvedSource = matchingSources[0];
                int sourceIndex = osrpSourceComboBox.Items
                    .Cast<ObsInput>()
                    .ToList()
                    .FindIndex(source => source.InputUuid == selectedInputUuid);
                if (sourceIndex < 0)
                {
                    await RediscoverAfterTargetFailureAsync(selectedInputUuid);
                    return;
                }

                if (stillSelected.InputName != resolvedSource.InputName)
                {
                    osrpSourceComboBox.Items[sourceIndex] = resolvedSource;
                    osrpSourceComboBox.SelectedIndex = sourceIndex;
                    UpdateSelectedOsrpSource();
                }

                if (!CanTriggerReplay(selectedInputUuid, connectionId, eventRevision, selectedActivityGeneration))
                {
                    return;
                }

                await obsWebSocketClient.TriggerHotkeyByNameAsync(
                    hotkeyName,
                    resolvedSource.InputName,
                    timeout.Token);
                if (!closeCleanupStarted && obsWebSocketClient.IsConnected)
                {
                    osrpSourcesStatusLabel.Text = $"OBS accepted {button.Text} for {resolvedSource.InputName}.";
                }
            }
            catch (Exception)
            {
                if (!closeCleanupStarted)
                {
                    osrpSourcesStatusLabel.Text = "Hotkey request failed. Check the OBS connection and source selection.";
                }
            }
        }

        private bool CanTriggerReplay(string uuid, long connectionId, long eventRevision, int generation)
        {
            return !closeCleanupStarted && connectionId != 0 && connectionId == activityConnectionId &&
                connectionId == obsWebSocketClient.ConnectionId && uuid == SelectedInputUuid &&
                generation == activityGeneration && selectedSourceActive == true &&
                !sceneCollectionChanging && !obsWebSocketClient.IsSceneCollectionChanging &&
                eventRevision == processedEventRevision && eventRevision == obsWebSocketClient.EventRevision;
        }

        private async Task RediscoverAfterTargetFailureAsync(string inputUuid)
        {
            int generation = ++sourceDiscoveryGeneration;
            ClearOsrpSources("Selected source could not be verified; rediscovering sources...");
            await DiscoverOsrpSourcesAsync(generation, inputUuid, selectFirstIfNoPreferred: false);
            if (!closeCleanupStarted && generation == sourceDiscoveryGeneration)
            {
                osrpSourcesStatusLabel.Text = "Selected source was not found. Select a source after rediscovery.";
            }
        }

        private static string? GetHotkeyName(Button button)
        {
            return button.Name switch
            {
                "playPauseButton" => "PokotoReplayPlayer.PauseResume",
                "restartButton" => "PokotoReplayPlayer.Restart",
                "previousFrameButton" => "PokotoReplayPlayer.PreviousFrame",
                "nextFrameButton" => "PokotoReplayPlayer.NextFrame",
                "jumpBackButton" => "PokotoReplayPlayer.JumpBack2s",
                "speedDownButton" => "PokotoReplayPlayer.SpeedDown",
                "speedUpButton" => "PokotoReplayPlayer.SpeedUp",
                _ => null
            };
        }

        private void ReplayButton_DragOver(object? sender, DragEventArgs e)
        {
            IDataObject? dataObject = e.Data;
            if (sender is Button targetButton &&
                dataObject != null &&
                dataObject.GetDataPresent(typeof(Button)) &&
                dataObject.GetData(typeof(Button)) is Button sourceButton &&
                sourceButton != targetButton &&
                sourceButton.Parent == replayControlsLayout)
            {
                e.Effect = DragDropEffects.Move;
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }
        }

        private void ReplayButton_DragDrop(object? sender, DragEventArgs e)
        {
            IDataObject? dataObject = e.Data;
            if (sender is not Button targetButton ||
                dataObject == null ||
                !dataObject.GetDataPresent(typeof(Button)) ||
                dataObject.GetData(typeof(Button)) is not Button sourceButton ||
                sourceButton == targetButton ||
                sourceButton.Parent != replayControlsLayout ||
                targetButton.Parent != replayControlsLayout)
            {
                return;
            }

            TableLayoutPanelCellPosition sourcePosition = replayControlsLayout.GetCellPosition(sourceButton);
            TableLayoutPanelCellPosition targetPosition = replayControlsLayout.GetCellPosition(targetButton);
            if (sourcePosition == targetPosition)
            {
                return;
            }

            replayControlsLayout.SuspendLayout();
            replayControlsLayout.Controls.Remove(sourceButton);
            replayControlsLayout.Controls.Remove(targetButton);
            replayControlsLayout.Controls.Add(sourceButton, targetPosition.Column, targetPosition.Row);
            replayControlsLayout.Controls.Add(targetButton, sourcePosition.Column, sourcePosition.Row);
            replayControlsLayout.ResumeLayout(true);
            SaveButtonLayout();
        }

        private void RestoreButtonLayout()
        {
            if (!File.Exists(LayoutFilePath))
            {
                return;
            }

            try
            {
                string json = File.ReadAllText(LayoutFilePath);
                ButtonLayoutSettings? settings = JsonSerializer.Deserialize<ButtonLayoutSettings>(json);
                if (settings == null || !TryGetValidLayout(settings.Buttons, out List<Button>? buttonOrder))
                {
                    return;
                }

                ArrangeButtons(buttonOrder, replayControlsLayout.ColumnCount);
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

        private void SaveButtonLayout()
        {
            Button[] buttonOrder = GetLogicalButtonOrder();
            ButtonLayoutSettings settings = new();
            for (int index = 0; index < buttonOrder.Length; index++)
            {
                settings.Buttons.Add(new ButtonLayoutEntry
                {
                    Id = buttonOrder[index].Name,
                    Column = index % PersistedColumnCount,
                    Row = index / PersistedColumnCount
                });
            }

            try
            {
                string? directory = Path.GetDirectoryName(LayoutFilePath);
                if (string.IsNullOrEmpty(directory))
                {
                    return;
                }

                Directory.CreateDirectory(directory);
                string json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(LayoutFilePath, json);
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

        private void ConnectionSetting_Changed(object? sender, EventArgs e)
        {
            if (!restoringConnectionSettings)
            {
                SaveConnectionSettings();
            }
        }

        private void ReplayFolderSetting_Changed(object? sender, EventArgs e)
        {
            if (restoringConnectionSettings)
            {
                return;
            }

            UpdateReplayFolderStatus();
            SaveConnectionSettings();
        }

        private void UpdateReplayFolderStatus()
        {
            string path = replayFolderTextBox.Text;
            if (string.IsNullOrWhiteSpace(path))
            {
                settingsForm.replayFolderStatusLabel.Text = "No Replay Folder selected. OBS discovery will be used.";
                return;
            }

            settingsForm.replayFolderStatusLabel.Text = IsReplayDirectoryAccessible(path)
                ? "Replay Folder is ready."
                : "Replay Folder is missing or inaccessible; it will not be used.";
        }

        private static bool IsReplayDirectoryAccessible(string path)
        {
            try
            {
                if (!Path.IsPathFullyQualified(path) || !Directory.Exists(path))
                {
                    return false;
                }

                using IEnumerator<string> files = Directory.EnumerateFiles(path, "*.mp4", SearchOption.TopDirectoryOnly).GetEnumerator();
                files.MoveNext();
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException or NotSupportedException)
            {
                return false;
            }
        }

        private void RestoreConnectionSettings()
        {
            restoringConnectionSettings = true;
            try
            {
                string json = File.ReadAllText(ConnectionSettingsFilePath);
                ConnectionSettings? settings = JsonSerializer.Deserialize<ConnectionSettings>(json);
                if (settings == null)
                {
                    startupConnectionSettingsValid = false;
                    connectionSettingsStatusLabel.Text = "Saved connection settings are invalid.";
                    return;
                }

                if (!string.IsNullOrWhiteSpace(settings.Host))
                {
                    hostTextBox.Text = settings.Host;
                }

                if (settings.Port >= decimal.ToInt32(portNumericUpDown.Minimum) &&
                    settings.Port <= decimal.ToInt32(portNumericUpDown.Maximum))
                {
                    portNumericUpDown.Value = settings.Port;
                }

                if (!IsValidSavedConnectionEndpoint(settings.Host, settings.Port))
                {
                    startupConnectionSettingsValid = false;
                    connectionSettingsStatusLabel.Text = "Saved OBS host or port is invalid. Check settings.";
                }

                replayFolderTextBox.Text = settings.ReplayFolderPath ?? string.Empty;
                UpdateReplayFolderStatus();
                rememberPasswordCheckBox.Checked = settings.RememberPassword;
                if (settings.RememberPassword && !string.IsNullOrEmpty(settings.ProtectedPassword))
                {
                    try
                    {
                        byte[] protectedPassword = Convert.FromBase64String(settings.ProtectedPassword);
                        byte[] password = ProtectedData.Unprotect(
                            protectedPassword,
                            optionalEntropy: null,
                            DataProtectionScope.CurrentUser);
                        try
                        {
                            passwordTextBox.Text = Encoding.UTF8.GetString(password);
                        }
                        finally
                        {
                            CryptographicOperations.ZeroMemory(password);
                        }
                    }
                    catch (CryptographicException)
                    {
                        startupConnectionSettingsValid = false;
                        connectionSettingsStatusLabel.Text = "Saved password could not be decrypted. Enter it again.";
                    }
                    catch (FormatException)
                    {
                        startupConnectionSettingsValid = false;
                        connectionSettingsStatusLabel.Text = "Saved password is invalid. Enter it again.";
                    }
                    catch (PlatformNotSupportedException)
                    {
                        startupConnectionSettingsValid = false;
                        connectionSettingsStatusLabel.Text = "Password protection is unavailable. Enter the password again.";
                    }
                }
                else if (startupConnectionSettingsValid)
                {
                    connectionSettingsStatusLabel.Text = "Connection settings restored.";
                }
            }
            catch (FileNotFoundException)
            {
            }
            catch (DirectoryNotFoundException)
            {
            }
            catch (JsonException)
            {
                startupConnectionSettingsValid = false;
                connectionSettingsStatusLabel.Text = "Saved connection settings are corrupted.";
            }
            catch (IOException)
            {
                startupConnectionSettingsValid = false;
                connectionSettingsStatusLabel.Text = "Saved connection settings could not be read.";
            }
            catch (UnauthorizedAccessException)
            {
                startupConnectionSettingsValid = false;
                connectionSettingsStatusLabel.Text = "Saved connection settings could not be read.";
            }
            finally
            {
                restoringConnectionSettings = false;
            }
        }

        private static bool IsValidSavedConnectionEndpoint(string? host, int port)
        {
            return !string.IsNullOrWhiteSpace(host) && port > 0 && port <= 65535 &&
                Uri.TryCreate($"ws://{host.Trim()}:{port}", UriKind.Absolute, out Uri? endpoint) &&
                !string.IsNullOrEmpty(endpoint.Host) && endpoint.Port == port &&
                string.IsNullOrEmpty(endpoint.UserInfo) && endpoint.AbsolutePath == "/" &&
                string.IsNullOrEmpty(endpoint.Query) && string.IsNullOrEmpty(endpoint.Fragment);
        }

        private void SaveConnectionSettings()
        {
            string? encryptedPassword = null;
            bool passwordProtectionFailed = false;
            if (rememberPasswordCheckBox.Checked && !string.IsNullOrEmpty(passwordTextBox.Text))
            {
                byte[] password = Encoding.UTF8.GetBytes(passwordTextBox.Text);
                try
                {
                    byte[] protectedPassword = ProtectedData.Protect(
                        password,
                        optionalEntropy: null,
                        DataProtectionScope.CurrentUser);
                    try
                    {
                        encryptedPassword = Convert.ToBase64String(protectedPassword);
                    }
                    finally
                    {
                        CryptographicOperations.ZeroMemory(protectedPassword);
                    }
                }
                catch (CryptographicException)
                {
                    passwordProtectionFailed = true;
                }
                catch (PlatformNotSupportedException)
                {
                    passwordProtectionFailed = true;
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(password);
                }
            }

            try
            {
                string? directory = Path.GetDirectoryName(ConnectionSettingsFilePath);
                if (string.IsNullOrEmpty(directory))
                {
                    connectionSettingsStatusLabel.Text = "Connection settings could not be saved.";
                    return;
                }

                Directory.CreateDirectory(directory);
                ConnectionSettings settings = new()
                {
                    Host = hostTextBox.Text,
                    Port = decimal.ToInt32(portNumericUpDown.Value),
                    RememberPassword = rememberPasswordCheckBox.Checked,
                    ProtectedPassword = encryptedPassword,
                    ReplayFolderPath = replayFolderTextBox.Text
                };
                string json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(ConnectionSettingsFilePath, json);
                connectionSettingsStatusLabel.Text = passwordProtectionFailed
                    ? "Settings saved, but the password could not be encrypted and was not saved."
                    : "Connection settings saved.";
            }
            catch (JsonException)
            {
                connectionSettingsStatusLabel.Text = "Connection settings could not be saved.";
            }
            catch (IOException)
            {
                connectionSettingsStatusLabel.Text = "Connection settings could not be saved.";
            }
            catch (UnauthorizedAccessException)
            {
                connectionSettingsStatusLabel.Text = "Connection settings could not be saved.";
            }
        }

        private void RestoreWindowSettings()
        {
            if (!File.Exists(WindowSettingsFilePath))
            {
                return;
            }

            try
            {
                string json = File.ReadAllText(WindowSettingsFilePath);
                WindowSettings? settings = JsonSerializer.Deserialize<WindowSettings>(json);
                if (settings == null)
                {
                    return;
                }

                restoringWindowSettings = true;
                alwaysOnTopCheckBox.Checked = settings.AlwaysOnTop;
                TopMost = settings.AlwaysOnTop;
                float scale = DeviceDpi / 96F;
                if (settings.Width is > 0 and < 100000 && settings.Height is > 0 and < 100000 &&
                    settings.Width.Value * scale >= MinimumSize.Width && settings.Height.Value * scale >= MinimumSize.Height)
                {
                    Rectangle workArea = Screen.FromControl(this).WorkingArea;
                    int width = (int)Math.Round(settings.Width.Value * scale);
                    int height = (int)Math.Round(settings.Height.Value * scale);
                    Size = new Size(Math.Max(MinimumSize.Width, Math.Min(width, workArea.Width)),
                        Math.Max(MinimumSize.Height, Math.Min(height, workArea.Height)));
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
            finally
            {
                restoringWindowSettings = false;
            }
        }

        private void SaveWindowSettings()
        {
            try
            {
                string? directory = Path.GetDirectoryName(WindowSettingsFilePath);
                if (string.IsNullOrEmpty(directory))
                {
                    return;
                }

                Directory.CreateDirectory(directory);
                Rectangle normal = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                float scale = DeviceDpi / 96F;
                string json = JsonSerializer.Serialize(
                    new WindowSettings
                    {
                        AlwaysOnTop = alwaysOnTopCheckBox.Checked,
                        Width = (int)Math.Round(normal.Width / scale),
                        Height = (int)Math.Round(normal.Height / scale)
                    },
                    new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(WindowSettingsFilePath, json);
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

        private bool TryGetValidLayout(
            IReadOnlyList<ButtonLayoutEntry>? entries,
            out List<Button> buttonOrder)
        {
            buttonOrder = new List<Button>();
            Button[] buttons = GetReplayButtons();
            Dictionary<string, Button> buttonsById = buttons.ToDictionary(button => button.Name, StringComparer.Ordinal);
            HashSet<string> usedIds = new(StringComparer.Ordinal);
            HashSet<TableLayoutPanelCellPosition> usedCells = new();

            if (entries == null || entries.Count != buttons.Length)
            {
                return false;
            }

            foreach (ButtonLayoutEntry entry in entries)
            {
                TableLayoutPanelCellPosition position = new(entry.Column, entry.Row);
                if (!buttonsById.ContainsKey(entry.Id) ||
                    !usedIds.Add(entry.Id) ||
                    entry.Column < 0 || entry.Column >= PersistedColumnCount ||
                    entry.Row < 0 || entry.Row >= PersistedRowCount ||
                    !usedCells.Add(position))
                {
                    buttonOrder.Clear();
                    return false;
                }
            }

            buttonOrder.AddRange(entries
                .OrderBy(entry => entry.Row)
                .ThenBy(entry => entry.Column)
                .Select(entry => buttonsById[entry.Id]));
            return buttonOrder.Count == buttons.Length;
        }

        private Button[] GetLogicalButtonOrder()
        {
            return GetReplayButtons()
                .OrderBy(button => replayControlsLayout.GetCellPosition(button).Row)
                .ThenBy(button => replayControlsLayout.GetCellPosition(button).Column)
                .ToArray();
        }

        private Button[] GetReplayButtons()
        {
            return new[]
            {
                playPauseButton,
                restartButton,
                previousFrameButton,
                nextFrameButton,
                jumpBackButton,
                speedDownButton,
                speedUpButton
            };
        }

        private sealed class ButtonLayoutSettings
        {
            public List<ButtonLayoutEntry> Buttons { get; set; } = new();
        }

        private sealed class ButtonLayoutEntry
        {
            public string Id { get; set; } = string.Empty;
            public int Column { get; set; }
            public int Row { get; set; }
        }

        private sealed class WindowSettings
        {
            public bool AlwaysOnTop { get; set; }
            public int? Width { get; set; }
            public int? Height { get; set; }
        }

        private sealed class ConnectionSettings
        {
            public string Host { get; set; } = "localhost";
            public int Port { get; set; } = 4455;
            public bool RememberPassword { get; set; }
            public string? ProtectedPassword { get; set; }
            public string? ReplayFolderPath { get; set; }
        }

        private void replayControlsScrollPanel_Paint(object sender, PaintEventArgs e)
        {

        }
    }
}
