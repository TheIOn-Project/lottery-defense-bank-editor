using System;

namespace StarBank.Bank_Stuffs
{
    /// <summary>
    /// Thrown when a file cannot be parsed as an SC2 bank file.
    /// </summary>
    public class InvalidBankFileException : Exception
    {
        public InvalidBankFileException(string message) : base(message)
        {
        }

        public InvalidBankFileException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
