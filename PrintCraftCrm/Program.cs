using System;
using System.Windows.Forms;
using PrintCraftCrm.Data;
using PrintCraftCrm.Forms;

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
                var cloudSync = new CloudSyncService();
                if (cloudSync.ConfigureIfNeeded(null))
                {
                    try
                    {
                        cloudSync.StartPeriodicBackup();
                        var synchronizedRows = cloudSync.SyncFromLocal();
                        MessageBox.Show("Cloud backup is connected. " + synchronizedRows.ToString() + " local records were backed up. Automatic backups run every minute while the app is open.", "Cloud backup ready", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception syncException)
                    {
                        var errorPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PrintCraftCrm", "CloudBackupError.log");
                        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(errorPath));
                        System.IO.File.WriteAllText(errorPath, syncException.ToString());
                        MessageBox.Show("The local CRM is ready, but cloud backup did not complete. The error was saved to " + errorPath + "\r\n\r\n" + syncException.Message, "Cloud backup warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                Application.Run(new LoginForm());
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "PrintCraft CRM startup error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
