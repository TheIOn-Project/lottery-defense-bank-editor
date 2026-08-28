using System.Collections.Generic;
using System.Linq;

namespace StarBank.LotteryDefence
{
    /// <summary>
    /// The 2014 Lottery Defense rank ladder: account XP maps to a StarCraft-
    /// style league name. Extracted directly from the map's XP threshold table
    /// (64 tiers) joined with its GameStrings, so the names (and the map's own
    /// "Matser" spelling) match exactly what the game shows.
    /// </summary>
    public static class LotteryRanks
    {
        public readonly struct Rank
        {
            public Rank(int minXp, string name) { MinXp = minXp; Name = name; }
            public int MinXp { get; }
            public string Name { get; }
        }

        //Ordered by ascending XP floor. The name is the map's exact text.
        public static readonly IReadOnlyList<Rank> Ladder = new[]
        {
            new Rank(0, "No League"),
            new Rank(25, "Bronze"),
            new Rank(50, "Bronze 2Tier"),
            new Rank(75, "Bronze 3Tier"),
            new Rank(100, "Bronze 4Tier"),
            new Rank(150, "Silver"),
            new Rank(250, "Silver 2Tier"),
            new Rank(350, "Silver 3Tier"),
            new Rank(450, "Silver 4Tier"),
            new Rank(600, "Gold"),
            new Rank(750, "Gold 2Tier"),
            new Rank(900, "Gold 3Tier"),
            new Rank(1050, "Gold 4Tier"),
            new Rank(1250, "Platinum"),
            new Rank(1500, "Platinum 2Tier"),
            new Rank(1750, "Platinum 3Tier"),
            new Rank(2000, "Platinum 4Tier"),
            new Rank(2600, "Diamond"),
            new Rank(3200, "Diamond 2Tier"),
            new Rank(3800, "Diamond 3Tier"),
            new Rank(4400, "Diamond 4Tier"),
            new Rank(5000, "Matser"),
            new Rank(6000, "Matser 2Tier"),
            new Rank(7000, "Matser 3Tier"),
            new Rank(8000, "Matser 4Tier"),
            new Rank(10000, "Grand Mater 1Tier"),
            new Rank(12000, "Grand Mater 2Tier"),
            new Rank(14000, "Grand Mater 3Tier"),
            new Rank(16000, "Grand Mater 4Tier"),
            new Rank(18000, "SuperGrand Matser"),
            new Rank(20000, "SuperGrand Matser 2Tier"),
            new Rank(22000, "SuperGrand Matser 3Tier"),
            new Rank(24000, "SuperGrand Matser 4Tier"),
            new Rank(26000, "Legendary Master 1Tier"),
            new Rank(30000, "Legendary Master 2Tier"),
            new Rank(34000, "Legendary Master 3Tier"),
            new Rank(38000, "Legendary Master 4Tier"),
            new Rank(43000, "Legendary Master 5Tier"),
            new Rank(50000, "Angelic Master 1Tier"),
            new Rank(60000, "Angelic Master 2Tier"),
            new Rank(70000, "Angelic Master 3Tier"),
            new Rank(80000, "Angelic Master 4Tier"),
            new Rank(90000, "Angelic Master 5Tier"),
            new Rank(110000, "Demonic Master 1Tier"),
            new Rank(130000, "Demonic Master 2Tier"),
            new Rank(150000, "Demonic Master 3Tier"),
            new Rank(180000, "Demonic Master 4Tier"),
            new Rank(210000, "Demonic Master 5Tier"),
            new Rank(250000, "Archangelic Master 1Tier"),
            new Rank(300000, "Archangelic Master 2Tier"),
            new Rank(350000, "Archangelic Master 3Tier"),
            new Rank(400000, "Archangelic Master 4Tier"),
            new Rank(450000, "Archangelic Master 5Tier"),
            new Rank(500000, "Cherubim Master 1Tier"),
            new Rank(600000, "Cherubim Master 1Tier+"),
            new Rank(700000, "Cherubim Master 2Tier"),
            new Rank(800000, "Cherubim Master 2Tier+"),
            new Rank(900000, "Cherubim Master 3Tier"),
            new Rank(1000000, "Cherubim Master 3Tier+"),
            new Rank(1100000, "Cherubim Master 4Tier"),
            new Rank(1200000, "Cherubim Master 4Tier+"),
            new Rank(1300000, "Cherubim Master 5Tier"),
            new Rank(1400000, "Cherubim Master 5Tier+"),
            new Rank(1500000, "Cherubim Master Fin"),
        };

        /// <summary>The rank (highest tier whose floor is at or below the XP).</summary>
        public static Rank RankFor(int xp)
        {
            Rank current = Ladder[0];
            foreach(Rank rank in Ladder)
            {
                if(xp >= rank.MinXp)
                    current = rank;
                else
                    break;
            }
            return current;
        }

        /// <summary>The next rank up, or null if already at the top.</summary>
        public static Rank? NextRankAfter(int xp)
        {
            foreach(Rank rank in Ladder)
            {
                if(rank.MinXp > xp)
                    return rank;
            }
            return null;
        }

        /// <summary>A one-line summary like "Diamond 2Tier (1,600 XP to Diamond 3Tier)".</summary>
        public static string Describe(int xp)
        {
            Rank current = RankFor(xp);
            Rank? next = NextRankAfter(xp);
            if(next == null)
                return current.Name + " (max rank)";
            int toNext = next.Value.MinXp - xp;
            return $"{current.Name} ({toNext:N0} XP to {next.Value.Name})";
        }
    }
}
