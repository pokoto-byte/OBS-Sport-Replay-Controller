namespace OBS_Sport_Replay_Controller
{
    public partial class SettingsForm : Form
    {
        public SettingsForm()
        {
            InitializeComponent();
            replayFolderBrowseButton.Click += ReplayFolderBrowseButton_Click;
        }

        private void ReplayFolderBrowseButton_Click(object? sender, EventArgs e)
        {
            using FolderBrowserDialog dialog = new()
            {
                Description = "Select the folder containing Replay Buffer MP4 files.",
                ShowNewFolderButton = true
            };
            if (Directory.Exists(replayFolderTextBox.Text))
            {
                dialog.InitialDirectory = replayFolderTextBox.Text;
            }

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                replayFolderTextBox.Text = dialog.SelectedPath;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnFormClosing(e);
        }
    }
}
