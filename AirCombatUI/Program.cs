namespace AirCombatUI
{
    internal static class Program
    {
        internal const string Version = "0.2";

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
                MessageBox.Show($"Check planes.txt and defines.txt in {AppContext.BaseDirectory}\n\n{ex.Message}",
                    "Could not open simulator data", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Application.Run(form);
        }
    }
}
