using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StarBank.Bank_Stuffs;

namespace StarBank.LotteryDefence
{
    /// <summary>
    /// Simulates every gate the Lottery Defense map applies when it loads a
    /// bank, run against the exact bytes we are about to hand the game, so the
    /// tool can refuse to write anything the map would reject or reset.
    ///
    /// The map's gates, in order:
    ///   1. BankVerify(bank) : SC2's own SHA-1 signature check. This is the
    ///      master gate; a wrong signature makes the map ignore or reset the
    ///      bank. We reproduce it by recomputing the signature over the
    ///      reloaded content and requiring it to equal the stored one.
    ///   2. The stats section must exist with exactly one key whose value
    ///      passes the Starcode checksum and decodes to a consistent blob.
    ///   3. Every value we wrote must carry a valid Starcode checksum.
    ///
    /// A custom map cannot ban a Battle.net account; the worst outcome is a
    /// game-over or the map resetting its own bank to defaults. This validator
    /// plus the guaranteed backups mean neither can cost the user their data.
    /// </summary>
    public static class SaveSafety
    {
        private static readonly BankSignatureGenerator SIGNATURE = new BankSignatureGenerator();

        //Where stat A sits inside each mirror section's decoded blob, matching
        //the layouts CurrentMapSave.ApplyToBanks writes. All must agree with
        //the main stat, or the save is internally inconsistent.
        private static readonly (string section, string key, int aOffset)[] MIRROR_LAYOUTS =
        {
            ("O4V9W3O7N6A1S0", "O4V9W3O7N6A1S0", 4),
            ("B9W2O6C1P0N5S2O7", "B9W2O6C1P0N5S2O7", 12),
            ("U5A1M4J7O2O9C1Q2", "B9W2O6C1P0N5S2O7", 4),
            ("I4N82O9N6B3L2O5X2H5O3", "I4N82O9N6B3L2O5X2H5O3", 0),
        };

        /// <summary>
        /// Reloads the written banks from disk and checks that the game would
        /// accept them and read back exactly the intended stats. Returns an
        /// empty list when the save is safe; otherwise a human-readable reason
        /// per problem. Never throws for validation failures (they become
        /// problem strings).
        /// </summary>
        public static IReadOnlyList<string> ValidateOnDisk(
            string mainPath, string mirrorPath, string playerHandle,
            int expectedStatA, int expectedStatB, int expectedStatC)
        {
            List<string> problems = new List<string>();

            Bank mainBank = SafeLoad(mainPath, CurrentMapSave.MainBankName, playerHandle, problems, required: true);
            Bank mirrorBank = File.Exists(mirrorPath)
                ? SafeLoad(mirrorPath, CurrentMapSave.MirrorBankName, playerHandle, problems, required: false)
                : null;

            if(mainBank == null)
                return problems; //Nothing else can be checked

            //Gate 1: SC2 signature (BankVerify) on every bank the game loads
            VerifySignature(mainBank, "main bank", problems);
            if(mirrorBank != null)
                VerifySignature(mirrorBank, "mirror bank", problems);

            //Gate 2 + 3: structure, checksums, and consistency, via the same
            //decode path the map uses
            CurrentMapSave reloaded;
            try
            {
                reloaded = CurrentMapSave.Load(mainBank, mirrorBank);
            }
            catch(Exception e)
            {
                problems.Add("Reloading the written save failed: " + e.Message);
                return problems;
            }

            foreach(string warning in reloaded.Warnings)
                problems.Add(warning);

            if(reloaded.StatA != expectedStatA)
                problems.Add($"Account stat did not round-trip (wrote {expectedStatA}, read {reloaded.StatA}).");
            if(reloaded.StatB != expectedStatB)
                problems.Add($"Secondary stat did not round-trip (wrote {expectedStatB}, read {reloaded.StatB}).");
            if(reloaded.StatC != expectedStatC)
                problems.Add($"Event counter did not round-trip (wrote {expectedStatC}, read {reloaded.StatC}).");

            if(reloaded.StatA < 0 || reloaded.StatA > CurrentMapSave.MaxStat)
                problems.Add($"Account stat {reloaded.StatA} is outside the safe range 0..{CurrentMapSave.MaxStat}.");

            //Every string value we are responsible for must carry a valid
            //Starcode checksum, or the map would reject that value
            CheckWrittenValueChecksums(mainBank, problems);

            //All four mirror copies of stat A must agree with the main stat
            if(mirrorBank != null)
                CheckMirrorConsistency(mirrorBank, reloaded.KeyD, reloaded.StatA, problems);

            return problems;
        }

        private static void CheckMirrorConsistency(Bank mirrorBank, string keyD, int expectedStatA, List<string> problems)
        {
            foreach(var (sectionName, keyName, aOffset) in MIRROR_LAYOUTS)
            {
                Bank.Section section = mirrorBank.Sections.FirstOrDefault(s => s.Name == sectionName);
                Bank.Key key = section?.Keys.FirstOrDefault(k => k.Name == keyName);
                if(key == null)
                {
                    problems.Add($"Mirror section {sectionName} is missing; the anti-tamper copy is incomplete.");
                    continue;
                }
                if(!Starcode.Validate(key.Value, 4))
                {
                    problems.Add($"Mirror section {sectionName} fails its Starcode checksum.");
                    continue;
                }
                string decoded;
                try
                {
                    decoded = Starcode.Decrypt(Starcode.StripHash(key.Value, 4), keyD);
                }
                catch(ArgumentException)
                {
                    problems.Add($"Mirror section {sectionName} could not be decoded.");
                    continue;
                }
                if(decoded.Length < aOffset + 8 ||
                   !int.TryParse(decoded.Substring(aOffset, 8), out int mirrored) ||
                   mirrored != expectedStatA)
                {
                    problems.Add($"Mirror section {sectionName} disagrees with the main stat ({expectedStatA}).");
                }
            }
        }

        private static Bank SafeLoad(string path, string name, string handle, List<string> problems, bool required)
        {
            try
            {
                return new BankReader().LoadBankFromPath(new BankInfo
                {
                    BankPath = path,
                    Name = name,
                    PlayerNumber = handle,
                    AuthorNumber = new BankPathParser(path).AuthorNumber,
                });
            }
            catch(Exception e)
            {
                if(required)
                    problems.Add($"Could not read back the {name}: {e.Message}");
                return null;
            }
        }

        private static void VerifySignature(Bank bank, string label, List<string> problems)
        {
            string expected = SIGNATURE.ComputeSignature(bank);
            if(!string.Equals(expected, bank.Signature, StringComparison.OrdinalIgnoreCase))
                problems.Add($"The {label} signature would fail SC2's BankVerify check; the game would reject it.");
        }

        private static void CheckWrittenValueChecksums(Bank mainBank, List<string> problems)
        {
            //The stats section value is always Starcode-checksummed by the map
            Bank.Section stats = mainBank.Sections.FirstOrDefault(s => s.Name == CurrentMapSave.StatsSection);
            Bank.Key statsKey = stats?.Keys.FirstOrDefault();
            if(statsKey == null)
                problems.Add("The main stats section is missing; the map would reset the save to defaults.");
            else if(stats.Keys.Count != 1)
                problems.Add("The main stats section must contain exactly one key.");
            else if(!Starcode.Validate(statsKey.Value, 4))
                problems.Add("The main stats value fails its Starcode checksum; the map would reject it.");
        }
    }
}
