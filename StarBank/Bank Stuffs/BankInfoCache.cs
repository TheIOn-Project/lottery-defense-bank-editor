using System.Collections.Generic;
using System.IO;

namespace StarBank.Bank_Stuffs
{
    /// <summary>
    /// Builds BankInfo records from file paths and remembers the newest file
    /// seen for each (player, bank name) pair, since stale copies of the same
    /// bank can linger in other author folders.
    /// </summary>
    public class BankInfoCache
    {
        //player handle -> (lowercased bank name -> newest BankInfo)
        private readonly Dictionary<string, Dictionary<string, BankInfo>> _byPlayer =
            new Dictionary<string, Dictionary<string, BankInfo>>();

        public BankInfo GetOrAddBankInfo(string bankPath)
        {
            BankPathParser parsed = new BankPathParser(bankPath);
            return GetOrAddBankInfo(bankPath, parsed.PlayerNumber, parsed.AuthorNumber);
        }

        public BankInfo GetOrAddBankInfo(string bankPath, string playerNumber, string authorNumber)
        {
            Dictionary<string, BankInfo> perPlayer = PerPlayer(playerNumber);
            string nameKey = Path.GetFileNameWithoutExtension(bankPath).ToLowerInvariant();

            //Keep whichever file was written most recently
            if(perPlayer.TryGetValue(nameKey, out BankInfo existing)
               && File.GetLastWriteTime(bankPath) <= existing.DateModified)
            {
                return existing;
            }

            BankInfo info = new BankInfo
            {
                BankPath = bankPath,
                Name = Path.GetFileNameWithoutExtension(bankPath),
                DateModified = File.GetLastWriteTime(bankPath),
                PlayerNumber = playerNumber,
                AuthorNumber = authorNumber,
            };
            perPlayer[nameKey] = info;
            return info;
        }

        public BankInfo GetBankInfoForPlayer(string playerNumber, string bankName)
        {
            PerPlayer(playerNumber).TryGetValue(
                Path.GetFileNameWithoutExtension(bankName).ToLowerInvariant(), out BankInfo info);
            return info;
        }

        private Dictionary<string, BankInfo> PerPlayer(string playerNumber)
        {
            if(!_byPlayer.TryGetValue(playerNumber, out Dictionary<string, BankInfo> map))
            {
                map = new Dictionary<string, BankInfo>();
                _byPlayer[playerNumber] = map;
            }
            return map;
        }
    }
}
