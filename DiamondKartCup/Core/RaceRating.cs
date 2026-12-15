namespace DiamondKartCup.Core
{
    internal static class RaceRating
    {
        public const int TopGradeSavingPercent = 10;

        public static string Describe(char grade) => grade switch
        {
            'A' => $"победа со сборкой как минимум на {TopGradeSavingPercent}% дешевле соперника",
            'B' => $"победа при равной стоимости или с экономией менее {TopGradeSavingPercent}%",
            'C' => "победа с более дорогой сборкой",
            'F' => "поражение",
            _ => throw new System.ArgumentOutOfRangeException(nameof(grade))
        };

        public static char For(bool won, int playerCost, int opponentCost)
        {
            if (!won) return 'F';
            if (playerCost > opponentCost) return 'C';

            long saving = (long)opponentCost - playerCost;
            return 100 * saving >= (long)TopGradeSavingPercent * opponentCost ? 'A' : 'B';
        }
    }
}
