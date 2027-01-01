namespace OBS_Sport_Replay_Controller
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            using Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath)
                ?? throw new InvalidOperationException("Could not load the application icon from the executable.");
            Form1 mainForm = new();
            mainForm.SetApplicationIcon(icon);
            Application.Run(mainForm);
        }
    }
}