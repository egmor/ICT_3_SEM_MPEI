using System.Globalization;

namespace DiamondKartCup.Core
{
    internal sealed record CustomRaceSettings(int PlayerBudget, int OpponentBudget)
    {
        public const int MinimumBudget = 200000;
        public const int MaximumBudget = 600000;
        public const int BudgetDigits = 6;

        public static bool HasValidBudgetDigits(string text)
        {
            if (text.Length > BudgetDigits) return false;
            foreach (char digit in text)
                if (digit < '0' || digit > '9') return false;
            return true;
        }

        public static bool TryReadBudget(string text, out int budget)
        {
            budget = 0;
            return HasValidBudgetDigits(text) &&
                int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out budget) &&
                budget >= MinimumBudget && budget <= MaximumBudget;
        }
    }
}
