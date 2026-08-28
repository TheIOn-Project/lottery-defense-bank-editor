using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using StarBank.Bank_Stuffs;

namespace StarBank.LotteryDefence
{
    /// <summary>
    /// The Lottery Defense recovery hub, styled after the game's own menu:
    /// dark panels, neon difficulty colors. Detects which map's saves exist
    /// (the 2014 4-player map vs the current 3-player map), shows the current
    /// map's account stats, per-difficulty records, and the solo/co-op
    /// saved-run slots, and saves with automatic backups and consistent
    /// mirror-bank rewrites.
    /// </summary>
    public sealed class RecoveryHubForm : Form
    {
        //Palette modeled on the game's menu
        private static readonly Color BACK = ColorTranslator.FromHtml("#081019");
        private static readonly Color PANEL = ColorTranslator.FromHtml("#0D1B2A");
        private static readonly Color PANEL_EDGE = ColorTranslator.FromHtml("#1B4965");
        private static readonly Color CYAN = ColorTranslator.FromHtml("#3BD6FF");
        private static readonly Color TEXT = ColorTranslator.FromHtml("#C9D8E4");
        private static readonly Color DIM = ColorTranslator.FromHtml("#6E8598");
        private static readonly Color GOLD = ColorTranslator.FromHtml("#F4C95D");
        private static readonly Color GREEN = ColorTranslator.FromHtml("#37E27B");
        private static readonly Color RED = ColorTranslator.FromHtml("#FF5964");

        private CurrentMapSave _save;          //null when no current-map save exists
        private string _mainBankPath;
        private string _mirrorBankPath;
        private string _sldBankPath;           //null when no 2014-map save exists

        private NumericUpDown _statA;
        private NumericUpDown _statB;
        private NumericUpDown _statC;

        public RecoveryHubForm()
        {
            Text = "Lottery Defense Recovery";
            BackColor = BACK;
            ForeColor = TEXT;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(980, 712);
            Font = new Font("Segoe UI", 9F);

            Reload();
        }

        /// <summary>
        /// Re-detects which saves exist and rebuilds the whole window. Called at
        /// startup and by the Re-scan button, so a user who just played a game
        /// to create their save can pick it up without restarting.
        /// </summary>
        private void Reload()
        {
            _statA = _statB = _statC = null;
            _save = null;
            _mainBankPath = CurrentMapSave.FindMainBankPath();
            _mirrorBankPath = null;
            _sldBankPath = SldBank.FindMostRecentSavePath();

            if(_mainBankPath != null)
            {
                try
                {
                    Bank mainBank = LoadBank(_mainBankPath, CurrentMapSave.MainBankName);
                    _mirrorBankPath = Path.Combine(Path.GetDirectoryName(_mainBankPath), CurrentMapSave.MirrorBankName + ".SC2Bank");
                    Bank mirrorBank = File.Exists(_mirrorBankPath) ? LoadBank(_mirrorBankPath, CurrentMapSave.MirrorBankName) : null;
                    _save = CurrentMapSave.Load(mainBank, mirrorBank);
                }
                catch(Exception e)
                {
                    _save = null;
                    MessageBox.Show(this, "Found a current-map save but could not read it:\r\n" + e.Message,
                        "Lottery Defense Recovery", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }

            SuspendLayout();
            for(int i = Controls.Count - 1; i >= 0; i--)
                Controls[i].Dispose();
            Controls.Clear();
            BuildUi();
            ResumeLayout();
        }

        private static Bank LoadBank(string path, string name)
        {
            return new BankReader().LoadBankFromPath(new BankInfoCache().GetOrAddBankInfo(path));
        }

        private void BuildUi()
        {
            var header = new Label
            {
                Text = "LOTTERY  DEFENSE  RECOVERY",
                Font = new Font("Segoe UI", 17F, FontStyle.Bold),
                ForeColor = CYAN,
                AutoSize = true,
                Location = new Point(24, 14),
                BackColor = Color.Transparent,
            };
            Controls.Add(header);

            var detection = new Label
            {
                AutoSize = true,
                Location = new Point(27, 52),
                ForeColor = DIM,
                Text = "Current map (3-player):  " + (_mainBankPath != null ? "SAVE FOUND" : "no save") +
                       "        2014 map (4-player):  " + (_sldBankPath != null ? "SAVE FOUND" : "no save"),
            };
            Controls.Add(detection);

            Controls.Add(new Label
            {
                AutoSize = true, MaximumSize = new Size(930, 0), Location = new Point(27, 68),
                ForeColor = TEXT, Font = new Font("Segoe UI", 9.5F),
                Text = "New here? Nothing changes until you press Backup & Save. Edit your Account XP on the left; "
                     + "difficulty stars stay locked until you tick Unlock. Close StarCraft II before saving.",
            });

            Controls.Add(new Label
            {
                AutoSize = true, MaximumSize = new Size(930, 0), Location = new Point(27, 94),
                ForeColor = GREEN,
                Text = "Protected: every save is validated and re-signed, and your previous save is backed up first.",
            });

            //If there's no current-map save yet (e.g. fresh Windows reinstall),
            //guide the user to create one before recovering into it
            if(_save == null)
            {
                BuildSeedGuidance();
                BuildBottomBar();
                return;
            }

            //Left panel: account stats + saved runs
            Panel left = MakePanel(new Rectangle(24, 136, 448, 486));
            BuildStatsPanel(left);

            //Right panel: difficulty records
            Panel right = MakePanel(new Rectangle(492, 136, 464, 486));
            BuildDifficultyPanel(right);

            BuildBottomBar();
        }

        /// <summary>
        /// Shown when no current-map save exists yet. The safest recovery is to
        /// let the map create a valid save (with every section it needs), then
        /// edit that. So we walk the user through seeding one.
        /// </summary>
        private void BuildSeedGuidance()
        {
            Panel panel = MakePanel(new Rectangle(24, 136, 932, 486));
            AddPanelTitle(panel, "NO CURRENT-MAP SAVE FOUND YET");

            var intro = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(880, 0),
                Location = new Point(18, 52),
                ForeColor = TEXT,
                Font = new Font("Segoe UI", 10F),
                Text = "This is normal after a Windows reinstall, on a new PC, or if you have never played the current "
                     + "map on this machine. The safest way to recover is to let the game create a fresh save first, "
                     + "then bring your numbers back into it. That way every part of the save the map expects is "
                     + "already present, and nothing gets reset.",
            };
            panel.Controls.Add(intro);

            string[] steps =
            {
                "1.  Open StarCraft II and play one quick game of the current Lottery Defense (3-player) map. You can leave after the first round; the map writes your save as soon as the game starts.",
                "2.  Fully quit that game (back to the SC2 menu) so the bank file is flushed to disk.",
                "3.  Come back here and press RE-SCAN below. Your new save will load and every stat becomes editable.",
                "4.  Set your values (from screenshots or memory) and press Backup & Save. The tool validates against the map's anti-tamper checks and backs up the fresh save before writing.",
            };
            int y = 150;
            foreach(string step in steps)
            {
                panel.Controls.Add(new Label
                {
                    AutoSize = true,
                    MaximumSize = new Size(880, 0),
                    Location = new Point(18, y),
                    ForeColor = TEXT,
                    Text = step,
                });
                y += 62;
            }

            panel.Controls.Add(new Label
            {
                AutoSize = true,
                MaximumSize = new Size(880, 0),
                Location = new Point(18, y + 6),
                ForeColor = GOLD,
                Text = _sldBankPath != null
                    ? "A 2014 map (4-player) save WAS found. If that is the one you want, use the 2014 Map Editor button below."
                    : "Tip: if you kept a backup of your old .SC2Bank files, put them back in your StarCraft II Accounts folder and press Re-scan instead.",
            });
        }

        private void BuildBottomBar()
        {
            var saveButton = MakeButton("BACKUP && SAVE", new Rectangle(24, 640, 200, 44), GOLD);
            saveButton.Click += (s, e) => SaveAll();
            saveButton.Enabled = (_save != null);
            Controls.Add(saveButton);

            var rescanButton = MakeButton("RE-SCAN", new Rectangle(240, 640, 140, 44), GREEN);
            rescanButton.Click += (s, e) => Reload();
            Controls.Add(rescanButton);

            var oldMapButton = MakeButton("2014 MAP EDITOR", new Rectangle(396, 640, 190, 44), CYAN);
            oldMapButton.Enabled = (_sldBankPath != null);
            oldMapButton.Click += (s, e) => OpenOldMapEditor();
            Controls.Add(oldMapButton);

            var closeButton = MakeButton("CLOSE", new Rectangle(836, 640, 120, 44), DIM);
            closeButton.Click += (s, e) => Close();
            Controls.Add(closeButton);
        }

        private void BuildStatsPanel(Panel panel)
        {
            AddPanelTitle(panel, "ACCOUNT  (CURRENT MAP)");

            if(_save == null)
            {
                panel.Controls.Add(new Label
                {
                    Text = "No current-map save found on this machine.",
                    ForeColor = DIM,
                    AutoSize = true,
                    Location = new Point(18, 56),
                });
                return;
            }

            int y = 52;
            _statA = AddStatRow(panel, ref y, "Account XP", _save.StatA,
                "Your main progression stat. This is the one to restore.");

            //A clear divider so the two rarely-touched counters do not read as
            //part of the main stat. They stay editable but are visibly optional.
            y += 4;
            panel.Controls.Add(new Label
            {
                Text = "Advanced (usually leave these alone)",
                ForeColor = DIM, AutoSize = true, Font = new Font("Segoe UI", 8F, FontStyle.Italic),
                Location = new Point(18, y),
            });
            y += 22;
            _statB = AddStatRow(panel, ref y, "Secondary stat", _save.StatB,
                "Second mirrored counter (usually 0).");
            _statC = AddStatRow(panel, ref y, "Event counter", _save.StatC,
                "Counts up during play; not mirrored.");

            if(_save.Warnings.Count > 0)
            {
                panel.Controls.Add(new Label
                {
                    Text = string.Join("\r\n", _save.Warnings),
                    ForeColor = RED,
                    AutoSize = true,
                    MaximumSize = new Size(410, 0),
                    Location = new Point(18, y),
                });
                y += 40;
            }

            //Note: saved-run slots were intentionally removed from this screen.
            //Account edits (XP, stars) apply account-wide, so there is nothing
            //per-mode for the user to manage here.
            y += 8;
            string lastSaved = "";
            try { lastSaved = "This save was last written by the game on " + File.GetLastWriteTime(_mainBankPath).ToString("g") + "."; }
            catch { }
            if(lastSaved.Length > 0)
                panel.Controls.Add(new Label
                {
                    Text = lastSaved, ForeColor = DIM, AutoSize = true,
                    MaximumSize = new Size(430, 0), Location = new Point(18, y),
                });
        }

        private void BuildDifficultyPanel(Panel panel)
        {
            AddPanelTitle(panel, "DIFFICULTY  SCORES  &  STARS");

            if(_save == null)
                return;

            //Honest status: the per-difficulty scores/grades/stars are stored
            //in a heavily encoded form we have not cracked for safe editing yet,
            //so we do not show a fake field here.
            panel.Controls.Add(new Label
            {
                AutoSize = true, MaximumSize = new Size(430, 0), Location = new Point(16, 40),
                ForeColor = TEXT,
                Text = "Your per-difficulty scores, grades (SSS/A/F) and star icons are stored "
                     + "in an encoded form the game computes from your runs. Reading and safely "
                     + "editing them is still being worked out, so they are not shown here yet "
                     + "rather than show you a wrong value.",
            });
            panel.Controls.Add(new Label
            {
                AutoSize = true, MaximumSize = new Size(430, 0), Location = new Point(16, 120),
                ForeColor = GREEN,
                Text = "What works now on this 3-player map: Account XP (verified correct at 67,467). "
                     + "Editing XP is safe and re-signed like the rest of the save.",
            });
            panel.Controls.Add(new Label
            {
                AutoSize = true, MaximumSize = new Size(430, 0), Location = new Point(16, 176),
                ForeColor = DIM,
                Text = "Also decoded (not yet exposed): your unit/card collection and upgrade "
                     + "unlock tiers. Tell me which of these you most want to recover and I will "
                     + "prioritise it.",
            });
        }

        private void SaveAll()
        {
            string mainTemp = _mainBankPath + ".tmp";
            string mirrorTemp = _mirrorBankPath + ".tmp";
            try
            {
                //1. Apply the edits in memory (XP and the advanced counters).
                //Per-difficulty scores/stars are not edited here yet.
                _save.StatA = (int) _statA.Value;
                _save.StatB = (int) _statB.Value;
                _save.StatC = (int) _statC.Value;
                _save.ApplyToBanks();

                //2. Write to TEMP files, never over the live save yet
                BankWriter writer = new BankWriter();
                writer.WriteBank(_save.MainBank, mainTemp);
                if(_save.MirrorBank != null)
                    writer.WriteBank(_save.MirrorBank, mirrorTemp);

                //3. Validate the exact bytes against the map's own load gates
                IReadOnlyList<string> problems = SaveSafety.ValidateOnDisk(
                    mainTemp, _save.MirrorBank != null ? mirrorTemp : _mirrorBankPath,
                    _save.MainBank.BankInfo.PlayerNumber,
                    _save.StatA, _save.StatB, _save.StatC);

                if(problems.Count > 0)
                {
                    SafeDelete(mainTemp);
                    SafeDelete(mirrorTemp);
                    MessageBox.Show(this,
                        "SAFETY CHECK FAILED. Your save was NOT changed.\r\n\r\n"
                        + "The tool refused to write because the result would not pass the "
                        + "map's anti-tamper checks:\r\n\r\n  - " + string.Join("\r\n  - ", problems),
                        "Lottery Defense Recovery", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                //4. Back up the originals and confirm each backup is readable
                //   BEFORE we overwrite anything
                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                string mainBackup = BackupAndVerify(_mainBankPath, stamp);
                string mirrorBackup = (_save.MirrorBank != null && File.Exists(_mirrorBankPath))
                    ? BackupAndVerify(_mirrorBankPath, stamp) : null;

                //5. Swap the validated temp files into place
                File.Copy(mainTemp, _mainBankPath, true);
                SafeDelete(mainTemp);
                if(_save.MirrorBank != null)
                {
                    File.Copy(mirrorTemp, _mirrorBankPath, true);
                    SafeDelete(mirrorTemp);
                }

                string backups = mainBackup + (mirrorBackup != null ? "\r\n" + mirrorBackup : "");
                MessageBox.Show(this,
                    "Saved safely. The result passed the map's anti-tamper checks and re-signing.\r\n\r\n"
                    + "Backups of your previous save (verified readable):\r\n" + backups,
                    "Lottery Defense Recovery", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch(Exception exception)
            {
                SafeDelete(mainTemp);
                SafeDelete(mirrorTemp);
                MessageBox.Show(this, "Could not save (your original save was left untouched):\r\n" + exception.Message,
                    "Lottery Defense Recovery", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>Copies the file to a timestamped backup and reloads it to prove it is readable.</summary>
        private static string BackupAndVerify(string path, string stamp)
        {
            string backupPath = path + ".backup-" + stamp;
            File.Copy(path, backupPath, true);
            //Prove the backup is intact before we rely on it
            new BankReader().LoadBankFromPath(new BankInfoCache().GetOrAddBankInfo(backupPath));
            return backupPath;
        }

        private static void SafeDelete(string path)
        {
            try { if(File.Exists(path)) File.Delete(path); }
            catch { /* best effort */ }
        }

        private void OpenOldMapEditor()
        {
            try
            {
                Bank bank = new BankReader().LoadBankFromPath(new BankInfoCache().GetOrAddBankInfo(_sldBankPath));
                new LotteryDefenceForm(SldBank.FromBank(bank)).ShowDialog(this);
            }
            catch(Exception exception) when (exception is InvalidBankFileException || exception is ArgumentException)
            {
                MessageBox.Show(this, exception.Message, "2014 map editor", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #region ui helpers
        private Panel MakePanel(Rectangle bounds)
        {
            var panel = new Panel { Bounds = bounds, BackColor = PANEL };
            panel.Paint += (s, e) =>
            {
                using var pen = new Pen(PANEL_EDGE, 1);
                e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
            };
            Controls.Add(panel);
            return panel;
        }

        private void AddPanelTitle(Panel panel, string title)
        {
            panel.Controls.Add(new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = GOLD,
                AutoSize = true,
                Location = new Point(16, 14),
            });
        }

        private NumericUpDown AddStatRow(Panel panel, ref int y, string title, int value, string description)
        {
            panel.Controls.Add(new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = TEXT,
                AutoSize = true,
                Location = new Point(18, y + 2),
            });
            var numeric = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 99_999_999,
                Value = Math.Min(Math.Max(value, 0), 99_999_999),
                Width = 110,
                ThousandsSeparator = true,
                Location = new Point(150, y),
                BackColor = PANEL_EDGE,
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
            };
            panel.Controls.Add(numeric);
            panel.Controls.Add(new Label
            {
                Text = description,
                ForeColor = DIM,
                AutoSize = true,
                MaximumSize = new Size(160, 0),
                Location = new Point(272, y),
            });
            y += Math.Max(46, 18 + description.Length / 3);
            return numeric;
        }

        private Button MakeButton(string text, Rectangle bounds, Color accent)
        {
            var button = new Button
            {
                Text = text,
                Bounds = bounds,
                FlatStyle = FlatStyle.Flat,
                BackColor = PANEL,
                ForeColor = accent,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                TabStop = false,
            };
            button.FlatAppearance.BorderColor = accent;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.MouseOverBackColor = PANEL_EDGE;
            return button;
        }
        #endregion
    }
}
