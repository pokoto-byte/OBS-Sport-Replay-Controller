using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace OBS_Sport_Replay_Controller
{
    public partial class Form1 : Form
    {
        private const int PersistedColumnCount = 4;
        private const int PersistedRowCount = 2;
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
        private bool closeCleanupStarted;
        private bool allowFormClose;
        private int sourceDiscoveryGeneration;
        private Button? pressedReplayButton;
        private Button? draggedReplayButton;
        private Point replayButtonMouseDownLocation;

        public string? SelectedInputUuid { get; private set; }

        public string? SelectedInputName { get; private set; }

        public Form1()
        {
            InitializeComponent();
            RestoreButtonLayout();
            RestoreWindowSettings();
            RestoreConnectionSettings();
            obsWebSocketClient.ConnectionStateChanged += ObsWebSocketClient_ConnectionStateChanged;
            connectButton.Click += ConnectButton_Click;
            disconnectButton.Click += DisconnectButton_Click;
            osrpSourceComboBox.SelectedIndexChanged += OsrpSourceComboBox_SelectedIndexChanged;
            hostTextBox.TextChanged += ConnectionSetting_Changed;
            portNumericUpDown.ValueChanged += ConnectionSetting_Changed;
            passwordTextBox.TextChanged += ConnectionSetting_Changed;
            rememberPasswordCheckBox.CheckedChanged += ConnectionSetting_Changed;
            foreach (Button button in GetReplayButtons())
            {
                button.Click += ReplayButton_Click;
                button.MouseMove += ReplayButton_MouseMove;
                button.MouseUp += ReplayButton_MouseUp;
            }

            FormClosing += Form1_FormClosing;
            UpdateConnectionControls(obsWebSocketClient.State);
        }

        private void Form1_Load(object? sender, EventArgs e)
        {
            UpdateResponsiveLayouts();
        }

        private async void ConnectButton_Click(object? sender, EventArgs e)
        {
            SaveConnectionSettings();
            connectButton.Enabled = false;
            disconnectButton.Enabled = false;

            try
            {
                string password = passwordTextBox.Text;
                await obsWebSocketClient.ConnectAsync(
                    hostTextBox.Text.Trim(),
                    decimal.ToInt32(portNumericUpDown.Value),
                    string.IsNullOrEmpty(password) ? null : password);
            }
            catch (Exception)
            {
                if (!closeCleanupStarted)
                {
                    UpdateConnectionControls(obsWebSocketClient.State);
                    MessageBox.Show(
                        this,
                        "Unable to connect to OBS. Check the host, port, password, and OBS WebSocket settings.",
                        "OBS Connection Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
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

            UpdateConnectionControls(state);
            sourceDiscoveryGeneration++;
            ClearOsrpSources(state == ObsWebSocketConnectionState.Connected
                ? "Discovering OSRP sources..."
                : "Not connected to OBS.");

            if (state == ObsWebSocketConnectionState.Connected)
            {
                _ = DiscoverOsrpSourcesAsync(sourceDiscoveryGeneration);
            }
        }

        private async Task DiscoverOsrpSourcesAsync(
            int generation,
            string? preferredInputUuid = null,
            bool selectFirstIfNoPreferred = true)
        {
            try
            {
                IReadOnlyList<ObsInput> sources = await obsWebSocketClient.GetInputListAsync();
                if (closeCleanupStarted || generation != sourceDiscoveryGeneration || !obsWebSocketClient.IsConnected)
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
            catch (Exception)
            {
                if (!closeCleanupStarted &&
                    generation == sourceDiscoveryGeneration &&
                    obsWebSocketClient.IsConnected)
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
            osrpSourcesStatusLabel.Text = status;
        }

        private void OsrpSourceComboBox_SelectedIndexChanged(object? sender, EventArgs e)
        {
            UpdateSelectedOsrpSource();
        }

        private void UpdateSelectedOsrpSource()
        {
            if (osrpSourceComboBox.SelectedItem is ObsInput selectedSource)
            {
                SelectedInputUuid = selectedSource.InputUuid;
                SelectedInputName = selectedSource.InputName;
            }
            else
            {
                SelectedInputUuid = null;
                SelectedInputName = null;
            }
        }

        private void UpdateConnectionControls(ObsWebSocketConnectionState state)
        {
            connectionStatusLabel.Text = $"Connection Status: {state}";
            connectButton.Enabled = state == ObsWebSocketConnectionState.Disconnected;
            disconnectButton.Enabled = state == ObsWebSocketConnectionState.Connected;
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
            connectButton.Enabled = false;
            disconnectButton.Enabled = false;
            obsWebSocketClient.ConnectionStateChanged -= ObsWebSocketClient_ConnectionStateChanged;

            try
            {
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
            if (!restoringWindowSettings)
            {
                SaveWindowSettings();
            }
        }

        private void UpdateResponsiveLayouts()
        {
            UpdateConnectionLayout();
            UpdateReplayLayout();
        }

        private void UpdateConnectionLayout()
        {
            if (connectionScrollPanel.ClientSize.Width > 0)
            {
                connectionSettingsLayout.Width = connectionScrollPanel.ClientSize.Width;
            }
        }

        private void UpdateReplayLayout()
        {
            int availableWidth = replayControlsScrollPanel.ClientSize.Width;
            if (availableWidth <= 0)
            {
                return;
            }

            int columns = availableWidth >= 560 ? 4 : availableWidth >= 360 ? 3 : 2;
            int rows = (GetReplayButtons().Length + columns - 1) / columns;
            int availableHeight = replayControlsScrollPanel.ClientSize.Height;
            int buttonHeight = availableHeight > 0
                ? Math.Clamp((availableHeight - 4) / rows, 44, 100)
                : 58;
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
                replayControlsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, buttonHeight));
            }

            replayControlsLayout.Width = availableWidth;
            replayControlsLayout.Height = rows * buttonHeight;
            ArrangeButtons(buttonOrder, columns);
            SetReplayButtonFont(availableWidth);
            replayControlsLayout.ResumeLayout(true);
        }

        private void SetReplayButtonFont(int availableWidth)
        {
            float fontSize = availableWidth < 260 ? 7.5F : 8F;
            foreach (Button button in GetReplayButtons())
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
            foreach (Button button in GetReplayButtons())
            {
                replayControlsLayout.Controls.Remove(button);
            }

            for (int index = 0; index < buttonOrder.Count; index++)
            {
                replayControlsLayout.Controls.Add(buttonOrder[index], index % columns, index / columns);
            }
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
                button.DoDragDrop(button, DragDropEffects.Move);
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
            string? hotkeyName = GetHotkeyName(button);
            if (hotkeyName == null)
            {
                return;
            }

            try
            {
                using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
                IReadOnlyList<ObsInput> currentSources = await obsWebSocketClient.GetInputListAsync(timeout.Token);
                if (!obsWebSocketClient.IsConnected ||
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

                osrpSourceComboBox.Items[sourceIndex] = resolvedSource;
                osrpSourceComboBox.SelectedIndex = sourceIndex;
                if (SelectedInputUuid != resolvedSource.InputUuid || !obsWebSocketClient.IsConnected)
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

        private void RestoreConnectionSettings()
        {
            if (!File.Exists(ConnectionSettingsFilePath))
            {
                return;
            }

            restoringConnectionSettings = true;
            try
            {
                string json = File.ReadAllText(ConnectionSettingsFilePath);
                ConnectionSettings? settings = JsonSerializer.Deserialize<ConnectionSettings>(json);
                if (settings == null)
                {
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

                rememberPasswordCheckBox.Checked = settings.RememberPassword;
                if (settings.RememberPassword && !string.IsNullOrWhiteSpace(settings.ProtectedPassword))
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
                        connectionSettingsStatusLabel.Text = "Saved password could not be decrypted. Enter it again.";
                    }
                    catch (FormatException)
                    {
                        connectionSettingsStatusLabel.Text = "Saved password is invalid. Enter it again.";
                    }
                    catch (PlatformNotSupportedException)
                    {
                        connectionSettingsStatusLabel.Text = "Password protection is unavailable. Enter the password again.";
                    }
                }
                else
                {
                    connectionSettingsStatusLabel.Text = "Connection settings restored.";
                }
            }
            catch (JsonException)
            {
                connectionSettingsStatusLabel.Text = "Saved connection settings are corrupted.";
            }
            catch (IOException)
            {
                connectionSettingsStatusLabel.Text = "Saved connection settings could not be read.";
            }
            catch (UnauthorizedAccessException)
            {
                connectionSettingsStatusLabel.Text = "Saved connection settings could not be read.";
            }
            finally
            {
                restoringConnectionSettings = false;
            }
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
                    ProtectedPassword = encryptedPassword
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
                string json = JsonSerializer.Serialize(
                    new WindowSettings { AlwaysOnTop = alwaysOnTopCheckBox.Checked },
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
        }

        private sealed class ConnectionSettings
        {
            public string Host { get; set; } = "localhost";
            public int Port { get; set; } = 4455;
            public bool RememberPassword { get; set; }
            public string? ProtectedPassword { get; set; }
        }

        private void replayControlsScrollPanel_Paint(object sender, PaintEventArgs e)
        {

        }
    }
}
