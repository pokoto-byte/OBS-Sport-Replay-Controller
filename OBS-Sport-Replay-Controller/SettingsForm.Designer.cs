#nullable disable
namespace OBS_Sport_Replay_Controller
{
    partial class SettingsForm
    {
        private System.ComponentModel.IContainer components = null;
        private Panel scrollPanel;
        private TableLayoutPanel settingsLayout;
        private Label hostLabel;
        private Label portLabel;
        private Label passwordLabel;
        private Label osrpSourceLabel;
        internal TextBox hostTextBox;
        internal NumericUpDown portNumericUpDown;
        internal TextBox passwordTextBox;
        internal CheckBox rememberPasswordCheckBox;
        internal Button connectButton;
        internal Button disconnectButton;
        internal Label connectionStatusLabel;
        internal ComboBox osrpSourceComboBox;
        internal Label osrpSourcesStatusLabel;
        internal Label connectionSettingsStatusLabel;
        internal CheckBox alwaysOnTopCheckBox;

        protected override void Dispose(bool disposing)
        {
            if (disposing) components?.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            scrollPanel = new Panel();
            settingsLayout = new TableLayoutPanel();
            hostLabel = new Label();
            hostTextBox = new TextBox();
            portLabel = new Label();
            portNumericUpDown = new NumericUpDown();
            passwordLabel = new Label();
            passwordTextBox = new TextBox();
            rememberPasswordCheckBox = new CheckBox();
            connectButton = new Button();
            disconnectButton = new Button();
            connectionStatusLabel = new Label();
            osrpSourceLabel = new Label();
            osrpSourceComboBox = new ComboBox();
            osrpSourcesStatusLabel = new Label();
            connectionSettingsStatusLabel = new Label();
            alwaysOnTopCheckBox = new CheckBox();
            scrollPanel.SuspendLayout();
            settingsLayout.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)portNumericUpDown).BeginInit();
            SuspendLayout();
            // 
            // scrollPanel
            // 
            scrollPanel.AutoScroll = true;
            scrollPanel.Controls.Add(settingsLayout);
            scrollPanel.Dock = DockStyle.Fill;
            scrollPanel.Location = new Point(0, 0);
            scrollPanel.Name = "scrollPanel";
            scrollPanel.Size = new Size(420, 438);
            scrollPanel.TabIndex = 0;
            // 
            // settingsLayout
            // 
            settingsLayout.AutoSize = true;
            settingsLayout.ColumnCount = 2;
            settingsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115F));
            settingsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            settingsLayout.Controls.Add(hostLabel, 0, 0);
            settingsLayout.Controls.Add(hostTextBox, 1, 0);
            settingsLayout.Controls.Add(portLabel, 0, 1);
            settingsLayout.Controls.Add(portNumericUpDown, 1, 1);
            settingsLayout.Controls.Add(passwordLabel, 0, 2);
            settingsLayout.Controls.Add(passwordTextBox, 1, 2);
            settingsLayout.Controls.Add(rememberPasswordCheckBox, 1, 3);
            settingsLayout.Controls.Add(connectButton, 1, 4);
            settingsLayout.Controls.Add(disconnectButton, 1, 5);
            settingsLayout.Controls.Add(connectionStatusLabel, 1, 6);
            settingsLayout.Controls.Add(osrpSourceLabel, 0, 7);
            settingsLayout.Controls.Add(osrpSourceComboBox, 1, 7);
            settingsLayout.Controls.Add(osrpSourcesStatusLabel, 1, 8);
            settingsLayout.Controls.Add(connectionSettingsStatusLabel, 1, 9);
            settingsLayout.Controls.Add(alwaysOnTopCheckBox, 1, 10);
            settingsLayout.Dock = DockStyle.Top;
            settingsLayout.Location = new Point(0, 0);
            settingsLayout.Name = "settingsLayout";
            settingsLayout.Padding = new Padding(6);
            settingsLayout.RowCount = 11;
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            settingsLayout.Size = new Size(420, 418);
            settingsLayout.TabIndex = 0;
            // 
            // hostLabel
            // 
            hostLabel.Anchor = AnchorStyles.Right;
            hostLabel.AutoSize = true;
            hostLabel.Location = new Point(58, 16);
            hostLabel.Name = "hostLabel";
            hostLabel.Size = new Size(60, 15);
            hostLabel.TabIndex = 0;
            hostLabel.Text = "OBS Host:";
            // 
            // hostTextBox
            // 
            hostTextBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            hostTextBox.BackColor = Color.FromArgb(38, 43, 50);
            hostTextBox.ForeColor = Color.White;
            hostTextBox.Location = new Point(124, 12);
            hostTextBox.Name = "hostTextBox";
            hostTextBox.Size = new Size(287, 23);
            hostTextBox.TabIndex = 1;
            hostTextBox.Text = "localhost";
            // 
            // portLabel
            // 
            portLabel.Anchor = AnchorStyles.Right;
            portLabel.AutoSize = true;
            portLabel.Location = new Point(61, 52);
            portLabel.Name = "portLabel";
            portLabel.Size = new Size(57, 15);
            portLabel.TabIndex = 2;
            portLabel.Text = "OBS Port:";
            // 
            // portNumericUpDown
            // 
            portNumericUpDown.Anchor = AnchorStyles.Left;
            portNumericUpDown.BackColor = Color.FromArgb(38, 43, 50);
            portNumericUpDown.ForeColor = Color.White;
            portNumericUpDown.Location = new Point(124, 48);
            portNumericUpDown.Maximum = new decimal(new int[] { 65535, 0, 0, 0 });
            portNumericUpDown.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            portNumericUpDown.Name = "portNumericUpDown";
            portNumericUpDown.Size = new Size(120, 23);
            portNumericUpDown.TabIndex = 3;
            portNumericUpDown.Value = new decimal(new int[] { 4455, 0, 0, 0 });
            // 
            // passwordLabel
            // 
            passwordLabel.Anchor = AnchorStyles.Right;
            passwordLabel.AutoSize = true;
            passwordLabel.Location = new Point(33, 88);
            passwordLabel.Name = "passwordLabel";
            passwordLabel.Size = new Size(85, 15);
            passwordLabel.TabIndex = 4;
            passwordLabel.Text = "OBS Password:";
            // 
            // passwordTextBox
            // 
            passwordTextBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            passwordTextBox.BackColor = Color.FromArgb(38, 43, 50);
            passwordTextBox.ForeColor = Color.White;
            passwordTextBox.Location = new Point(124, 84);
            passwordTextBox.Name = "passwordTextBox";
            passwordTextBox.Size = new Size(287, 23);
            passwordTextBox.TabIndex = 5;
            passwordTextBox.UseSystemPasswordChar = true;
            // 
            // rememberPasswordCheckBox
            // 
            rememberPasswordCheckBox.Anchor = AnchorStyles.Left;
            rememberPasswordCheckBox.AutoSize = true;
            rememberPasswordCheckBox.Location = new Point(124, 120);
            rememberPasswordCheckBox.Name = "rememberPasswordCheckBox";
            rememberPasswordCheckBox.Size = new Size(162, 19);
            rememberPasswordCheckBox.TabIndex = 6;
            rememberPasswordCheckBox.Text = "Remember OBS Password";
            rememberPasswordCheckBox.UseVisualStyleBackColor = true;
            // 
            // connectButton
            // 
            connectButton.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            connectButton.BackColor = Color.FromArgb(38, 43, 50);
            connectButton.FlatAppearance.BorderColor = Color.FromArgb(92, 111, 130);
            connectButton.FlatStyle = FlatStyle.Flat;
            connectButton.ForeColor = Color.White;
            connectButton.Location = new Point(124, 152);
            connectButton.Name = "connectButton";
            connectButton.Size = new Size(287, 23);
            connectButton.TabIndex = 7;
            connectButton.Text = "CONNECT";
            connectButton.UseVisualStyleBackColor = false;
            // 
            // disconnectButton
            // 
            disconnectButton.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            disconnectButton.BackColor = Color.FromArgb(38, 43, 50);
            disconnectButton.FlatAppearance.BorderColor = Color.FromArgb(92, 111, 130);
            disconnectButton.FlatStyle = FlatStyle.Flat;
            disconnectButton.ForeColor = Color.White;
            disconnectButton.Location = new Point(124, 188);
            disconnectButton.Name = "disconnectButton";
            disconnectButton.Size = new Size(287, 23);
            disconnectButton.TabIndex = 8;
            disconnectButton.Text = "DISCONNECT";
            disconnectButton.UseVisualStyleBackColor = false;
            // 
            // connectionStatusLabel
            // 
            connectionStatusLabel.Dock = DockStyle.Fill;
            connectionStatusLabel.Location = new Point(124, 218);
            connectionStatusLabel.Name = "connectionStatusLabel";
            connectionStatusLabel.Size = new Size(287, 36);
            connectionStatusLabel.TabIndex = 9;
            connectionStatusLabel.Text = "Connection Status: Disconnected";
            connectionStatusLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // osrpSourceLabel
            // 
            osrpSourceLabel.Anchor = AnchorStyles.Right;
            osrpSourceLabel.AutoSize = true;
            osrpSourceLabel.Location = new Point(40, 264);
            osrpSourceLabel.Name = "osrpSourceLabel";
            osrpSourceLabel.Size = new Size(78, 15);
            osrpSourceLabel.TabIndex = 10;
            osrpSourceLabel.Text = "OSRP Source:";
            // 
            // osrpSourceComboBox
            // 
            osrpSourceComboBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            osrpSourceComboBox.BackColor = Color.FromArgb(38, 43, 50);
            osrpSourceComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            osrpSourceComboBox.Enabled = false;
            osrpSourceComboBox.ForeColor = Color.White;
            osrpSourceComboBox.FormattingEnabled = true;
            osrpSourceComboBox.Location = new Point(124, 260);
            osrpSourceComboBox.Name = "osrpSourceComboBox";
            osrpSourceComboBox.Size = new Size(287, 23);
            osrpSourceComboBox.TabIndex = 11;
            // 
            // osrpSourcesStatusLabel
            // 
            osrpSourcesStatusLabel.Dock = DockStyle.Fill;
            osrpSourcesStatusLabel.Location = new Point(124, 290);
            osrpSourcesStatusLabel.Name = "osrpSourcesStatusLabel";
            osrpSourcesStatusLabel.Size = new Size(287, 44);
            osrpSourcesStatusLabel.TabIndex = 12;
            osrpSourcesStatusLabel.Text = "Not connected to OBS.";
            osrpSourcesStatusLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // connectionSettingsStatusLabel
            // 
            connectionSettingsStatusLabel.Dock = DockStyle.Fill;
            connectionSettingsStatusLabel.Location = new Point(124, 334);
            connectionSettingsStatusLabel.Name = "connectionSettingsStatusLabel";
            connectionSettingsStatusLabel.Size = new Size(287, 44);
            connectionSettingsStatusLabel.TabIndex = 13;
            connectionSettingsStatusLabel.Text = "Connection settings are not saved yet.";
            connectionSettingsStatusLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // alwaysOnTopCheckBox
            // 
            alwaysOnTopCheckBox.Anchor = AnchorStyles.Left;
            alwaysOnTopCheckBox.AutoSize = true;
            alwaysOnTopCheckBox.Location = new Point(124, 385);
            alwaysOnTopCheckBox.Name = "alwaysOnTopCheckBox";
            alwaysOnTopCheckBox.Size = new Size(103, 19);
            alwaysOnTopCheckBox.TabIndex = 14;
            alwaysOnTopCheckBox.Text = "Always on Top";
            alwaysOnTopCheckBox.UseVisualStyleBackColor = true;
            // 
            // SettingsForm
            // 
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(25, 29, 34);
            ClientSize = new Size(420, 438);
            Controls.Add(scrollPanel);
            ForeColor = Color.White;
            MinimumSize = new Size(330, 300);
            Name = "SettingsForm";
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "OSRC Setup";
            scrollPanel.ResumeLayout(false);
            scrollPanel.PerformLayout();
            settingsLayout.ResumeLayout(false);
            settingsLayout.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)portNumericUpDown).EndInit();
            ResumeLayout(false);
        }
    }
}
