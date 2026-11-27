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
                try
                {
                    new CloudSyncService().SyncFromLocal();
                }
                catch (Exception syncException)
                {
                    var errorPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CloudSyncError.log");
                    System.IO.File.WriteAllText(errorPath, syncException.ToString());
                    MessageBox.Show(syncException.Message, "Cloud synchronization warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
