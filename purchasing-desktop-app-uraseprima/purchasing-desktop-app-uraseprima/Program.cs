using System;
using System.Windows.Forms;
using PurchasingUP.Core;
using PurchasingUP.Forms;

namespace PurchasingUP
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Loop login agar Logout dapat kembali ke layar Login dengan bersih
            while (true)
            {
                using (var loginForm = new FrmLogin())
                {
                    if (loginForm.ShowDialog() != DialogResult.OK || !UserSession.IsLoggedIn)
                    {
                        break;
                    }
                }

                bool reloginRequested;
                using (var mainForm = new FrmMain())
                {
                    Application.Run(mainForm);
                    reloginRequested = mainForm.ReloginRequested;
                }

                if (!reloginRequested)
                {
                    break;
                }
            }
        }
    }
}
