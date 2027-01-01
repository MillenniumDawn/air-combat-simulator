namespace AirCombatUI
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            MainUIForm form;
            try
            {
                form = new MainUIForm();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException
                or InvalidOperationException or Newtonsoft.Json.JsonException)
            {
                MessageBox.Show($"{ex.Message}\n\nFix this, or rename the file in {AppContext.BaseDirectory} to start without it.",
                    "Could not open simulator data", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Application.Run(form);
        }
    }
}
