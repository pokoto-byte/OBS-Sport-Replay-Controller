namespace OBS_Sport_Replay_Controller
{
    partial class ReplayBrowserForm
    {
        private System.ComponentModel.IContainer components = null;
        private TableLayoutPanel browserLayout;
        private DataGridView replayDataGridView;
        private DataGridViewTextBoxColumn filenameColumn;
        private DataGridViewTextBoxColumn dateTimeColumn;
        private DataGridViewTextBoxColumn fileSizeColumn;
        private DataGridViewButtonColumn loadColumn;
        private Label statusLabel;
        private FlowLayoutPanel buttonPanel;
        private Label sortLabel;
        private ComboBox sortComboBox;
        private Button refreshButton;
        private Button closeButton;

        private void InitializeComponent()
        {
            DataGridViewCellStyle headerStyle = new DataGridViewCellStyle();
            DataGridViewCellStyle replayRowStyle = new DataGridViewCellStyle();
            browserLayout = new TableLayoutPanel();
            replayDataGridView = new DataGridView();
            filenameColumn = new DataGridViewTextBoxColumn();
            dateTimeColumn = new DataGridViewTextBoxColumn();
            fileSizeColumn = new DataGridViewTextBoxColumn();
            loadColumn = new DataGridViewButtonColumn();
            statusLabel = new Label();
            buttonPanel = new FlowLayoutPanel();
            sortLabel = new Label();
            sortComboBox = new ComboBox();
            refreshButton = new Button();
            closeButton = new Button();
            browserLayout.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)replayDataGridView).BeginInit();
            buttonPanel.SuspendLayout();
            SuspendLayout();

            browserLayout.BackColor = Color.FromArgb(25, 29, 34);
            browserLayout.ColumnCount = 1;
            browserLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            browserLayout.Controls.Add(replayDataGridView, 0, 0);
            browserLayout.Controls.Add(statusLabel, 0, 1);
            browserLayout.Controls.Add(buttonPanel, 0, 2);
            browserLayout.Dock = DockStyle.Fill;
            browserLayout.Location = new Point(0, 0);
            browserLayout.Margin = new Padding(0);
            browserLayout.Name = "browserLayout";
            browserLayout.Padding = new Padding(8);
            browserLayout.RowCount = 3;
            browserLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            browserLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            browserLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            browserLayout.Size = new Size(620, 390);
            browserLayout.TabIndex = 0;

            replayDataGridView.AllowUserToAddRows = false;
            replayDataGridView.AllowUserToDeleteRows = false;
            replayDataGridView.AllowUserToResizeRows = false;
            replayDataGridView.AutoGenerateColumns = false;
            replayDataGridView.BackgroundColor = Color.FromArgb(25, 29, 34);
            replayDataGridView.BorderStyle = BorderStyle.None;
            replayDataGridView.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            replayDataGridView.Dock = DockStyle.Fill;
            replayDataGridView.EditMode = DataGridViewEditMode.EditProgrammatically;
            replayDataGridView.GridColor = Color.FromArgb(68, 76, 86);
            replayDataGridView.MultiSelect = false;
            replayDataGridView.Name = "replayDataGridView";
            replayDataGridView.ReadOnly = true;
            replayDataGridView.RowHeadersVisible = false;
            replayDataGridView.RowTemplate.Height = 42;
            replayDataGridView.ScrollBars = ScrollBars.Vertical;
            replayDataGridView.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            replayDataGridView.TabIndex = 0;
            replayDataGridView.Columns.Add(filenameColumn);
            replayDataGridView.Columns.Add(dateTimeColumn);
            replayDataGridView.Columns.Add(fileSizeColumn);
            replayDataGridView.Columns.Add(loadColumn);

            replayDataGridView.EnableHeadersVisualStyles = false;
            replayDataGridView.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            replayDataGridView.ColumnHeadersDefaultCellStyle = headerStyle;
            replayDataGridView.DefaultCellStyle = replayRowStyle;

            headerStyle.BackColor = Color.FromArgb(38, 43, 50);
            headerStyle.ForeColor = Color.White;
            headerStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            headerStyle.SelectionBackColor = Color.FromArgb(38, 43, 50);
            headerStyle.SelectionForeColor = Color.White;
            replayDataGridView.ColumnHeadersDefaultCellStyle = headerStyle;

            replayRowStyle.BackColor = Color.FromArgb(31, 36, 42);
            replayRowStyle.ForeColor = Color.White;
            replayRowStyle.Font = new Font("Segoe UI", 9F);
            replayRowStyle.SelectionBackColor = Color.FromArgb(62, 54, 92);
            replayRowStyle.SelectionForeColor = Color.White;

            filenameColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            filenameColumn.DataPropertyName = "Filename";
            filenameColumn.HeaderText = "Replay filename";
            filenameColumn.MinimumWidth = 220;
            filenameColumn.Name = "filenameColumn";
            filenameColumn.ReadOnly = true;

            dateTimeColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            dateTimeColumn.DataPropertyName = "DateTime";
            dateTimeColumn.DefaultCellStyle = new DataGridViewCellStyle { Format = "yyyy-MM-dd HH:mm:ss" };
            dateTimeColumn.HeaderText = "Date and time";
            dateTimeColumn.MinimumWidth = 150;
            dateTimeColumn.Name = "dateTimeColumn";
            dateTimeColumn.ReadOnly = true;

            fileSizeColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            fileSizeColumn.DataPropertyName = "FileSize";
            fileSizeColumn.HeaderText = "File size";
            fileSizeColumn.MinimumWidth = 90;
            fileSizeColumn.Name = "fileSizeColumn";
            fileSizeColumn.ReadOnly = true;

            loadColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            loadColumn.FlatStyle = FlatStyle.Flat;
            loadColumn.HeaderText = "LOAD";
            loadColumn.Name = "loadColumn";
            loadColumn.Text = "LOAD";
            loadColumn.UseColumnTextForButtonValue = true;
            loadColumn.Width = 74;

            replayDataGridView.CellContentClick += ReplayDataGridView_CellContentClick;
            replayDataGridView.CellMouseDoubleClick += ReplayDataGridView_CellMouseDoubleClick;

            statusLabel.AutoSize = false;
            statusLabel.BackColor = Color.FromArgb(25, 29, 34);
            statusLabel.Dock = DockStyle.Fill;
            statusLabel.ForeColor = Color.FromArgb(210, 216, 223);
            statusLabel.Name = "statusLabel";
            statusLabel.Text = "Ready.";
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;

            buttonPanel.BackColor = Color.FromArgb(25, 29, 34);
            buttonPanel.Dock = DockStyle.Fill;
            buttonPanel.FlowDirection = FlowDirection.LeftToRight;
            buttonPanel.Margin = new Padding(0);
            buttonPanel.Name = "buttonPanel";
            buttonPanel.Padding = new Padding(0);
            buttonPanel.TabIndex = 2;

            sortLabel.Anchor = AnchorStyles.Left;
            sortLabel.AutoSize = true;
            sortLabel.ForeColor = Color.White;
            sortLabel.Margin = new Padding(0, 9, 6, 0);
            sortLabel.Name = "sortLabel";
            sortLabel.Text = "Sort:";

            sortComboBox.BackColor = Color.FromArgb(38, 43, 50);
            sortComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            sortComboBox.FlatStyle = FlatStyle.Flat;
            sortComboBox.ForeColor = Color.White;
            sortComboBox.Margin = new Padding(0, 5, 12, 0);
            sortComboBox.Name = "sortComboBox";
            sortComboBox.Size = new Size(180, 23);
            sortComboBox.TabIndex = 0;
            sortComboBox.Items.AddRange(new object[]
            {
                "Date (Newest first)",
                "Date (Oldest first)",
                "Filename (A-Z)",
                "Filename (Z-A)"
            });
            sortComboBox.SelectedIndex = 0;

            refreshButton.BackColor = Color.FromArgb(62, 54, 92);
            refreshButton.FlatAppearance.BorderColor = Color.FromArgb(184, 151, 255);
            refreshButton.FlatStyle = FlatStyle.Flat;
            refreshButton.ForeColor = Color.White;
            refreshButton.Name = "refreshButton";
            refreshButton.Margin = new Padding(0, 0, 6, 0);
            refreshButton.Size = new Size(110, 34);
            refreshButton.TabIndex = 1;
            refreshButton.Text = "REFRESH";
            refreshButton.UseVisualStyleBackColor = false;
            refreshButton.Click += RefreshButton_Click;

            closeButton.BackColor = Color.FromArgb(38, 43, 50);
            closeButton.FlatAppearance.BorderColor = Color.FromArgb(92, 111, 130);
            closeButton.FlatStyle = FlatStyle.Flat;
            closeButton.ForeColor = Color.White;
            closeButton.Name = "closeButton";
            closeButton.Margin = new Padding(0);
            closeButton.Size = new Size(110, 34);
            closeButton.TabIndex = 2;
            closeButton.Text = "CLOSE";
            closeButton.UseVisualStyleBackColor = false;
            closeButton.Click += CloseButton_Click;

            buttonPanel.Controls.Add(sortLabel);
            buttonPanel.Controls.Add(sortComboBox);
            buttonPanel.Controls.Add(refreshButton);
            buttonPanel.Controls.Add(closeButton);

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(25, 29, 34);
            ClientSize = new Size(620, 390);
            Controls.Add(browserLayout);
            ForeColor = Color.White;
            MinimumSize = new Size(520, 330);
            Name = "ReplayBrowserForm";
            StartPosition = FormStartPosition.CenterParent;
            Text = "Replay Browser";

            browserLayout.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)replayDataGridView).EndInit();
            buttonPanel.ResumeLayout(false);
            ResumeLayout(false);
        }
    }
}
