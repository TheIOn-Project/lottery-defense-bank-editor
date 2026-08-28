using StarBank.LotteryDefence;

namespace StarBank.Tests;

[TestClass]
public class LotteryRanksTests
{
    [TestMethod]
    public void RankFor_MatchesTheMapsBoundaries()
    {
        Assert.AreEqual("No League", LotteryRanks.RankFor(0).Name);
        Assert.AreEqual("No League", LotteryRanks.RankFor(24).Name);
        Assert.AreEqual("Bronze", LotteryRanks.RankFor(25).Name);
        Assert.AreEqual("Bronze", LotteryRanks.RankFor(49).Name);
        Assert.AreEqual("Silver", LotteryRanks.RankFor(150).Name);
        Assert.AreEqual("Diamond", LotteryRanks.RankFor(2600).Name);
        //The map's own misspelling is preserved on purpose
        Assert.AreEqual("Matser", LotteryRanks.RankFor(5000).Name);
    }

    [TestMethod]
    public void RankFor_251Xp_IsSilver2Tier()
    {
        //251 sits in the Silver 2Tier band (250-349)
        Assert.AreEqual("Silver 2Tier", LotteryRanks.RankFor(251).Name);
    }

    [TestMethod]
    public void RankFor_AboveTheTop_ReturnsTheFinalRank()
    {
        Assert.AreEqual("Cherubim Master Fin", LotteryRanks.RankFor(9_999_999).Name);
        Assert.IsNull(LotteryRanks.NextRankAfter(9_999_999));
    }

    [TestMethod]
    public void NextRankAfter_PointsAtTheNextTier()
    {
        Assert.AreEqual("Bronze", LotteryRanks.NextRankAfter(0).Value.Name);
        Assert.AreEqual("Silver 3Tier", LotteryRanks.NextRankAfter(251).Value.Name);
    }

    [TestMethod]
    public void Describe_ShowsCurrentRankAndXpToNext()
    {
        //251 -> Silver 2Tier, next is Silver 3Tier at 350, so 99 to go
        string description = LotteryRanks.Describe(251);
        Assert.IsTrue(description.StartsWith("Silver 2Tier"), description);
        Assert.IsTrue(description.Contains("99 XP to Silver 3Tier"), description);
    }

    [TestMethod]
    public void Ladder_IsStrictlyAscending()
    {
        for(int i = 1; i < LotteryRanks.Ladder.Count; i++)
            Assert.IsTrue(LotteryRanks.Ladder[i].MinXp > LotteryRanks.Ladder[i - 1].MinXp,
                "Ladder must ascend at index " + i);
    }
}
