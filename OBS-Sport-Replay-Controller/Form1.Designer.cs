namespace OBS_Sport_Replay_Controller
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;
        private SourceStatusIndicator sourceStatusPanel;
        private Panel replayControlsScrollPanel;
        private TableLayoutPanel replayControlsLayout;
        private RoundedReplayButton playPauseButton;
        private RoundedReplayButton restartButton;
        private RoundedReplayButton previousFrameButton;
        private RoundedReplayButton nextFrameButton;
        private RoundedReplayButton jumpBackButton;
        private RoundedReplayButton speedDownButton;
        private RoundedReplayButton speedUpButton;
        private RoundedReplayButton replayBrowserButton;
        private RoundedReplayButton setupButton;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                settingsForm?.Dispose();
                components?.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            sourceStatusPanel = new SourceStatusIndicator();
            replayControlsScrollPanel = new Panel();
            replayControlsLayout = new TableLayoutPanel();
            playPauseButton = new RoundedReplayButton();
            restartButton = new RoundedReplayButton();
            previousFrameButton = new RoundedReplayButton();
            nextFrameButton = new RoundedReplayButton();
            jumpBackButton = new RoundedReplayButton();
            speedDownButton = new RoundedReplayButton();
            speedUpButton = new RoundedReplayButton();
            replayBrowserButton = new RoundedReplayButton();
            setupButton = new RoundedReplayButton();
            replayControlsScrollPanel.SuspendLayout();
            replayControlsLayout.SuspendLayout();
            replayBrowserButton.SuspendLayout();
            setupButton.SuspendLayout();
            SuspendLayout();
            // 
            // sourceStatusPanel
            // 
            sourceStatusPanel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            sourceStatusPanel.BackColor = Color.FromArgb(38, 43, 50);
            sourceStatusPanel.Location = new Point(81, 4);
            sourceStatusPanel.Name = "sourceStatusPanel";
            sourceStatusPanel.Size = new Size(16, 16);
            sourceStatusPanel.TabIndex = 0;
            sourceStatusPanel.Click += SetupButton_Click;
            // 
            // replayControlsScrollPanel
            // 
            replayControlsScrollPanel.BackColor = Color.FromArgb(25, 29, 34);
            replayControlsScrollPanel.Controls.Add(replayControlsLayout);
            replayControlsScrollPanel.Dock = DockStyle.Fill;
            replayControlsScrollPanel.Location = new Point(0, 0);
            replayControlsScrollPanel.Margin = new Padding(0);
            replayControlsScrollPanel.Name = "replayControlsScrollPanel";
            replayControlsScrollPanel.Size = new Size(420, 181);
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
            replayControlsLayout.Controls.Add(setupButton, 3, 1);
            replayControlsLayout.Dock = DockStyle.Fill;
            replayControlsLayout.Location = new Point(0, 0);
            replayControlsLayout.Margin = new Padding(0);
            replayControlsLayout.Name = "replayControlsLayout";
            replayControlsLayout.RowCount = 2;
            replayControlsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            replayControlsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            replayControlsLayout.Size = new Size(420, 181);
            replayControlsLayout.TabIndex = 0;
            // 
            // playPauseButton
            // 
            playPauseButton.AllowDrop = true;
            playPauseButton.BackColor = Color.FromArgb(19, 62, 42);
            playPauseButton.BorderColor = Color.FromArgb(61, 221, 130);
            playPauseButton.Dock = DockStyle.Fill;
            playPauseButton.FlatStyle = FlatStyle.Flat;
            playPauseButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            playPauseButton.ForeColor = Color.White;
            playPauseButton.Location = new Point(2, 2);
            playPauseButton.Margin = new Padding(2);
            playPauseButton.Name = "playPauseButton";
            playPauseButton.Size = new Size(101, 86);
            playPauseButton.Symbol = ReplaySymbol.PlayPause;
            playPauseButton.TabIndex = 0;
            playPauseButton.Text = "PLAY / PAUSE";
            playPauseButton.UseVisualStyleBackColor = false;
            playPauseButton.DragDrop += ReplayButton_DragDrop;
            playPauseButton.DragOver += ReplayButton_DragOver;
            playPauseButton.MouseDown += ReplayButton_MouseDown;
            // 
            // restartButton
            // 
            restartButton.AllowDrop = true;
            restartButton.BackColor = Color.FromArgb(78, 44, 20);
            restartButton.BorderColor = Color.FromArgb(255, 158, 65);
            restartButton.Dock = DockStyle.Fill;
            restartButton.FlatStyle = FlatStyle.Flat;
            restartButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            restartButton.ForeColor = Color.White;
            restartButton.Location = new Point(107, 2);
            restartButton.Margin = new Padding(2);
            restartButton.Name = "restartButton";
            restartButton.Size = new Size(101, 86);
            restartButton.Symbol = ReplaySymbol.Restart;
            restartButton.TabIndex = 1;
            restartButton.Text = "RESTART";
            restartButton.UseVisualStyleBackColor = false;
            restartButton.DragDrop += ReplayButton_DragDrop;
            restartButton.DragOver += ReplayButton_DragOver;
            restartButton.MouseDown += ReplayButton_MouseDown;
            // 
            // previousFrameButton
            // 
            previousFrameButton.AllowDrop = true;
            previousFrameButton.BackColor = Color.FromArgb(23, 48, 82);
            previousFrameButton.BorderColor = Color.FromArgb(87, 164, 255);
            previousFrameButton.Dock = DockStyle.Fill;
            previousFrameButton.FlatStyle = FlatStyle.Flat;
            previousFrameButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            previousFrameButton.ForeColor = Color.White;
            previousFrameButton.Location = new Point(212, 2);
            previousFrameButton.Margin = new Padding(2);
            previousFrameButton.Name = "previousFrameButton";
            previousFrameButton.Size = new Size(101, 86);
            previousFrameButton.Symbol = ReplaySymbol.PreviousFrame;
            previousFrameButton.TabIndex = 2;
            previousFrameButton.Text = "PREV FRAME";
            previousFrameButton.UseVisualStyleBackColor = false;
            previousFrameButton.DragDrop += ReplayButton_DragDrop;
            previousFrameButton.DragOver += ReplayButton_DragOver;
            previousFrameButton.MouseDown += ReplayButton_MouseDown;
            // 
            // nextFrameButton
            // 
            nextFrameButton.AllowDrop = true;
            nextFrameButton.BackColor = Color.FromArgb(23, 48, 82);
            nextFrameButton.BorderColor = Color.FromArgb(87, 164, 255);
            nextFrameButton.Dock = DockStyle.Fill;
            nextFrameButton.FlatStyle = FlatStyle.Flat;
            nextFrameButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            nextFrameButton.ForeColor = Color.White;
            nextFrameButton.Location = new Point(317, 2);
            nextFrameButton.Margin = new Padding(2);
            nextFrameButton.Name = "nextFrameButton";
            nextFrameButton.Size = new Size(101, 86);
            nextFrameButton.Symbol = ReplaySymbol.NextFrame;
            nextFrameButton.TabIndex = 3;
            nextFrameButton.Text = "NEXT FRAME";
            nextFrameButton.UseVisualStyleBackColor = false;
            nextFrameButton.DragDrop += ReplayButton_DragDrop;
            nextFrameButton.DragOver += ReplayButton_DragOver;
            nextFrameButton.MouseDown += ReplayButton_MouseDown;
            // 
            // jumpBackButton
            // 
            jumpBackButton.AllowDrop = true;
            jumpBackButton.BackColor = Color.FromArgb(57, 34, 79);
            jumpBackButton.BorderColor = Color.FromArgb(196, 132, 255);
            jumpBackButton.Dock = DockStyle.Fill;
            jumpBackButton.FlatStyle = FlatStyle.Flat;
            jumpBackButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            jumpBackButton.ForeColor = Color.White;
            jumpBackButton.Location = new Point(2, 92);
            jumpBackButton.Margin = new Padding(2);
            jumpBackButton.Name = "jumpBackButton";
            jumpBackButton.Size = new Size(101, 87);
            jumpBackButton.Symbol = ReplaySymbol.JumpBack;
            jumpBackButton.TabIndex = 4;
            jumpBackButton.Text = "JUMP -2s";
            jumpBackButton.UseVisualStyleBackColor = false;
            jumpBackButton.DragDrop += ReplayButton_DragDrop;
            jumpBackButton.DragOver += ReplayButton_DragOver;
            jumpBackButton.MouseDown += ReplayButton_MouseDown;
            // 
            // speedDownButton
            // 
            speedDownButton.AllowDrop = true;
            speedDownButton.BackColor = Color.FromArgb(79, 32, 38);
            speedDownButton.BorderColor = Color.FromArgb(255, 105, 113);
            speedDownButton.Dock = DockStyle.Fill;
            speedDownButton.FlatStyle = FlatStyle.Flat;
            speedDownButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            speedDownButton.ForeColor = Color.White;
            speedDownButton.Location = new Point(107, 92);
            speedDownButton.Margin = new Padding(2);
            speedDownButton.Name = "speedDownButton";
            speedDownButton.Size = new Size(101, 87);
            speedDownButton.Symbol = ReplaySymbol.Minus;
            speedDownButton.TabIndex = 5;
            speedDownButton.Text = "SPEED -10%";
            speedDownButton.UseVisualStyleBackColor = false;
            speedDownButton.DragDrop += ReplayButton_DragDrop;
            speedDownButton.DragOver += ReplayButton_DragOver;
            speedDownButton.MouseDown += ReplayButton_MouseDown;
            // 
            // speedUpButton
            // 
            speedUpButton.AllowDrop = true;
            speedUpButton.BackColor = Color.FromArgb(17, 61, 66);
            speedUpButton.BorderColor = Color.FromArgb(67, 220, 229);
            speedUpButton.Dock = DockStyle.Fill;
            speedUpButton.FlatStyle = FlatStyle.Flat;
            speedUpButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            speedUpButton.ForeColor = Color.White;
            speedUpButton.Location = new Point(212, 92);
            speedUpButton.Margin = new Padding(2);
            speedUpButton.Name = "speedUpButton";
            speedUpButton.Size = new Size(101, 87);
            speedUpButton.Symbol = ReplaySymbol.Plus;
            speedUpButton.TabIndex = 6;
            speedUpButton.Text = "SPEED +10%";
            speedUpButton.UseVisualStyleBackColor = false;
            speedUpButton.DragDrop += ReplayButton_DragDrop;
            speedUpButton.DragOver += ReplayButton_DragOver;
            speedUpButton.MouseDown += ReplayButton_MouseDown;
            //
            // replayBrowserButton
            //
            replayBrowserButton.AllowDrop = false;
            replayBrowserButton.BackColor = Color.FromArgb(62, 54, 92);
            replayBrowserButton.BorderColor = Color.FromArgb(184, 151, 255);
            replayBrowserButton.Dock = DockStyle.Fill;
            replayBrowserButton.FlatStyle = FlatStyle.Flat;
            replayBrowserButton.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            replayBrowserButton.ForeColor = Color.White;
            replayBrowserButton.Margin = new Padding(2);
            replayBrowserButton.Name = "replayBrowserButton";
            replayBrowserButton.Symbol = ReplaySymbol.None;
            replayBrowserButton.TabIndex = 8;
            replayBrowserButton.Text = "REPLAY BROWSER";
            replayBrowserButton.UseVisualStyleBackColor = false;
            replayBrowserButton.Click += ReplayBrowserButton_Click;
            //
            // setupButton
            //
            setupButton.BackColor = Color.FromArgb(38, 43, 50);
            setupButton.Controls.Add(sourceStatusPanel);
            setupButton.Dock = DockStyle.Fill;
            setupButton.FlatStyle = FlatStyle.Flat;
            setupButton.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            setupButton.ForeColor = Color.White;
            setupButton.Location = new Point(317, 92);
            setupButton.Margin = new Padding(2);
            setupButton.Name = "setupButton";
            setupButton.Size = new Size(101, 87);
            setupButton.Symbol = ReplaySymbol.Setup;
            setupButton.TabIndex = 7;
            setupButton.Text = "SETUP";
            setupButton.UseVisualStyleBackColor = false;
            setupButton.Click += SetupButton_Click;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(25, 29, 34);
            ClientSize = new Size(420, 181);
            Controls.Add(replayControlsScrollPanel);
            MinimumSize = new Size(210, 220);
            Name = "Form1";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "OBS Sport Replay Controller";
            Load += Form1_Load;
            Resize += Form1_Resize;
            replayControlsScrollPanel.ResumeLayout(false);
            replayControlsLayout.ResumeLayout(false);
            replayBrowserButton.ResumeLayout(false);
            setupButton.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion
    }
}
