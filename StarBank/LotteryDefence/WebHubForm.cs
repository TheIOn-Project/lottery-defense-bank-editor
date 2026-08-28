using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using StarBank.Bank_Stuffs;

namespace StarBank.LotteryDefence
{
    /// <summary>
    /// Hosts the HTML bank-editor UI (LotteryDefence/webui) in WebView2 and
    /// bridges it to the tested .NET engine: bank discovery, decode, and the
    /// validated backup-and-save path. The web page never touches files
    /// itself; every write goes through the same anti-tamper safety gates as
    /// the classic UI.
    /// </summary>
    public sealed class WebHubForm : Form
    {
        private readonly WebView2 _web = new WebView2 { Dock = DockStyle.Fill };

        private CurrentMapSave _save3;
        private string _mainPath;
        private string _mirrorPath;
        private ScoreBank _scores;
        private string _scorePath;
        private GemBank _gems;
        private JewelBank _jewels;
        private MasterRuneBank _masterRunes;
        private AchievementBank _achievements;
        private SldBank _sld;
        private string _sldPath;
        private SldRuneBank _runes;

        public WebHubForm()
        {
            Text = "Lottery Defense Bank Editor";
            BackColor = ColorTranslator.FromHtml("#06111a");
            ClientSize = new Size(1180, 780);
            MinimumSize = new Size(900, 600);
            StartPosition = FormStartPosition.CenterScreen;
            Controls.Add(_web);
            Load += async (s, e) =>
            {
                try
                {
                    var environment = await CoreWebView2Environment.CreateAsync(null,
                        Path.Combine(Path.GetTempPath(), "StarBankWebView2"));
                    await _web.EnsureCoreWebView2Async(environment);
                    string webuiDir = Path.Combine(AppContext.BaseDirectory, "LotteryDefence", "webui");
                    _web.CoreWebView2.SetVirtualHostNameToFolderMapping(
                        "starbank.local", webuiDir, CoreWebView2HostResourceAccessKind.Allow);
                    _web.CoreWebView2.WebMessageReceived += OnWebMessage;
                    _web.CoreWebView2.Navigate("https://starbank.local/index.html");
                }
                catch(Exception exception)
                {
                    MessageBox.Show(this,
                        "Could not start the embedded browser (WebView2):\r\n" + exception.Message
                        + "\r\n\r\nFalling back to the classic window.",
                        "Lottery Defense Bank Editor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    new RecoveryHubForm().Show(this);
                }
            };
        }

        private void OnWebMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                using JsonDocument doc = JsonDocument.Parse(e.TryGetWebMessageAsString());
                string type = doc.RootElement.GetProperty("type").GetString();
                switch(type)
                {
                    case "ready":
                    case "rescan":
                        LoadBanks();
                        PostInit();
                        break;
                    case "save3p":
                        Save3P(doc.RootElement);
                        break;
                    case "save4p":
                        Save4P(doc.RootElement);
                        break;
                    case "openUrl":
                        OpenExternalUrl(doc.RootElement);
                        break;
                }
            }
            catch(Exception exception)
            {
                PostResult(false, "Internal error: " + exception.Message);
            }
        }

        //Opens a vetted external link (the Buy Me a Coffee page) in the system
        //browser. Only https buymeacoffee.com URLs are allowed, so a stray
        //message cannot make the app launch anything else.
        private void OpenExternalUrl(JsonElement msg)
        {
            if(!msg.TryGetProperty("url", out JsonElement urlEl) || urlEl.ValueKind != JsonValueKind.String)
                return;
            string url = urlEl.GetString();
            if(!Uri.TryCreate(url, UriKind.Absolute, out Uri uri))
                return;
            bool ok = uri.Scheme == Uri.UriSchemeHttps
                      && (uri.Host == "buymeacoffee.com" || uri.Host == "www.buymeacoffee.com");
            if(!ok)
                return;
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
            }
            catch { /* opening the browser is best-effort */ }
        }

        private void LoadBanks()
        {
            _save3 = null; _sld = null; _runes = SldRuneBank.FromBank(null);

            _mainPath = CurrentMapSave.FindMainBankPath();
            _scores = null;
            if(_mainPath != null)
            {
                Bank main = ReadBank(_mainPath);
                _mirrorPath = Path.Combine(Path.GetDirectoryName(_mainPath), CurrentMapSave.MirrorBankName + ".SC2Bank");
                Bank mirror = File.Exists(_mirrorPath) ? ReadBank(_mirrorPath) : null;
                _save3 = CurrentMapSave.Load(main, mirror);
                _jewels = JewelBank.FromBank(main);
                _masterRunes = MasterRuneBank.FromBank(main);

                _scorePath = Path.Combine(Path.GetDirectoryName(_mainPath), ScoreBank.BankName + ".SC2Bank");
                if(File.Exists(_scorePath))
                {
                    try { _scores = ScoreBank.FromBank(ReadBank(_scorePath)); }
                    catch { /* scores stay unavailable */ }
                }

                _achievements = null;
                string achievementPath = Path.Combine(Path.GetDirectoryName(_mainPath), AchievementBank.BankName + ".SC2Bank");
                if(File.Exists(achievementPath))
                {
                    try { _achievements = AchievementBank.FromBank(ReadBank(achievementPath)); }
                    catch { /* stars stay unavailable */ }
                }

                _gems = null;
                string gemPath = Path.Combine(Path.GetDirectoryName(_mainPath), GemBank.BankName + ".SC2Bank");
                if(File.Exists(gemPath))
                {
                    try { _gems = GemBank.FromBank(ReadBank(gemPath)); }
                    catch { /* gem ownership stays unavailable */ }
                }
            }

            _sldPath = SldBank.FindMostRecentSavePath();
            if(_sldPath != null)
            {
                _sld = SldBank.FromBank(ReadBank(_sldPath));
                string runePath = Path.Combine(Path.GetDirectoryName(_sldPath), SldRuneBank.BankName + ".SC2Bank");
                if(File.Exists(runePath))
                {
                    try { _runes = SldRuneBank.FromBank(ReadBank(runePath)); }
                    catch { /* leave empty */ }
                }
            }
        }

        private static Bank ReadBank(string path)
        {
            return new BankReader().LoadBankFromPath(new BankInfoCache().GetOrAddBankInfo(path));
        }

        private void PostInit()
        {
            var payload = new
            {
                type = "init",
                threePlayer = _save3 == null ? new { found = false } as object : new
                {
                    found = true,
                    path = _mainPath,
                    handle = _save3.MainBank.BankInfo.PlayerNumber,
                    name = _save3.MainBank.BankInfo.PlayerNumber,
                    xp = _save3.StatA,
                    statB = _save3.StatB,
                    statC = _save3.StatC,
                    prestigeTier = 0,
                    warnings = _save3.Warnings.ToArray(),
                    scoresFound = _scores != null,
                    totalScore = _scores?.TotalScore() ?? 0,
                    stars = (_achievements != null && _achievements.Found) ? _achievements.TotalStars() : -1,
                    achievementsEarned = (_achievements != null && _achievements.Found) ? _achievements.EarnedCount : 0,
                    collection = new
                    {
                        found = _save3.CollectionFound,
                        gems = _save3.Gems,
                        equips = _save3.EquippedItems,
                        owned = _save3.OwnedItems,
                    },
                    combatGems = new
                    {
                        equips = _save3.GemEquips,
                        unlocked = _save3.GemSlotUnlocked,
                        ownedFound = _gems != null && _gems.Found,
                        owned = _gems != null ? _gems.OwnedIds : System.Array.Empty<int>(),
                        catalog = GemCatalog.All.Select(g => new { id = g.Id, name = g.Name, effect = g.Effect }).ToArray(),
                    },
                    jewels = new
                    {
                        found = _jewels != null && _jewels.Found,
                        statNames = JewelBank.StatNames,
                        statMultipliers = JewelBank.StatMultipliers,
                        maxStatRoll = JewelBank.MaxStatRoll,
                        maxEffectRoll = JewelBank.MaxEffectRoll,
                        maxEnhance = JewelBank.MaxEnhance,
                        shapeNames = JewelBank.ShapeNames,
                        colorNames = JewelBank.ColorNames,
                        namedJewels = JewelBank.NamedJewels.Select(n => new { id = n.Id, name = n.Name }).ToArray(),
                        signatureEffects = JewelBank.SignatureEffects.Select(t => new { id = t.Id, desc = t.Desc }).ToArray(),
                        slots = (_jewels?.Slots ?? new JewelBank.Jewel[0]).Select(j => new
                        {
                            grade = j.Grade, type = j.Type, effectRoll = j.EffectRoll,
                            stats = j.Stats, name = j.DisplayName, effect = j.SignatureEffect, empty = j.IsEmpty,
                        }).ToArray(),
                    },
                    masterRunes = new
                    {
                        found = _masterRunes != null && _masterRunes.Found,
                        statNames = MasterRuneBank.StatNames,
                        statMax = MasterRuneBank.StatMax,
                        maxEnhance = MasterRuneBank.MaxEnhance,
                        modifiers = MasterRuneBank.Modifiers.Select(m => new { id = m.Id, desc = m.Desc }).ToArray(),
                        slots = (_masterRunes?.Slots ?? new MasterRuneBank.Rune[0])
                            .Select(r => new { slot = r.Slot, unlocked = r.Unlocked, modifier = r.Modifier, stats = r.Stats, enhance = r.Enhance }).ToArray(),
                    },
                    difficulties = Enumerable.Range(0, CurrentMapSave.DifficultyCount)
                        .Select(i => new
                        {
                            name = CurrentMapSave.DifficultyNames[i],
                            tier = _save3.DifficultyRecords[i],
                            score = _scores != null ? _scores.Scores[i] : -1,
                            stars = (_achievements != null && _achievements.Found)
                                ? _achievements.DifficultyStars(i) : null,
                            starValues = Enumerable.Range(0, AchievementBank.GroupCount)
                                .Select(g => Enumerable.Range(0, AchievementBank.StarsPerGroup).Select(s => AchievementBank.StarValue(i, g, s)).ToArray())
                                .ToArray(),
                        })
                        .ToArray(),
                },
                fourPlayer = _sld == null ? new { found = false } as object : new
                {
                    found = true,
                    path = _sldPath,
                    handle = _sld.Bank.BankInfo.PlayerNumber,
                    xp = _sld.AccountXp,
                    tp = _sld.TimesPlayed,
                    cl = _sld.GamesCleared,
                    tr = _sld.RoundsSurvived,
                    ts = _sld.SavedScore,
                    runes = _runes.Values,
                    ranks = LotteryRanks.Ladder.Select(r => new { minXp = r.MinXp, name = r.Name }).ToArray(),
                },
            };
            _web.CoreWebView2.PostWebMessageAsString(JsonSerializer.Serialize(payload));
        }

        private void PostResult(bool ok, string message)
        {
            _web.CoreWebView2.PostWebMessageAsString(
                JsonSerializer.Serialize(new { type = "saveResult", ok, message }));
        }

        private void Save3P(JsonElement msg)
        {
            if(_save3 == null) { PostResult(false, "No 3-player save loaded."); return; }

            string mainTemp = _mainPath + ".tmp";
            string mirrorTemp = _mirrorPath + ".tmp";
            try
            {
                _save3.StatA = msg.GetProperty("xp").GetInt32();
                _save3.StatB = msg.GetProperty("statB").GetInt32();
                _save3.StatC = msg.GetProperty("statC").GetInt32();

                //Collection edits (equips, ownership, gems) live in the same
                //main bank; only rewrite when something actually changed so
                //untouched sections keep their exact bytes
                if(msg.TryGetProperty("collection", out JsonElement col)
                   && col.ValueKind == JsonValueKind.Object && _save3.CollectionFound)
                {
                    bool changed = false;
                    JsonElement equips = col.GetProperty("equips");
                    for(int slot = 0; slot < CurrentMapSave.EquipSections.Length; slot++)
                    {
                        int wanted = Math.Max(0, Math.Min(99, equips[slot].GetInt32()));
                        if(wanted != Math.Max(0, _save3.EquippedItems[slot])) { _save3.EquippedItems[slot] = wanted; changed = true; }
                    }
                    JsonElement owned = col.GetProperty("owned");
                    for(int i = 0; i < CurrentMapSave.CollectionSlots; i++)
                    {
                        bool wanted = owned[i].GetBoolean();
                        if(wanted != _save3.OwnedItems[i]) { _save3.OwnedItems[i] = wanted; changed = true; }
                    }
                    int wantedGems = Math.Max(0, col.GetProperty("gems").GetInt32());
                    if(wantedGems != _save3.Gems) { _save3.Gems = wantedGems; changed = true; }
                    if(changed)
                        _save3.ApplyCollection();
                }

                //Combat-gem equips (plain ints; only unlocked slots)
                if(msg.TryGetProperty("gemEquips", out JsonElement gemEquips)
                   && gemEquips.ValueKind == JsonValueKind.Array)
                {
                    bool changed = false;
                    for(int slot = 0; slot < CurrentMapSave.GemSlots.Length && slot < gemEquips.GetArrayLength(); slot++)
                    {
                        if(!_save3.GemSlotUnlocked[slot])
                            continue;
                        int wanted = Math.Max(0, gemEquips[slot].GetInt32());
                        if(wanted != _save3.GemEquips[slot]) { _save3.GemEquips[slot] = wanted; changed = true; }
                    }
                    if(changed)
                        _save3.ApplyGemEquips();
                }

                //Jewel inventory (T6 in the same main bank; standard checksum)
                if(_jewels != null && msg.TryGetProperty("jewels", out JsonElement jewelsJson)
                   && jewelsJson.ValueKind == JsonValueKind.Array)
                {
                    bool changed = false;
                    for(int i = 0; i < JewelBank.SlotCount && i < jewelsJson.GetArrayLength(); i++)
                    {
                        JsonElement r = jewelsJson[i];
                        JewelBank.Jewel slot = _jewels.Slots[i];
                        int grade = r.GetProperty("grade").GetInt32();
                        int type = r.GetProperty("type").GetInt32();
                        int effectRoll = r.GetProperty("effectRoll").GetInt32();
                        int[] stats = r.GetProperty("stats").EnumerateArray().Select(e => e.GetInt32()).ToArray();
                        if(grade != slot.Grade || type != slot.Type || effectRoll != slot.EffectRoll
                           || !stats.SequenceEqual(slot.Stats))
                        {
                            slot.Grade = grade; slot.Type = type; slot.EffectRoll = effectRoll;
                            for(int k = 0; k < 9 && k < stats.Length; k++) slot.Stats[k] = stats[k];
                            changed = true;
                        }
                    }
                    if(changed)
                        _jewels.ApplyToBank();
                }

                //Master / Ultimate Runes (V9E2K1N5J8W3S1 in the same main bank; standard checksum)
                if(_masterRunes != null && _masterRunes.Found
                   && msg.TryGetProperty("masterRunes", out JsonElement mrJson)
                   && mrJson.ValueKind == JsonValueKind.Array)
                {
                    bool changed = false;
                    for(int i = 0; i < MasterRuneBank.SlotCount && i < mrJson.GetArrayLength(); i++)
                    {
                        MasterRuneBank.Rune r = _masterRunes.Slots[i];
                        if(!r.Unlocked)
                            continue;   //never edit a locked slot
                        JsonElement e = mrJson[i];
                        int modifier = e.GetProperty("modifier").GetInt32();
                        int enhance = e.GetProperty("enhance").GetInt32();
                        int[] stats = e.GetProperty("stats").EnumerateArray().Select(x => x.GetInt32()).ToArray();
                        if(modifier != r.Modifier || enhance != r.Enhance || !stats.SequenceEqual(r.Stats))
                        {
                            r.Modifier = modifier; r.Enhance = enhance;
                            for(int k = 0; k < 8 && k < stats.Length; k++) r.Stats[k] = stats[k];
                            changed = true;
                        }
                    }
                    if(changed)
                        _masterRunes.ApplyToBank();
                }

                //Difficulty tiers (0-7): only rewrite the ones that changed, so
                //untouched records keep their exact bytes
                if(msg.TryGetProperty("tiers", out JsonElement tiers) && tiers.GetArrayLength() == CurrentMapSave.DifficultyCount)
                {
                    for(int i = 0; i < CurrentMapSave.DifficultyCount; i++)
                    {
                        int wanted = Math.Max(0, Math.Min(7, tiers[i].GetInt32()));
                        int current = Math.Max(0, _save3.DifficultyRecords[i]);
                        if(wanted != current)
                            _save3.SetDifficultyRecord(i, wanted);
                    }
                }

                _save3.ApplyToBanks();

                BankWriter writer = new BankWriter();
                writer.WriteBank(_save3.MainBank, mainTemp);
                if(_save3.MirrorBank != null)
                    writer.WriteBank(_save3.MirrorBank, mirrorTemp);

                IReadOnlyList<string> problems = SaveSafety.ValidateOnDisk(
                    mainTemp, _save3.MirrorBank != null ? mirrorTemp : _mirrorPath,
                    _save3.MainBank.BankInfo.PlayerNumber,
                    _save3.StatA, _save3.StatB, _save3.StatC);
                if(problems.Count > 0)
                {
                    TryDelete(mainTemp); TryDelete(mirrorTemp);
                    PostResult(false, "SAFETY CHECK FAILED, nothing was written: " + string.Join(" | ", problems));
                    return;
                }

                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                File.Copy(_mainPath, _mainPath + ".backup-" + stamp, true);
                if(_save3.MirrorBank != null && File.Exists(_mirrorPath))
                    File.Copy(_mirrorPath, _mirrorPath + ".backup-" + stamp, true);

                File.Copy(mainTemp, _mainPath, true); TryDelete(mainTemp);
                if(_save3.MirrorBank != null) { File.Copy(mirrorTemp, _mirrorPath, true); TryDelete(mirrorTemp); }

                //Per-difficulty best scores live in their own bank; write only
                //changed slots, with its own backup and re-read verification
                if(_scores != null && msg.TryGetProperty("scores", out JsonElement scoresJson)
                   && scoresJson.GetArrayLength() == CurrentMapSave.DifficultyCount)
                {
                    bool scoresChanged = false;
                    for(int i = 0; i < CurrentMapSave.DifficultyCount; i++)
                    {
                        int wanted = Math.Max(0, scoresJson[i].GetInt32());
                        int current = Math.Max(0, _scores.Scores[i]);
                        if(wanted != current) { _scores.SetScore(i, wanted); scoresChanged = true; }
                    }
                    if(scoresChanged)
                    {
                        File.Copy(_scorePath, _scorePath + ".backup-" + stamp, true);
                        new BankWriter().WriteBank(_scores.Bank, _scorePath);
                        ScoreBank reread = ScoreBank.FromBank(ReadBank(_scorePath));
                        for(int i = 0; i < CurrentMapSave.DifficultyCount; i++)
                        {
                            if(Math.Max(0, reread.Scores[i]) != Math.Max(0, _scores.Scores[i]))
                            {
                                PostResult(false, "Score bank round-trip failed; restore *.backup-" + stamp);
                                return;
                            }
                        }
                    }
                }

                //Per-difficulty star edits (or a full achievement wipe) live in the
                //achievement bank. A wipe zeroes every bit and takes precedence over
                //individual star edits; both use the same backup/write/re-read path.
                if(_achievements != null && _achievements.Found)
                {
                    bool starsChanged = false;
                    bool wipe = msg.TryGetProperty("wipeAchievements", out JsonElement wipeEl)
                                && wipeEl.ValueKind == JsonValueKind.True;
                    if(wipe)
                    {
                        starsChanged = _achievements.WipeAllAchievements();
                    }
                    else if(msg.TryGetProperty("starGroups", out JsonElement starsJson)
                            && starsJson.GetArrayLength() == CurrentMapSave.DifficultyCount)
                    {
                        for(int i = 0; i < CurrentMapSave.DifficultyCount; i++)
                        {
                            int[] current = _achievements.DifficultyStars(i);
                            for(int group = 0; group < 3; group++)
                            {
                                int wanted = Math.Max(0, Math.Min(AchievementBank.StarsPerGroup, starsJson[i][group].GetInt32()));
                                if(wanted != current[group])
                                {
                                    _achievements.SetDifficultyStars(i, group, wanted);
                                    starsChanged = true;
                                }
                            }
                        }
                    }
                    if(starsChanged)
                    {
                        string achievementPath = Path.Combine(Path.GetDirectoryName(_mainPath), AchievementBank.BankName + ".SC2Bank");
                        File.Copy(achievementPath, achievementPath + ".backup-" + stamp, true);
                        new BankWriter().WriteBank(_achievements.Bank, achievementPath);
                        AchievementBank reread = AchievementBank.FromBank(ReadBank(achievementPath));
                        if(reread.Bits != _achievements.Bits)
                        {
                            PostResult(false, "Achievement bank round-trip failed; restore *.backup-" + stamp);
                            return;
                        }
                    }
                }

                //Combat-gem OWNERSHIP lives in its own bank (11lIIIllIIllI). We write
                //it as the game's plain 0/1 legacy-import format (no checksum to forge);
                //the SC2 signature is the master gate and the game re-encrypts on its
                //own next save. Same backup / write / re-read / verify discipline.
                if(_gems != null && _gems.Found
                   && msg.TryGetProperty("gemOwned", out JsonElement gemOwnedJson)
                   && gemOwnedJson.ValueKind == JsonValueKind.Array)
                {
                    var wantedOwned = new HashSet<int>(
                        gemOwnedJson.EnumerateArray().Select(e => e.GetInt32()));
                    var currentOwned = new HashSet<int>(_gems.OwnedIds);
                    if(!wantedOwned.SetEquals(currentOwned))
                    {
                        for(int id = 1; id <= GemBank.GemIdMax; id++)
                            _gems.SetOwned(id, wantedOwned.Contains(id));
                        _gems.ApplyToBank();

                        string gemPath = Path.Combine(Path.GetDirectoryName(_mainPath), GemBank.BankName + ".SC2Bank");
                        File.Copy(gemPath, gemPath + ".backup-" + stamp, true);
                        new BankWriter().WriteBank(_gems.Bank, gemPath);
                        GemBank reread = GemBank.FromBank(ReadBank(gemPath));
                        if(!new HashSet<int>(reread.OwnedIds).SetEquals(wantedOwned))
                        {
                            PostResult(false, "Gem ownership round-trip failed; restore *.backup-" + stamp);
                            return;
                        }
                    }
                }

                PostResult(true, "Saved. Passed anti-tamper validation; backups written (*.backup-" + stamp + ").");
                LoadBanks(); PostInit();
            }
            catch(Exception exception)
            {
                TryDelete(mainTemp); TryDelete(mirrorTemp);
                PostResult(false, "Save failed, original untouched: " + exception.Message);
            }
        }

        private void Save4P(JsonElement msg)
        {
            if(_sld == null) { PostResult(false, "No 4-player (2014) save loaded."); return; }
            try
            {
                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                File.Copy(_sldPath, _sldPath + ".backup-" + stamp, true);

                _sld.AccountXp = msg.GetProperty("xp").GetInt32();
                _sld.TimesPlayed = msg.GetProperty("tp").GetInt32();
                _sld.GamesCleared = msg.GetProperty("cl").GetInt32();
                _sld.RoundsSurvived = msg.GetProperty("tr").GetInt32();
                _sld.SavedScore = msg.GetProperty("ts").GetInt32();
                _sld.ApplyToBank();
                new BankWriter().WriteBank(_sld.Bank, _sldPath);

                //Verify by re-reading
                SldBank reread = SldBank.FromBank(ReadBank(_sldPath));
                if(reread.AccountXp != _sld.AccountXp)
                {
                    PostResult(false, "Round-trip check failed; restore the backup (*.backup-" + stamp + ").");
                    return;
                }

                PostResult(true, "Saved and re-signed. New rank: " + LotteryRanks.RankFor(_sld.AccountXp).Name
                                 + ". Backup: *.backup-" + stamp);
                LoadBanks(); PostInit();
            }
            catch(Exception exception)
            {
                PostResult(false, "Save failed: " + exception.Message);
            }
        }

        private static void TryDelete(string path)
        {
            try { if(File.Exists(path)) File.Delete(path); } catch { }
        }
    }
}
