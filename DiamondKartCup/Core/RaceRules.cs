using System.Collections.Generic;

namespace DiamondKartCup.Core
{
    internal sealed class RaceRules
    {
        public const int MinimumBudget = 75000;
        public const int MaximumBudget = 5000000;
        public int PlayerBudget { get; }
        public IReadOnlyList<int> OpponentBudgets { get; }
        public int TargetPlace { get; }

        public RaceRules(int playerBudget, IReadOnlyList<int> opponentBudgets, int targetPlace)
        {
            PlayerBudget = playerBudget;
            OpponentBudgets = opponentBudgets;
            TargetPlace = targetPlace;
        }

        public static RaceRules Standard(Difficulty level)
        {
            int budget = DifficultyInfo.PlayerBudget(level);
            return level switch
            {
                Difficulty.Rookie => new RaceRules(budget, new[] { 460000, 400000, 310000, 255000 }, 3),
                Difficulty.Amateur => new RaceRules(budget, new[] { 490000, 420000, 390000, 330000 }, 2),
                Difficulty.Pro => new RaceRules(budget, new[] { 480000, 470000, 435000, 380000 }, 1),
                _ => new RaceRules(budget, new[] { 525000, 500000, 480000, 430000 }, 1)
            };
        }
    }
}
