namespace OBS_Sport_Replay_Controller
{
    partial class ReplayBrowserForm
    {
        private System.ComponentModel.IContainer components = null;
        private TableLayoutPanel browserLayout;
        private DataGridView replayDataGridView;
        private DataGridViewImageColumn previewColumn;
        private DataGridViewTextBoxColumn infoColumn;
        private Panel statusPanel;
        private Label statusLabel;
        private FlowLayoutPanel sortPanel;
        private FlowLayoutPanel buttonPanel;
        private Label sortLabel;
        private ComboBox sortComboBox;
        private Button refreshButton;
        private Button closeButton;

        private void InitializeComponent()
        {
            DataGridViewCellStyle headerStyle = new DataGridViewCellStyle();
            DataGridViewCellStyle replayRowStyle = new DataGridViewCellStyle();
            DataGridViewCellStyle previewStyle = new DataGridViewCellStyle();
            DataGridViewCellStyle infoStyle = new DataGridViewCellStyle();
            browserLayout = new TableLayoutPanel();
            replayDataGridView = new DataGridView();
            previewColumn = new DataGridViewImageColumn();
            infoColumn = new DataGridViewTextBoxColumn();
            statusPanel = new Panel();
            statusLabel = new Label();
            sortPanel = new FlowLayoutPanel();
            buttonPanel = new FlowLayoutPanel();
            sortLabel = new Label();
            sortComboBox = new ComboBox();
            refreshButton = new Button();
            closeButton = new Button();
            browserLayout.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)replayDataGridView).BeginInit();
            statusPanel.SuspendLayout();
            sortPanel.SuspendLayout();
            buttonPanel.SuspendLayout();
            SuspendLayout();

            browserLayout.BackColor = Color.FromArgb(25, 29, 34);
            browserLayout.ColumnCount = 1;
            browserLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            browserLayout.Controls.Add(replayDataGridView, 0, 0);
            browserLayout.Controls.Add(statusPanel, 0, 1);
            browserLayout.Controls.Add(sortPanel, 0, 2);
            browserLayout.Controls.Add(buttonPanel, 0, 3);
            browserLayout.Dock = DockStyle.Fill;
            browserLayout.Location = new Point(0, 0);
            browserLayout.Margin = new Padding(0);
            browserLayout.Name = "browserLayout";
            browserLayout.Padding = new Padding(2);
            browserLayout.RowCount = 4;
            browserLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            browserLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            browserLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            browserLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            browserLayout.Size = new Size(301, 593);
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
            replayDataGridView.Margin = new Padding(0);
            replayDataGridView.MultiSelect = false;
            replayDataGridView.Name = "replayDataGridView";
            replayDataGridView.ReadOnly = true;
            replayDataGridView.RowHeadersVisible = false;
            replayDataGridView.RowTemplate.Height = 96;
            replayDataGridView.ScrollBars = ScrollBars.Vertical;
            replayDataGridView.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            replayDataGridView.TabIndex = 0;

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

            previewColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            previewStyle.NullValue = null;
            previewColumn.DefaultCellStyle = previewStyle;
            previewColumn.HeaderText = "PREVIEW";
            previewColumn.ImageLayout = DataGridViewImageCellLayout.Zoom;
            previewColumn.Name = "Preview";
            previewColumn.ReadOnly = true;
            previewColumn.Resizable = DataGridViewTriState.False;
            previewColumn.Width = 166;

            infoColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            infoStyle.WrapMode = DataGridViewTriState.True;
            infoColumn.DefaultCellStyle = infoStyle;
            infoColumn.HeaderText = "INFO";
            infoColumn.MinimumWidth = 65;
            infoColumn.Name = "Info";
            infoColumn.ReadOnly = true;
            infoColumn.Resizable = DataGridViewTriState.True;
            infoColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            infoColumn.Width = 130;
            replayDataGridView.Columns.AddRange(new DataGridViewColumn[] { previewColumn, infoColumn });

            replayDataGridView.CellMouseClick += ReplayDataGridView_CellMouseClick;
            replayDataGridView.CellMouseDoubleClick += ReplayDataGridView_CellMouseDoubleClick;
            replayDataGridView.ColumnWidthChanged += ReplayDataGridView_ColumnWidthChanged;

            statusPanel.AutoScroll = true;
            statusPanel.BackColor = Color.FromArgb(25, 29, 34);
            statusPanel.Controls.Add(statusLabel);
            statusPanel.Dock = DockStyle.Fill;
            statusPanel.Margin = new Padding(0);
            statusPanel.Name = "statusPanel";

            statusLabel.AutoSize = false;
            statusLabel.BackColor = Color.FromArgb(25, 29, 34);
            statusLabel.ForeColor = Color.FromArgb(210, 216, 223);
            statusLabel.Location = new Point(0, 0);
            statusLabel.Margin = new Padding(0);
            statusLabel.Name = "statusLabel";
            statusLabel.Size = new Size(297, 22);
            statusLabel.Text = "Ready.";
            statusLabel.TextAlign = ContentAlignment.TopLeft;

            sortPanel.BackColor = Color.FromArgb(25, 29, 34);
            sortPanel.Dock = DockStyle.Fill;
            sortPanel.FlowDirection = FlowDirection.LeftToRight;
            sortPanel.Margin = new Padding(0);
            sortPanel.Name = "sortPanel";
            sortPanel.TabIndex = 2;

            buttonPanel.BackColor = Color.FromArgb(25, 29, 34);
            buttonPanel.Dock = DockStyle.Fill;
            buttonPanel.FlowDirection = FlowDirection.LeftToRight;
            buttonPanel.Margin = new Padding(0);
            buttonPanel.Name = "buttonPanel";
            buttonPanel.Padding = new Padding(0);
            buttonPanel.TabIndex = 3;

            sortLabel.Anchor = AnchorStyles.Left;
            sortLabel.AutoSize = true;
            sortLabel.ForeColor = Color.White;
            sortLabel.Margin = new Padding(0, 7, 6, 0);
            sortLabel.Name = "sortLabel";
            sortLabel.Text = "Sort:";

            sortComboBox.BackColor = Color.FromArgb(38, 43, 50);
            sortComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            sortComboBox.FlatStyle = FlatStyle.Flat;
            sortComboBox.ForeColor = Color.White;
            sortComboBox.Margin = new Padding(0, 3, 12, 0);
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

            sortPanel.Controls.Add(sortLabel);
            sortPanel.Controls.Add(sortComboBox);
            buttonPanel.Controls.Add(refreshButton);
            buttonPanel.Controls.Add(closeButton);

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(25, 29, 34);
            ClientSize = new Size(301, 593);
            Controls.Add(browserLayout);
            ForeColor = Color.White;
            MinimumSize = new Size(252, 632);
            Name = "ReplayBrowserForm";
            StartPosition = FormStartPosition.CenterParent;
            Text = "Replay Browser";

            browserLayout.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)replayDataGridView).EndInit();
            statusPanel.ResumeLayout(false);
            sortPanel.ResumeLayout(false);
            sortPanel.PerformLayout();
            buttonPanel.ResumeLayout(false);
            ResumeLayout(false);
        }
    }
}
