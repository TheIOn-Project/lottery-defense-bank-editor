using System.Collections.Generic;

namespace StarBank.LotteryDefence
{
    /// <summary>
    /// The combat-gem catalog, extracted from the current map's gem
    /// registration code (gf_4EC6BCFA) and its GameStrings. id -> (name,
    /// effect). Tiers by id band: 1-27 base, 31-49 "+", 51-54 "H", 61-72 "++".
    /// </summary>
    public static class GemCatalog
    {
        public readonly struct Gem
        {
            public Gem(int id, string name, string effect) { Id = id; Name = name; Effect = effect; }
            public int Id { get; }
            public string Name { get; }
            public string Effect { get; }
        }

        public static readonly IReadOnlyList<Gem> All = new[]
        {
            new Gem(1, "Easy Rank Gem", "Increases the chance to get X or higher ranks on rank reset by 2%"),
            new Gem(2, "Supporter Gem", "XP +10 every round (works unequipped)"),
            new Gem(3, "Helper Gem", "Receive +2 helper"),
            new Gem(4, "Over Upgrade Gem", "Receive +3 upgrade attempts"),
            new Gem(5, "Gas Bank Gem", "Receive +2~7 gas every round"),
            new Gem(6, "Double Card Gem", "Receive 2x Golden Card unit"),
            new Gem(7, "Horse Master Gem", "2nd place in a Horse Race gives 1st-place rewards"),
            new Gem(8, "Starter Gem", "+5 AD, +5 AS; doubled under 20,000 XP"),
            new Gem(9, "Silence Gem", "Removes Sealed debuff, activates Power of Fury"),
            new Gem(10, "SD Gem", "1.5x SD on shrine spells"),
            new Gem(11, "Power Banker Gem", "+1 AD per 20 minerals banked (max +50 AD)"),
            new Gem(13, "SXD Gem", "Convert a unit to SXD with @sxd in chat"),
            new Gem(14, "Slow Gem", "Removes Ensnare debuff, slows enemies 10%"),
            new Gem(15, "Multi Raptor Gem", "Spawn +1 golden raptors"),
            new Gem(17, "Meteor Gem", "2 mini meteors every 10 seconds"),
            new Gem(18, "Artifact Gem", "2x artifact fragment chance; sell pieces"),
            new Gem(21, "Starforce Gem", "50% more stars at game start"),
            new Gem(22, "Black Hole Gem", "Removes Blink debuff, activates Vortex"),
            new Gem(23, "Shield Off Gem", "Removes Invulnerability debuff, Power of Fury"),
            new Gem(24, "Limit Destroy Gem", "-33.3% chance to destroy a unit on Limit Break"),
            new Gem(25, "Hard Rank Gem", "+10% RXD rank chance on reset"),
            new Gem(26, "Super-Buff Gem", "Super Hidden Buff x1.33"),
            new Gem(27, "Arti-Force Gem", "Each @sa gives +5% AD (max 75%)"),
            new Gem(31, "Easy Rank Gem+", "X+ rank chance +2.5%"),
            new Gem(32, "Supporter Gem+", "XP +10 every round"),
            new Gem(34, "Over Upgrade Gem+", "Receive +5 upgrade attempts"),
            new Gem(35, "Gas Bank Gem+", "Receive +4~12 gas every round"),
            new Gem(36, "Double Card Gem+", "Receive 3x Golden Card unit"),
            new Gem(37, "Horse Master Gem+", "2nd and 3rd place give 1st-place rewards"),
            new Gem(38, "Helper Gem+", "Receive +3 helper"),
            new Gem(39, "Multi Raptor Gem+", "Spawn +2 golden raptors"),
            new Gem(40, "SXD Gem+", "Convert a unit to SXD with @sxd"),
            new Gem(41, "Meteor Gem+", "3 mini meteors every 10 seconds"),
            new Gem(42, "Artifact Gem+", "2.5x artifact fragment chance"),
            new Gem(43, "Power Banker Gem+", "+1 AD per 15 minerals banked (max +60)"),
            new Gem(44, "Limit Destroy Gem+", "Break Safety +2; lower destroy chance"),
            new Gem(45, "SD Gem+", "1.67x SD on shrine spells"),
            new Gem(47, "Super-Buff Gem+", "Super Hidden Buff x1.5"),
            new Gem(48, "Arti-Force Gem+", "Each @sa gives +10% AD (max 150%)"),
            new Gem(49, "Hard Rank Gem+", "10x RXD chance, +50% SXD chance"),
            new Gem(51, "Solo Cri GemH", "+1 CC per single-unit-buff unit (max +20)"),
            new Gem(53, "Return Gas GemH", "25% gas returned on rank reset"),
            new Gem(54, "Shield Master Gem", "Doubles Super Shield downtime"),
            new Gem(61, "Easy Rank Gem++", "X+ rank chance +2.75%"),
            new Gem(62, "Over Upgrade Gem++", "Receive +6 upgrade attempts"),
            new Gem(63, "Helper Gem++", "Receive +4 helper"),
            new Gem(64, "Gas Bank Gem++", "Receive +5~15 gas every round"),
            new Gem(65, "Multi Raptor Gem++", "Spawn +4 golden raptors"),
            new Gem(66, "Artifact Gem++", "3x artifact fragment chance"),
            new Gem(67, "Supporter Gem++", "XP +10 every round"),
            new Gem(68, "Double Card Gem++", "4x golden card main, 3x sub units"),
            new Gem(69, "SD Gem++", "1.67x AP to Special; 25% energy return"),
            new Gem(70, "SXD Gem++", "Convert to SXD with @SXD (6x per game)"),
            new Gem(71, "Arti-Force Gem++", "Each @sa gives +15% AD (max 225%)"),
            new Gem(72, "Horse Master Gem++", "Top-4 finish gives 1st-place rewards"),
        };
    }
}
