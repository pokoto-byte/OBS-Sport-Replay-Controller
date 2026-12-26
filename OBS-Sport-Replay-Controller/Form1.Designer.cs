namespace OBS_Sport_Replay_Controller
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;
        private TabControl mainTabControl;
        private TabPage replayTabPage;
        private TabPage connectionTabPage;
        private Panel replayControlsScrollPanel;
        private TableLayoutPanel replayControlsLayout;
        private Button playPauseButton;
        private Button restartButton;
        private Button previousFrameButton;
        private Button nextFrameButton;
        private Button jumpBackButton;
        private Button speedDownButton;
        private Button speedUpButton;
        private Panel connectionScrollPanel;
        private TableLayoutPanel connectionSettingsLayout;
        private Label connectionStatusLabel;
        private Label osrpSourceLabel;
        private ComboBox osrpSourceComboBox;
        private Label osrpSourcesStatusLabel;
        private CheckBox rememberPasswordCheckBox;
        private Label connectionSettingsStatusLabel;
        private Button connectButton;
        private Button disconnectButton;
        private CheckBox alwaysOnTopCheckBox;
        private Label hostLabel;
        private TextBox hostTextBox;
        private Label portLabel;
        private NumericUpDown portNumericUpDown;
        private Label passwordLabel;
        private TextBox passwordTextBox;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            mainTabControl = new TabControl();
            replayTabPage = new TabPage();
            replayControlsScrollPanel = new Panel();
            replayControlsLayout = new TableLayoutPanel();
            playPauseButton = new Button();
            restartButton = new Button();
            previousFrameButton = new Button();
            nextFrameButton = new Button();
            jumpBackButton = new Button();
            speedDownButton = new Button();
            speedUpButton = new Button();
            connectionTabPage = new TabPage();
            connectionScrollPanel = new Panel();
            connectionSettingsLayout = new TableLayoutPanel();
            hostLabel = new Label();
            hostTextBox = new TextBox();
            portLabel = new Label();
            portNumericUpDown = new NumericUpDown();
            passwordLabel = new Label();
            passwordTextBox = new TextBox();
            osrpSourceLabel = new Label();
            osrpSourceComboBox = new ComboBox();
            osrpSourcesStatusLabel = new Label();
            rememberPasswordCheckBox = new CheckBox();
            connectionSettingsStatusLabel = new Label();
            connectButton = new Button();
            disconnectButton = new Button();
            connectionStatusLabel = new Label();
            alwaysOnTopCheckBox = new CheckBox();
            mainTabControl.SuspendLayout();
            replayTabPage.SuspendLayout();
            replayControlsScrollPanel.SuspendLayout();
            replayControlsLayout.SuspendLayout();
            connectionTabPage.SuspendLayout();
            connectionScrollPanel.SuspendLayout();
            connectionSettingsLayout.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)portNumericUpDown).BeginInit();
            SuspendLayout();
            // 
            // mainTabControl
            // 
            mainTabControl.Controls.Add(replayTabPage);
            mainTabControl.Controls.Add(connectionTabPage);
            mainTabControl.Dock = DockStyle.Fill;
            mainTabControl.Location = new Point(0, 0);
            mainTabControl.Name = "mainTabControl";
            mainTabControl.SelectedIndex = 0;
            mainTabControl.Size = new Size(495, 399);
            mainTabControl.TabIndex = 0;
            // 
            // replayTabPage
            // 
            replayTabPage.AutoScroll = true;
            replayTabPage.Controls.Add(replayControlsScrollPanel);
            replayTabPage.Location = new Point(4, 24);
            replayTabPage.Name = "replayTabPage";
            replayTabPage.Padding = new Padding(2);
            replayTabPage.Size = new Size(487, 371);
            replayTabPage.TabIndex = 0;
            replayTabPage.Text = "Controls";
            replayTabPage.UseVisualStyleBackColor = true;
            // 
            // replayControlsScrollPanel
            // 
            replayControlsScrollPanel.AutoScroll = true;
            replayControlsScrollPanel.Controls.Add(replayControlsLayout);
            replayControlsScrollPanel.Dock = DockStyle.Fill;
            replayControlsScrollPanel.Location = new Point(2, 2);
            replayControlsScrollPanel.Margin = new Padding(0);
            replayControlsScrollPanel.Name = "replayControlsScrollPanel";
            replayControlsScrollPanel.Size = new Size(483, 367);
            replayControlsScrollPanel.TabIndex = 0;
            replayControlsScrollPanel.Paint += replayControlsScrollPanel_Paint;
            // 
            // replayControlsLayout
            // 
            replayControlsLayout.ColumnCount = 4;
            replayControlsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            replayControlsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            replayControlsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            replayControlsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            replayControlsLayout.Controls.Add(playPauseButton, 0, 0);
            replayControlsLayout.Controls.Add(restartButton, 1, 0);
            replayControlsLayout.Controls.Add(previousFrameButton, 2, 0);
            replayControlsLayout.Controls.Add(nextFrameButton, 3, 0);
            replayControlsLayout.Controls.Add(jumpBackButton, 0, 1);
            replayControlsLayout.Controls.Add(speedDownButton, 1, 1);
            replayControlsLayout.Controls.Add(speedUpButton, 2, 1);
            replayControlsLayout.Dock = DockStyle.Top;
            replayControlsLayout.Location = new Point(0, 0);
            replayControlsLayout.Margin = new Padding(0);
            replayControlsLayout.Name = "replayControlsLayout";
            replayControlsLayout.RowCount = 2;
            replayControlsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            replayControlsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            replayControlsLayout.Size = new Size(483, 116);
            replayControlsLayout.TabIndex = 0;
            // 
            // playPauseButton
            // 
            playPauseButton.AllowDrop = true;
            playPauseButton.Dock = DockStyle.Fill;
            playPauseButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            playPauseButton.Location = new Point(2, 2);
            playPauseButton.Margin = new Padding(2);
            playPauseButton.Name = "playPauseButton";
            playPauseButton.Size = new Size(116, 54);
            playPauseButton.TabIndex = 0;
            playPauseButton.Text = "PLAY / PAUSE";
            playPauseButton.UseVisualStyleBackColor = true;
            playPauseButton.DragDrop += ReplayButton_DragDrop;
            playPauseButton.DragOver += ReplayButton_DragOver;
            playPauseButton.MouseDown += ReplayButton_MouseDown;
            // 
            // restartButton
            // 
            restartButton.AllowDrop = true;
            restartButton.Dock = DockStyle.Fill;
            restartButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            restartButton.Location = new Point(122, 2);
            restartButton.Margin = new Padding(2);
            restartButton.Name = "restartButton";
            restartButton.Size = new Size(116, 54);
            restartButton.TabIndex = 1;
            restartButton.Text = "RESTART";
            restartButton.UseVisualStyleBackColor = true;
            restartButton.DragDrop += ReplayButton_DragDrop;
            restartButton.DragOver += ReplayButton_DragOver;
            restartButton.MouseDown += ReplayButton_MouseDown;
            // 
            // previousFrameButton
            // 
            previousFrameButton.AllowDrop = true;
            previousFrameButton.Dock = DockStyle.Fill;
            previousFrameButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            previousFrameButton.Location = new Point(242, 2);
            previousFrameButton.Margin = new Padding(2);
            previousFrameButton.Name = "previousFrameButton";
            previousFrameButton.Size = new Size(116, 54);
            previousFrameButton.TabIndex = 2;
            previousFrameButton.Text = "PREV FRAME";
            previousFrameButton.UseVisualStyleBackColor = true;
            previousFrameButton.DragDrop += ReplayButton_DragDrop;
            previousFrameButton.DragOver += ReplayButton_DragOver;
            previousFrameButton.MouseDown += ReplayButton_MouseDown;
            // 
            // nextFrameButton
            // 
            nextFrameButton.AllowDrop = true;
            nextFrameButton.Dock = DockStyle.Fill;
            nextFrameButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            nextFrameButton.Location = new Point(362, 2);
            nextFrameButton.Margin = new Padding(2);
            nextFrameButton.Name = "nextFrameButton";
            nextFrameButton.Size = new Size(119, 54);
            nextFrameButton.TabIndex = 3;
            nextFrameButton.Text = "NEXT FRAME";
            nextFrameButton.UseVisualStyleBackColor = true;
            nextFrameButton.DragDrop += ReplayButton_DragDrop;
            nextFrameButton.DragOver += ReplayButton_DragOver;
            nextFrameButton.MouseDown += ReplayButton_MouseDown;
            // 
            // jumpBackButton
            // 
            jumpBackButton.AllowDrop = true;
            jumpBackButton.Dock = DockStyle.Fill;
            jumpBackButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            jumpBackButton.Location = new Point(2, 60);
            jumpBackButton.Margin = new Padding(2);
            jumpBackButton.Name = "jumpBackButton";
            jumpBackButton.Size = new Size(116, 54);
            jumpBackButton.TabIndex = 4;
            jumpBackButton.Text = "JUMP -2s";
            jumpBackButton.UseVisualStyleBackColor = true;
            jumpBackButton.DragDrop += ReplayButton_DragDrop;
            jumpBackButton.DragOver += ReplayButton_DragOver;
            jumpBackButton.MouseDown += ReplayButton_MouseDown;
            // 
            // speedDownButton
            // 
            speedDownButton.AllowDrop = true;
            speedDownButton.Dock = DockStyle.Fill;
            speedDownButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            speedDownButton.Location = new Point(122, 60);
            speedDownButton.Margin = new Padding(2);
            speedDownButton.Name = "speedDownButton";
            speedDownButton.Size = new Size(116, 54);
            speedDownButton.TabIndex = 5;
            speedDownButton.Text = "SPEED -10%";
            speedDownButton.UseVisualStyleBackColor = true;
            speedDownButton.DragDrop += ReplayButton_DragDrop;
            speedDownButton.DragOver += ReplayButton_DragOver;
            speedDownButton.MouseDown += ReplayButton_MouseDown;
            // 
            // speedUpButton
            // 
            speedUpButton.AllowDrop = true;
            speedUpButton.Dock = DockStyle.Fill;
            speedUpButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            speedUpButton.Location = new Point(242, 60);
            speedUpButton.Margin = new Padding(2);
            speedUpButton.Name = "speedUpButton";
            speedUpButton.Size = new Size(116, 54);
            speedUpButton.TabIndex = 6;
            speedUpButton.Text = "SPEED +10%";
            speedUpButton.UseVisualStyleBackColor = true;
            speedUpButton.DragDrop += ReplayButton_DragDrop;
            speedUpButton.DragOver += ReplayButton_DragOver;
            speedUpButton.MouseDown += ReplayButton_MouseDown;
            // 
            // connectionTabPage
            // 
            connectionTabPage.AutoScroll = true;
            connectionTabPage.Controls.Add(connectionScrollPanel);
            connectionTabPage.Location = new Point(4, 24);
            connectionTabPage.Name = "connectionTabPage";
            connectionTabPage.Padding = new Padding(2);
            connectionTabPage.Size = new Size(192, 72);
            connectionTabPage.TabIndex = 1;
            connectionTabPage.Text = "Settings";
            connectionTabPage.UseVisualStyleBackColor = true;
            // 
            // connectionScrollPanel
            // 
            connectionScrollPanel.AutoScroll = true;
            connectionScrollPanel.Controls.Add(connectionSettingsLayout);
            connectionScrollPanel.Dock = DockStyle.Fill;
            connectionScrollPanel.Location = new Point(2, 2);
            connectionScrollPanel.Margin = new Padding(0);
            connectionScrollPanel.Name = "connectionScrollPanel";
            connectionScrollPanel.Size = new Size(188, 68);
            connectionScrollPanel.TabIndex = 0;
            // 
            // connectionSettingsLayout
            // 
            connectionSettingsLayout.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            connectionSettingsLayout.ColumnCount = 2;
            connectionSettingsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));
            connectionSettingsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65F));
            connectionSettingsLayout.Controls.Add(hostLabel, 0, 0);
            connectionSettingsLayout.Controls.Add(hostTextBox, 1, 0);
            connectionSettingsLayout.Controls.Add(portLabel, 0, 1);
            connectionSettingsLayout.Controls.Add(portNumericUpDown, 1, 1);
            connectionSettingsLayout.Controls.Add(passwordLabel, 0, 2);
            connectionSettingsLayout.Controls.Add(passwordTextBox, 1, 2);
            connectionSettingsLayout.Controls.Add(connectButton, 1, 3);
            connectionSettingsLayout.Controls.Add(disconnectButton, 1, 4);
            connectionSettingsLayout.Controls.Add(connectionStatusLabel, 1, 5);
            connectionSettingsLayout.Controls.Add(osrpSourceLabel, 0, 6);
            connectionSettingsLayout.Controls.Add(osrpSourceComboBox, 1, 6);
            connectionSettingsLayout.Controls.Add(osrpSourcesStatusLabel, 1, 7);
            connectionSettingsLayout.Controls.Add(rememberPasswordCheckBox, 1, 8);
            connectionSettingsLayout.Controls.Add(connectionSettingsStatusLabel, 1, 9);
            connectionSettingsLayout.Controls.Add(alwaysOnTopCheckBox, 1, 10);
            connectionSettingsLayout.Location = new Point(0, 0);
            connectionSettingsLayout.Margin = new Padding(0);
            connectionSettingsLayout.Name = "connectionSettingsLayout";
            connectionSettingsLayout.RowCount = 11;
            connectionSettingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            connectionSettingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            connectionSettingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            connectionSettingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            connectionSettingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            connectionSettingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            connectionSettingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            connectionSettingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            connectionSettingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            connectionSettingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            connectionSettingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            connectionSettingsLayout.Size = new Size(391, 418);
            connectionSettingsLayout.TabIndex = 0;
            // 
            // hostLabel
            // 
            hostLabel.Anchor = AnchorStyles.Right;
            hostLabel.AutoSize = true;
            hostLabel.Location = new Point(73, 11);
            hostLabel.Name = "hostLabel";
            hostLabel.Size = new Size(60, 15);
            hostLabel.TabIndex = 0;
            hostLabel.Text = "OBS Host:";
            // 
            // hostTextBox
            // 
            hostTextBox.Dock = DockStyle.Fill;
            hostTextBox.Location = new Point(140, 6);
            hostTextBox.Margin = new Padding(4, 6, 4, 6);
            hostTextBox.Name = "hostTextBox";
            hostTextBox.Size = new Size(247, 23);
            hostTextBox.TabIndex = 1;
            hostTextBox.Text = "localhost";
            // 
            // portLabel
            // 
            portLabel.Anchor = AnchorStyles.Right;
            portLabel.AutoSize = true;
            portLabel.Location = new Point(76, 49);
            portLabel.Name = "portLabel";
            portLabel.Size = new Size(57, 15);
            portLabel.TabIndex = 2;
            portLabel.Text = "OBS Port:";
            // 
            // portNumericUpDown
            // 
            portNumericUpDown.Dock = DockStyle.Left;
            portNumericUpDown.Location = new Point(140, 44);
            portNumericUpDown.Margin = new Padding(4, 6, 4, 6);
            portNumericUpDown.Maximum = new decimal(new int[] { 65535, 0, 0, 0 });
            portNumericUpDown.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            portNumericUpDown.Name = "portNumericUpDown";
            portNumericUpDown.Size = new Size(100, 23);
            portNumericUpDown.TabIndex = 3;
            portNumericUpDown.Value = new decimal(new int[] { 4455, 0, 0, 0 });
            // 
            // passwordLabel
            // 
            passwordLabel.Anchor = AnchorStyles.Right;
            passwordLabel.AutoSize = true;
            passwordLabel.Location = new Point(48, 87);
            passwordLabel.Name = "passwordLabel";
            passwordLabel.Size = new Size(85, 15);
            passwordLabel.TabIndex = 4;
            passwordLabel.Text = "OBS Password:";
            // 
            // passwordTextBox
            // 
            passwordTextBox.Dock = DockStyle.Fill;
            passwordTextBox.Location = new Point(140, 82);
            passwordTextBox.Margin = new Padding(4, 6, 4, 6);
            passwordTextBox.Name = "passwordTextBox";
            passwordTextBox.PasswordChar = '*';
            passwordTextBox.Size = new Size(247, 23);
            passwordTextBox.TabIndex = 5;
            passwordTextBox.UseSystemPasswordChar = true;
            // 
            // connectButton
            // 
            connectButton.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            connectButton.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            connectButton.Location = new Point(140, 121);
            connectButton.Margin = new Padding(4);
            connectButton.Name = "connectButton";
            connectButton.Size = new Size(247, 23);
            connectButton.TabIndex = 6;
            connectButton.Text = "CONNECT";
            connectButton.UseVisualStyleBackColor = true;
            // 
            // disconnectButton
            // 
            disconnectButton.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            disconnectButton.Font = new Font("Segoe UI", 8F);
            disconnectButton.Location = new Point(140, 159);
            disconnectButton.Margin = new Padding(4);
            disconnectButton.Name = "disconnectButton";
            disconnectButton.Size = new Size(247, 23);
            disconnectButton.TabIndex = 7;
            disconnectButton.Text = "DISCONNECT";
            disconnectButton.UseVisualStyleBackColor = true;
            // 
            // connectionStatusLabel
            // 
            connectionStatusLabel.AutoSize = true;
            connectionStatusLabel.Dock = DockStyle.Fill;
            connectionStatusLabel.Font = new Font("Segoe UI", 8F);
            connectionStatusLabel.Location = new Point(139, 190);
            connectionStatusLabel.Name = "connectionStatusLabel";
            connectionStatusLabel.Size = new Size(249, 38);
            connectionStatusLabel.TabIndex = 8;
            connectionStatusLabel.Text = "Connection Status: Disconnected";
            connectionStatusLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // osrpSourceLabel
            // 
            osrpSourceLabel.Anchor = AnchorStyles.Right;
            osrpSourceLabel.AutoSize = true;
            osrpSourceLabel.Location = new Point(50, 239);
            osrpSourceLabel.Name = "osrpSourceLabel";
            osrpSourceLabel.Size = new Size(83, 15);
            osrpSourceLabel.TabIndex = 9;
            osrpSourceLabel.Text = "OSRP Source:";
            // 
            // osrpSourceComboBox
            // 
            osrpSourceComboBox.Dock = DockStyle.Fill;
            osrpSourceComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            osrpSourceComboBox.Enabled = false;
            osrpSourceComboBox.FormattingEnabled = true;
            osrpSourceComboBox.Location = new Point(140, 234);
            osrpSourceComboBox.Margin = new Padding(4, 6, 4, 6);
            osrpSourceComboBox.Name = "osrpSourceComboBox";
            osrpSourceComboBox.Size = new Size(247, 23);
            osrpSourceComboBox.TabIndex = 10;
            // 
            // osrpSourcesStatusLabel
            // 
            osrpSourcesStatusLabel.AutoSize = true;
            osrpSourcesStatusLabel.Dock = DockStyle.Fill;
            osrpSourcesStatusLabel.Font = new Font("Segoe UI", 8F);
            osrpSourcesStatusLabel.Location = new Point(139, 266);
            osrpSourcesStatusLabel.Name = "osrpSourcesStatusLabel";
            osrpSourcesStatusLabel.Size = new Size(249, 38);
            osrpSourcesStatusLabel.TabIndex = 11;
            osrpSourcesStatusLabel.Text = "Not connected to OBS.";
            osrpSourcesStatusLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // rememberPasswordCheckBox
            // 
            rememberPasswordCheckBox.Anchor = AnchorStyles.Left;
            rememberPasswordCheckBox.AutoSize = true;
            rememberPasswordCheckBox.Location = new Point(139, 313);
            rememberPasswordCheckBox.Name = "rememberPasswordCheckBox";
            rememberPasswordCheckBox.Size = new Size(145, 19);
            rememberPasswordCheckBox.TabIndex = 12;
            rememberPasswordCheckBox.Text = "Remember OBS Password";
            rememberPasswordCheckBox.UseVisualStyleBackColor = true;
            // 
            // connectionSettingsStatusLabel
            // 
            connectionSettingsStatusLabel.AutoSize = true;
            connectionSettingsStatusLabel.Dock = DockStyle.Fill;
            connectionSettingsStatusLabel.Font = new Font("Segoe UI", 8F);
            connectionSettingsStatusLabel.Location = new Point(139, 342);
            connectionSettingsStatusLabel.Name = "connectionSettingsStatusLabel";
            connectionSettingsStatusLabel.Size = new Size(249, 38);
            connectionSettingsStatusLabel.TabIndex = 13;
            connectionSettingsStatusLabel.Text = "Connection settings are not saved yet.";
            connectionSettingsStatusLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // alwaysOnTopCheckBox
            // 
            alwaysOnTopCheckBox.Anchor = AnchorStyles.Left;
            alwaysOnTopCheckBox.AutoSize = true;
            alwaysOnTopCheckBox.Location = new Point(139, 389);
            alwaysOnTopCheckBox.Name = "alwaysOnTopCheckBox";
            alwaysOnTopCheckBox.Size = new Size(103, 19);
            alwaysOnTopCheckBox.TabIndex = 14;
            alwaysOnTopCheckBox.Text = "Always on Top";
            alwaysOnTopCheckBox.UseVisualStyleBackColor = true;
            alwaysOnTopCheckBox.CheckedChanged += AlwaysOnTopCheckBox_CheckedChanged;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = SystemColors.Control;
            ClientSize = new Size(495, 399);
            Controls.Add(mainTabControl);
            MinimumSize = new Size(180, 120);
            Name = "Form1";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "OBS Sport Replay Controller";
            Load += Form1_Load;
            Resize += Form1_Resize;
            mainTabControl.ResumeLayout(false);
            replayTabPage.ResumeLayout(false);
            replayControlsScrollPanel.ResumeLayout(false);
            replayControlsLayout.ResumeLayout(false);
            connectionTabPage.ResumeLayout(false);
            connectionScrollPanel.ResumeLayout(false);
            connectionSettingsLayout.ResumeLayout(false);
            connectionSettingsLayout.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)portNumericUpDown).EndInit();
            ResumeLayout(false);
        }

        private void ConfigureReplayButton(Button button, string name, string text, int tabIndex)
        {
            button.AllowDrop = true;
            button.Dock = DockStyle.Fill;
            button.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            button.Margin = new Padding(2);
            button.Name = name;
            button.TabIndex = tabIndex;
            button.Text = text;
            button.UseVisualStyleBackColor = true;
            button.DragDrop += ReplayButton_DragDrop;
            button.DragOver += ReplayButton_DragOver;
            button.MouseDown += ReplayButton_MouseDown;
        }

        #endregion
    }
}
