using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using StarBank.Bank_Stuffs;

namespace StarBank.LotteryDefence
{
    /// <summary>
    /// Game-styled editor for the 2014 Lottery Defense "sld" save. Shows the
    /// current stats with real names, edits each on a slider, previews the
    /// league rank live as XP changes, displays any saved runes, and saves
    /// safely (timestamped backup, then re-sign).
    /// </summary>
    public sealed class LotteryDefenceForm : Form
    {
        private readonly SldBank _sld;
        private readonly SldRuneBank _runes;

        private NumericUpDown _xp;
        private TrackBar _rankSlider;
        private Label _rankDisplay;
        private Label _rankSub;
        private bool _syncing;

        private NumericUpDown _cleared;
        private NumericUpDown _played;
        private NumericUpDown _rounds;
        private NumericUpDown _score;

        public LotteryDefenceForm(SldBank sld)
        {
            _sld = sld;
            _runes = LoadRunes(sld.Bank.BankInfo.BankPath);

            Text = "Lottery Defense Recovery  -  2014 Map";
            BackColor = LotteryTheme.Back;
            ForeColor = LotteryTheme.Text;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(760, 640);
            Font = new Font("Segoe UI", 9F);

            BuildUi();
            UpdateRankPreview();
        }

        private static SldRuneBank LoadRunes(string sldPath)
        {
            try
            {
                string runePath = Path.Combine(Path.GetDirectoryName(sldPath), SldRuneBank.BankName + ".SC2Bank");
                if(!File.Exists(runePath))
                    return SldRuneBank.FromBank(null);
                Bank runeBank = new BankReader().LoadBankFromPath(new BankInfoCache().GetOrAddBankInfo(runePath));
                return SldRuneBank.FromBank(runeBank);
            }
            catch
            {
                return SldRuneBank.FromBank(null);
            }
        }

        private void BuildUi()
        {
            Controls.Add(new Label
            {
                Text = "LOTTERY  DEFENSE  RECOVERY  (2014 MAP)",
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = LotteryTheme.Cyan,
                AutoSize = true,
                Location = new Point(20, 12),
                BackColor = Color.Transparent,
            });
            Controls.Add(new Label
            {
                Text = "Handle: " + _sld.Bank.BankInfo.PlayerNumber + "     File: " + _sld.Bank.BankInfo.BankPath,
                AutoSize = true,
                MaximumSize = new Size(720, 0),
                Location = new Point(22, 46),
                ForeColor = LotteryTheme.Dim,
            });

            //Rank banner
            Panel rankPanel = LotteryTheme.MakePanel(new Rectangle(20, 74, 720, 92));
            Controls.Add(rankPanel);
            rankPanel.Controls.Add(new Label
            {
                Text = "CURRENT RANK", AutoSize = true, Location = new Point(16, 12),
                ForeColor = LotteryTheme.Gold, Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            });
            _rankDisplay = new Label
            {
                AutoSize = true, Location = new Point(14, 30),
                ForeColor = LotteryTheme.Cyan, Font = new Font("Segoe UI", 20F, FontStyle.Bold),
            };
            rankPanel.Controls.Add(_rankDisplay);
            _rankSub = new Label
            {
                AutoSize = true, Location = new Point(18, 68), ForeColor = LotteryTheme.Dim,
            };
            rankPanel.Controls.Add(_rankSub);

            //Stats panel
            Panel stats = LotteryTheme.MakePanel(new Rectangle(20, 178, 720, 300));
            Controls.Add(stats);
            stats.Controls.Add(LotteryTheme.MakeTitle("STATS", new Point(16, 12)));

            int y = 46;
            _xp = BuildXpRow(stats, ref y);
            _cleared = BuildStatRow(stats, ref y, "Games Cleared", _sld.GamesCleared, 200,
                "Games completed alive. Achievements at 30 and 100.");
            _played = BuildStatRow(stats, ref y, "Times Played", _sld.TimesPlayed, 1000,
                "Games started. Profile stat only.");
            _rounds = BuildStatRow(stats, ref y, "Rounds Survived", _sld.RoundsSurvived, 10000,
                "Total rounds survived. Achievements 500 / 1000 / 3000 / 5000.");
            _score = BuildStatRow(stats, ref y, "Saved Score", _sld.SavedScore, 100000,
                "Score the map stored for records.");

            //Runes panel (read-only for now)
            Panel runePanel = LotteryTheme.MakePanel(new Rectangle(20, 490, 720, 80));
            Controls.Add(runePanel);
            runePanel.Controls.Add(LotteryTheme.MakeTitle("RUNES", new Point(16, 10)));
            runePanel.Controls.Add(new Label
            {
                AutoSize = true, MaximumSize = new Size(690, 0), Location = new Point(18, 36),
                ForeColor = _runes.HasRunes ? LotteryTheme.Text : LotteryTheme.Dim,
                Text = _runes.HasRunes
                    ? string.Join("    ", _runes.Values.Select(kv => kv.Key + ": " + kv.Value))
                    : "No runes saved in sldrune.SC2Bank. (Rune reading is supported; safe editing is coming once the rune guard is wired in.)",
            });

            //Buttons
            var save = LotteryTheme.MakeButton("BACKUP && SAVE", new Rectangle(20, 584, 200, 40), LotteryTheme.Gold);
            save.Click += (s, e) => SaveClicked();
            Controls.Add(save);

            var close = LotteryTheme.MakeButton("CLOSE", new Rectangle(620, 584, 120, 40), LotteryTheme.Dim);
            close.Click += (s, e) => Close();
            Controls.Add(close);
        }

        private NumericUpDown BuildXpRow(Panel panel, ref int y)
        {
            panel.Controls.Add(new Label
            {
                Text = "Account XP", Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = LotteryTheme.Text, AutoSize = true, Location = new Point(18, y + 2),
            });

            var numeric = MakeNumeric(new Point(150, y), 0, 9_999_999, _sld.AccountXp);
            panel.Controls.Add(numeric);

            //A slider across the rank tiers: dragging jumps XP to each rank's
            //floor, which is exactly "what rank will I be" made tangible.
            _rankSlider = new TrackBar
            {
                Minimum = 0,
                Maximum = LotteryRanks.Ladder.Count - 1,
                TickStyle = TickStyle.None,
                Width = 400,
                Location = new Point(280, y - 4),
                BackColor = LotteryTheme.Panel,
            };
            panel.Controls.Add(_rankSlider);

            numeric.ValueChanged += (s, e) =>
            {
                if(_syncing) return;
                _syncing = true;
                _rankSlider.Value = RankIndexFor((int) numeric.Value);
                _syncing = false;
                UpdateRankPreview();
            };
            _rankSlider.ValueChanged += (s, e) =>
            {
                if(_syncing) return;
                _syncing = true;
                numeric.Value = LotteryRanks.Ladder[_rankSlider.Value].MinXp;
                _syncing = false;
                UpdateRankPreview();
            };

            panel.Controls.Add(new Label
            {
                Text = "Type an exact XP, or drag the slider to jump between ranks.",
                ForeColor = LotteryTheme.Dim, AutoSize = true, Location = new Point(150, y + 30),
            });

            y += 62;
            return numeric;
        }

        private NumericUpDown BuildStatRow(Panel panel, ref int y, string title, int value, int sliderMax, string description)
        {
            panel.Controls.Add(new Label
            {
                Text = title, Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = LotteryTheme.Text, AutoSize = true, Location = new Point(18, y + 2),
            });

            var numeric = MakeNumeric(new Point(150, y), 0, 9_999_999, value);
            panel.Controls.Add(numeric);

            var slider = new TrackBar
            {
                Minimum = 0,
                Maximum = sliderMax,
                TickStyle = TickStyle.None,
                Width = 400,
                Location = new Point(280, y - 4),
                BackColor = LotteryTheme.Panel,
                Value = Math.Min(value, sliderMax),
            };
            panel.Controls.Add(slider);

            bool syncing = false;
            numeric.ValueChanged += (s, e) =>
            {
                if(syncing) return;
                syncing = true;
                slider.Value = (int) Math.Min(numeric.Value, sliderMax);
                syncing = false;
            };
            slider.ValueChanged += (s, e) =>
            {
                if(syncing) return;
                syncing = true;
                numeric.Value = slider.Value;
                syncing = false;
            };

            panel.Controls.Add(new Label
            {
                Text = description, ForeColor = LotteryTheme.Dim, AutoSize = true,
                MaximumSize = new Size(560, 0), Location = new Point(150, y + 30),
            });

            y += 50;
            return numeric;
        }

        private static NumericUpDown MakeNumeric(Point location, int min, int max, int value)
        {
            return new NumericUpDown
            {
                Minimum = min,
                Maximum = max,
                Value = Math.Min(Math.Max(value, min), max),
                Width = 116,
                ThousandsSeparator = true,
                Location = location,
                BackColor = LotteryTheme.PanelEdge,
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
            };
        }

        private static int RankIndexFor(int xp)
        {
            int index = 0;
            for(int i = 0; i < LotteryRanks.Ladder.Count; i++)
            {
                if(xp >= LotteryRanks.Ladder[i].MinXp)
                    index = i;
                else
                    break;
            }
            return index;
        }

        private void UpdateRankPreview()
        {
            int xp = (int) _xp.Value;
            LotteryRanks.Rank rank = LotteryRanks.RankFor(xp);
            _rankDisplay.Text = rank.Name;
            LotteryRanks.Rank? next = LotteryRanks.NextRankAfter(xp);
            _rankSub.Text = next == null
                ? "Max rank."
                : $"{next.Value.MinXp - xp:N0} XP to {next.Value.Name}  (next tier at {next.Value.MinXp:N0} XP)";
        }

        private void SaveClicked()
        {
            try
            {
                string bankPath = _sld.Bank.BankInfo.BankPath;
                string backupPath = bankPath + ".backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                File.Copy(bankPath, backupPath, true);

                _sld.AccountXp = (int) _xp.Value;
                _sld.GamesCleared = (int) _cleared.Value;
                _sld.TimesPlayed = (int) _played.Value;
                _sld.RoundsSurvived = (int) _rounds.Value;
                _sld.SavedScore = (int) _score.Value;
                _sld.ApplyToBank();

                new BankWriter().WriteBank(_sld.Bank, bankPath);

                MessageBox.Show(this,
                    "Saved and re-signed.\r\n\r\nNew rank: " + LotteryRanks.RankFor(_sld.AccountXp).Name
                    + "\r\nBackup: " + backupPath,
                    "Lottery Defense Recovery", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch(Exception exception)
            {
                MessageBox.Show(this, "Could not save (your original save was left untouched):\r\n" + exception.Message,
                    "Lottery Defense Recovery", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
