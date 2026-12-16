using System;
using System.Collections.Generic;

namespace DiamondKartCup.Core
{
    internal enum AchievementId
    {
        FirstRace, FirstWin, Pro, Champion, Robot, ThreeElements, Hammertime, Schumacher, Economy, Goat
    }

    internal sealed record Achievement(AchievementId Id, string Name, string Condition);

    internal sealed class AchievementProgress
    {
        private enum PowertrainKind { Combustion, Electric, Hybrid }

        public static IReadOnlyList<Achievement> Catalog { get; } = Array.AsReadOnly(new[]
        {
            new Achievement(AchievementId.FirstRace, "Первый заезд", "Завершить первый заезд."),
            new Achievement(AchievementId.FirstWin, "Первая победа", "Одержать первую победу."),
            new Achievement(AchievementId.Pro, "Ты стал профи", "Победить на сложности «Профи»."),
            new Achievement(AchievementId.Champion, "Champion", "Победить на сложности «Чемпион»."),
            new Achievement(AchievementId.Robot, "Робот", "Среагировать на старт быстрее чем за 0,20 с."),
            new Achievement(AchievementId.ThreeElements, "Мастер 3х стихий", "Победить на ДВС, электродвигателе и гибриде."),
            new Achievement(AchievementId.Hammertime, "Hammertime", "Победить, уступив сопернику на старте с реакцией дольше 0,30 с."),
            new Achievement(AchievementId.Schumacher, "Schumacher", "Получить A на всех четырёх стандартных сложностях."),
            new Achievement(AchievementId.Economy, "Мастер экономии", "Выиграть заезд с оценкой A."),
            new Achievement(AchievementId.Goat, "G.O.A.T.", "Открыть остальные девять достижений.")
        });

        private readonly HashSet<AchievementId> unlocked = new();
        private readonly HashSet<Difficulty> topGrades = new();
        private readonly HashSet<PowertrainKind> powertrainWins = new();

        public int UnlockedCount => unlocked.Count;
        public bool IsUnlocked(AchievementId id) => unlocked.Contains(id);

        public IReadOnlyList<Achievement> RecordRace(Difficulty? difficulty, RaceResult race, KartConfig player, KartConfig opponent)
        {
            var earned = new List<Achievement>();
            Unlock(AchievementId.FirstRace);

            if (race.Penalty == StartPenalty.None && race.PlayerReaction is < 0.20)
                Unlock(AchievementId.Robot);

            if (race.Won)
            {
                Unlock(AchievementId.FirstWin);
                if (difficulty == Difficulty.Pro) Unlock(AchievementId.Pro);
                if (difficulty == Difficulty.Champion) Unlock(AchievementId.Champion);

                var powertrain = player.Ice == null ? PowertrainKind.Electric
                    : player.Motor == null ? PowertrainKind.Combustion : PowertrainKind.Hybrid;
                powertrainWins.Add(powertrain);
                if (powertrainWins.Count == 3) Unlock(AchievementId.ThreeElements);

                if (race.PlayerReaction is > 0.30 && race.PlayerReaction > race.OpponentReaction)
                    Unlock(AchievementId.Hammertime);

                if (RaceRating.For(true, player.TotalCost, opponent.TotalCost) == 'A')
                {
                    if (difficulty is Difficulty level) topGrades.Add(level);
                    if (topGrades.Count == Enum.GetValues<Difficulty>().Length) Unlock(AchievementId.Schumacher);
                    Unlock(AchievementId.Economy);
                }
            }

            if (unlocked.Count == Catalog.Count - 1) Unlock(AchievementId.Goat);
            return earned;

            void Unlock(AchievementId id)
            {
                if (unlocked.Add(id))
                    earned.Add(Catalog[(int)id]);
            }
        }
    }
}
