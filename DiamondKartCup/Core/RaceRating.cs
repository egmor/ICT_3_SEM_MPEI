namespace DiamondKartCup.Core
{
    internal static class RaceRating
    {
        public const int TopGradeSavingPercent = 10;

        public static char For(bool won, int playerCost, int opponentCost)
        {
            if (!won) return 'D';
            if (playerCost > opponentCost) return 'C';

            long saving = (long)opponentCost - playerCost;
            return 100 * saving >= (long)TopGradeSavingPercent * opponentCost ? 'A' : 'B';
        }
    }
}
