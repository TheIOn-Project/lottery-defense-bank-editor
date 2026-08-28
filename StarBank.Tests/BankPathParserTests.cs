using StarBank.Bank_Stuffs;

namespace StarBank.Tests;

[TestClass]
public class BankPathParserTests
{
    private const string ValidPath =
        @"C:\Users\Someone\Documents\StarCraft II\Accounts\12345678\1-S2-1-1234567\Banks\1-S2-1-7654321\sld.SC2Bank";

    [TestMethod]
    public void ValidBankPath_ParsesPlayerAndAuthorHandles()
    {
        BankPathParser parser = new BankPathParser(ValidPath);

        Assert.AreEqual("1-S2-1-1234567", parser.PlayerNumber);
        Assert.AreEqual("1-S2-1-7654321", parser.AuthorNumber);
    }

    [TestMethod]
    public void ValidBankPath_IsRecognized()
    {
        Assert.IsTrue(BankPathParser.IsValidBankPath(ValidPath));
    }

    [TestMethod]
    public void PathOutsideTheBanksFolder_IsRejected()
    {
        Assert.IsFalse(BankPathParser.IsValidBankPath(@"C:\Downloads\sld.SC2Bank"));
        Assert.IsFalse(BankPathParser.IsValidBankPath(""));
        Assert.IsFalse(BankPathParser.IsValidBankPath(null));
    }

    [TestMethod]
    public void PathOutsideTheBanksFolder_ThrowsOnParse()
    {
        Assert.ThrowsException<ArgumentException>(() => new BankPathParser(@"C:\Downloads\sld.SC2Bank"));
    }
}
