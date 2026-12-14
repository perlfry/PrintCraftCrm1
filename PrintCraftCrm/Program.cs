using System;
using System.Windows.Forms;
using PrintCraftCrm.Data;
using PrintCraftCrm.Forms;
using PrintCraftCrm.Services;

namespace PrintCraftCrm
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                FrontDeskRepository.EnsureDatabaseAndSeed();
                LocalApiHost.EnsureAvailable();
                var cloudSync = new CloudSyncService();
                if (System.IO.File.Exists(CloudSyncService.SettingsFilePath)) cloudSync.StartPeriodicBackup();
                Application.Run(new LoginForm());
            }
            catch (Exception ex)
            {
                var errorPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PrintCraftCrm", "StartupError.log");
                try
                {
                    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(errorPath));
                    System.IO.File.WriteAllText(errorPath, DateTime.UtcNow.ToString("o") + Environment.NewLine + ex);
                }
                catch (System.IO.IOException) { }
                catch (UnauthorizedAccessException) { }

                MessageBox.Show(ex.Message + "\r\n\r\nStartup details: " + errorPath, "PrintCraft CRM startup error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                LocalApiHost.Stop();
            }
        }
    }
}
