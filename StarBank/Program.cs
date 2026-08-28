using System;
using System.Linq;
using System.Windows.Forms;
using StarBank.Bank_Stuffs;
using StarBank.LotteryDefence;

namespace StarBank
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application. This is the Lottery Defense
        /// recovery tool: the bare exe opens the recovery editor directly. Flags:
        ///   --lottery-2014     the 2014 (4-player) map editor
        ///   --lottery-classic  the classic WinForms hub (fallback if WebView2 fails)
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            try
            {
                Application.SetHighDpiMode(HighDpiMode.SystemAware);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                if(args.Any(a => a.Equals("--lottery-2014", StringComparison.OrdinalIgnoreCase)))
                {
                    RunLotteryDefence2014();
                    return;
                }

                if(args.Any(a => a.Equals("--lottery-classic", StringComparison.OrdinalIgnoreCase)))
                {
                    Application.Run(new RecoveryHubForm());
                    return;
                }

                //Default: the web UI is the primary editor.
                Application.Run(new WebHubForm());
            }
            catch(Exception e)
            {
                MessageBox.Show("Exception occured!\n" + e.Message + "\n" + e.StackTrace);
            }
        }

        private static void RunLotteryDefence2014()
        {
            string bankPath = SldBank.FindMostRecentSavePath();
            if(bankPath == null)
            {
                MessageBox.Show("No 2014 Lottery Defense save (sld.SC2Bank) was found.",
                                "Lottery Defense Recovery", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Bank bank = new BankReader().LoadBankFromPath(new BankInfoCache().GetOrAddBankInfo(bankPath));
            Application.Run(new LotteryDefenceForm(SldBank.FromBank(bank)));
        }
    }
}
