using System;
using System.IO;
using System.Text.RegularExpressions;

namespace StarBank.Bank_Stuffs
{
    /// <summary>
    /// Derives the player and author handles from a bank file's location.
    /// SC2 stores banks as:
    ///   ...\Accounts\{account}\{playerHandle}\Banks\{authorHandle}\{bank}.SC2Bank
    /// so the author handle is the bank's parent folder and the player handle
    /// sits two levels above that. Handles look like "1-S2-1-1234567".
    /// </summary>
    public class BankPathParser
    {
        private static readonly Regex HANDLE_PATTERN = new Regex(@"^\d-S\d-\d-\d+$");

        public string PlayerNumber { get; }
        public string AuthorNumber { get; }

        public BankPathParser(Bank bank) : this(bank.BankInfo.BankPath)
        {
        }

        public BankPathParser(string bankPath)
        {
            if(!TryParse(bankPath, out string player, out string author))
                throw new ArgumentException("'" + bankPath + "' is not inside an SC2 Banks folder structure", nameof(bankPath));
            PlayerNumber = player;
            AuthorNumber = author;
        }

        public static bool IsValidBankPath(string bankPath)
        {
            return TryParse(bankPath, out _, out _);
        }

        public static bool IsValidPlayerOrAuthorNumber(string handle)
        {
            return handle != null && HANDLE_PATTERN.IsMatch(handle);
        }

        private static bool TryParse(string bankPath, out string playerHandle, out string authorHandle)
        {
            playerHandle = null;
            authorHandle = null;
            if(string.IsNullOrEmpty(bankPath))
                return false;

            //Walk up: bank file -> author folder -> "Banks" -> player folder
            string authorDir = Path.GetDirectoryName(bankPath);
            string banksDir = (authorDir != null ? Path.GetDirectoryName(authorDir) : null);
            string playerDir = (banksDir != null ? Path.GetDirectoryName(banksDir) : null);
            if(playerDir == null)
                return false;

            string author = Path.GetFileName(authorDir);
            string player = Path.GetFileName(playerDir);
            if(!IsValidPlayerOrAuthorNumber(author) || !IsValidPlayerOrAuthorNumber(player))
                return false;

            playerHandle = player;
            authorHandle = author;
            return true;
        }
    }
}
