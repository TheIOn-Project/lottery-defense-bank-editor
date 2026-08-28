using System.Linq;
using StarBank.Bank_Stuffs;

namespace StarBank.LotteryDefence
{
    /// <summary>
    /// The current map's achievements, stored in the "11IIIllIlIlIll" bank as a
    /// plain 700-character '0'/'1' string (position N = achievement N earned).
    /// The profile's Stars total is the sum of each earned achievement's star
    /// value. The value table below was extracted from the map's achievement
    /// registration calls and verified against a real save: the earned bits
    /// summed to exactly the star count the game displays.
    /// </summary>
    public class AchievementBank
    {
        public const string BankName = "11IIIllIlIlIll";
        private const string SECTION = "lIllI11IIlIl";
        private const string KEY = "lIIlIllI11lI";

        //Star value of achievement N at index N-1 ('0', '1' or '2')
        private const string STAR_VALUES =
            "0000000000111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111" +
            "1111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111" +
            "1111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111" +
            "1111111111111111111111111111111111111111111111111111110000011111111111111111111111111111111111111111" +
            "1111111111111111111111111111111111111111111111111111111111111111111111111111111111111000000000000000" +
            "2222222222222222222222222222222222222222222222222222222200000000000000000000000000000000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000";

        public Bank Bank { get; private set; }

        /// <summary>The raw earned bitstring; empty when the bank/key is missing.</summary>
        public string Bits { get; private set; } = "";

        public bool Found => Bits.Length > 0;

        public int EarnedCount => Bits.Count(c => c == '1');

        /// <summary>The Stars total the profile will display for this bitstring.</summary>
        public int TotalStars()
        {
            int total = 0;
            for(int i = 0; i < Bits.Length && i < STAR_VALUES.Length; i++)
            {
                if(Bits[i] == '1')
                    total += STAR_VALUES[i] - '0';
            }
            return total;
        }

        //Each difficulty owns a 15-index achievement block starting at index 11
        //(stride 15, 14 blocks = indices 11-220). Within a block the categories
        //are contiguous runs of five milestone achievements (1*-5* each):
        //  offsets 0-4  = Co-op    1-5 stars
        //  offsets 5-9  = Chaos    1-5 stars
        //  offsets 10-14= Perfect  1-5 stars
        //Extracted from the map's own gf_5EA11C8D registration table (indices
        //11-220, every milestone worth 1 star) and cross-checked against a real
        //save: [Perfect] 1-star bits at 21,36,51,66,81,96 (11 + 15*d + 10).
        public const int GroupCount = 3;
        public const int StarsPerGroup = 5;
        private const int BLOCK_START = 11;
        private const int BLOCK_STRIDE = 15;
        //Display order Chaos, Perfect, Co-op -> their in-block offsets.
        private static readonly int[] GROUP_OFFSETS = { 5, 10, 0 };
        public static readonly string[] GroupNames = { "Chaos", "Perfect", "Co-op" };

        /// <summary>1-based achievement index for a difficulty's star (group 0..2 = Chaos/Perfect/Coop, star 0..4).</summary>
        public static int StarAchievementIndex(int difficultyIndex, int group, int star)
        {
            return BLOCK_START + BLOCK_STRIDE * difficultyIndex + GROUP_OFFSETS[group] + star;
        }

        private bool BitSet(int index1Based)
        {
            return index1Based >= 1 && index1Based <= Bits.Length && Bits[index1Based - 1] == '1';
        }

        /// <summary>Earned star counts (0-5) per group for one difficulty: [Chaos, Perfect, Coop].</summary>
        public int[] DifficultyStars(int difficultyIndex)
        {
            int[] counts = new int[GroupCount];
            for(int group = 0; group < GroupCount; group++)
            {
                for(int star = 0; star < StarsPerGroup; star++)
                {
                    if(BitSet(StarAchievementIndex(difficultyIndex, group, star)))
                        counts[group]++;
                }
            }
            return counts;
        }

        /// <summary>Star value (0-2) of one difficulty star achievement.</summary>
        public static int StarValue(int difficultyIndex, int group, int star)
        {
            int index = StarAchievementIndex(difficultyIndex, group, star);
            return (index >= 1 && index <= STAR_VALUES.Length) ? STAR_VALUES[index - 1] - '0' : 0;
        }

        /// <summary>
        /// Sets a group's earned star count (0-5) for a difficulty by flipping
        /// the corresponding achievement bits in the bank. The milestones are
        /// cumulative (earning 3 stars means the 1,2,3-star achievements).
        /// </summary>
        public void SetDifficultyStars(int difficultyIndex, int group, int count)
        {
            if(count < 0 || count > StarsPerGroup)
                throw new System.ArgumentOutOfRangeException(nameof(count));
            char[] bits = Bits.PadRight(700, '0').ToCharArray();
            for(int star = 0; star < StarsPerGroup; star++)
            {
                int index = StarAchievementIndex(difficultyIndex, group, star);
                bits[index - 1] = (star < count) ? '1' : '0';
            }
            Bits = new string(bits);

            Bank.Key key = Bank.Sections.First(s => s.Name == SECTION).Keys.First(k => k.Name == KEY);
            key.Value = Bits;
        }

        /// <summary>
        /// Zeroes every achievement bit (the whole string, not just the difficulty
        /// tracks), which resets the profile Stars total to 0. Overwrites the key
        /// even when the current value held out-of-spec data (e.g. a bad editor
        /// stamped junk), preserving the original string length. Returns false if
        /// the achievement section/key is missing entirely. The all-'0' state is the
        /// same benign "fresh profile" state the star editor already writes, so this
        /// rides the proven achievement-bank write path rather than a new one.
        /// </summary>
        public bool WipeAllAchievements()
        {
            var section = Bank?.Sections.FirstOrDefault(s => s.Name == SECTION);
            Bank.Key key = section?.Keys.FirstOrDefault(k => k.Name == KEY);
            if(key == null)
                return false;
            int length = (key.Value != null && key.Value.Length > 0) ? key.Value.Length : 700;
            Bits = new string('0', length);
            key.Value = Bits;
            return true;
        }

        public static AchievementBank FromBank(Bank bank)
        {
            AchievementBank result = new AchievementBank { Bank = bank };
            Bank.Key key = bank?.Sections.FirstOrDefault(s => s.Name == SECTION)
                               ?.Keys.FirstOrDefault(k => k.Name == KEY);
            if(key != null && key.Value != null && key.Value.All(c => c == '0' || c == '1'))
                result.Bits = key.Value;
            return result;
        }
    }
}
