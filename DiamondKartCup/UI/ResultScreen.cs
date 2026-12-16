using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal sealed class ResultScreen : UserControl
    {
        public event EventHandler MenuRequested;

        public ResultScreen(GameSession session, RaceResult race, IReadOnlyList<Achievement> earned)
        {
            BackColor = Theme.Bg;
            bool disqualified = race.Penalty != StartPenalty.None;
            bool won = race.Won;
            int playerCost = session.PlayerConfig.TotalCost;
            int opponentCost = session.OpponentConfig.TotalCost;
            char grade = RaceRating.For(won, playerCost, opponentCost);

            var title = Theme.Lbl(disqualified ? "Дисквалификация" : won ? "Вы выиграли" : "Вы проиграли", 36, Theme.Fg,
                FontStyle.Bold, ContentAlignment.MiddleCenter);
            title.Bounds = new Rectangle(110, 30, 960, 85);
            Controls.Add(title);

            string raceSummary = race.Penalty switch
            {
                StartPenalty.FalseStart => "Фальстарт — пробел нажат до выключения огней",
                StartPenalty.MissedStart => "Пропущен старт — прошло больше 1 секунды",
                _ => $"Разница   {Theme.Num(Math.Abs(race.PlayerTime.Value - race.OpponentTime.Value), 2)} с"
            };
            var gap = Theme.Lbl(raceSummary, 15, Theme.Muted, align: ContentAlignment.MiddleCenter);
            gap.Bounds = new Rectangle(110, 115, 960, 40);
            Controls.Add(gap);
            var rating = Theme.Lbl($"Оценка {grade}   ·   {RaceRating.Describe(grade)}", 17, won ? Theme.Gold : Theme.Bad,
                FontStyle.Bold, ContentAlignment.MiddleCenter);
            rating.Bounds = new Rectangle(110, 160, 960, 43);
            Controls.Add(rating);

            AddSummary(55, "Ваш болид", session.PlayerConfig, disqualified ? "DSQ" : FormatTime(race.PlayerTime), race.PlayerReaction);
            AddSummary(607, "Соперник", session.OpponentConfig, FormatTime(race.OpponentTime), race.OpponentReaction);

            int difference = playerCost - opponentCost;
            string comparison = difference == 0 ? "Обе сборки стоят одинаково" :
                $"Ваша сборка {(difference < 0 ? "дешевле" : "дороже")} на {Theme.Money(Math.Abs(difference))}";
            var costs = Theme.Lbl(comparison, 15, Theme.Fg, FontStyle.Bold, ContentAlignment.MiddleCenter);
            costs.Bounds = new Rectangle(110, 540, 960, 34);
            Controls.Add(costs);

            if (earned.Count > 0)
            {
                string names = string.Join("  ·  ", earned.Select(achievement => achievement.Name));
                var unlocked = Theme.Lbl($"Открыто   {names}", 11, Theme.Gold,
                    FontStyle.Bold, ContentAlignment.MiddleCenter);
                unlocked.Bounds = new Rectangle(55, 574, 1070, 42);
                Controls.Add(unlocked);
            }

            var menu = Theme.Btn("Вернуться в меню", Theme.Accent, Theme.Fg, 15);
            menu.Bounds = new Rectangle(410, 618, 360, 62);
            menu.Click += (s, e) => MenuRequested?.Invoke(this, EventArgs.Empty);
            Controls.Add(menu);
        }

        private static string FormatTime(double? seconds) =>
            seconds.HasValue ? Theme.Num(seconds.Value, 2) + " с" : "—";

        private void AddSummary(int x, string heading, KartConfig kart, string time, double? reaction)
        {
            var card = new Panel { Bounds = new Rectangle(x, 220, 518, 307), BackColor = Theme.Card };
            Controls.Add(card);
            var title = Theme.Lbl($"{heading}   ·   {time}", 20, Theme.Fg, FontStyle.Bold);
            title.Bounds = new Rectangle(22, 16, 470, 55);
            card.Controls.Add(title);
            var start = Theme.Lbl($"Реакция на старте   {FormatTime(reaction)}", 11, Theme.Muted);
            start.Bounds = new Rectangle(22, 69, 470, 26);
            card.Controls.Add(start);

            var drive = kart.CreatePowertrain();
            var summary = Theme.Lbl(
                $"Тип   {drive.Name}\r\nНазвание   {kart.PowertrainName}\r\nЦена двигателя   {Theme.Money(drive.CostRub)}\r\n" +
                $"Пилот   {kart.Pilot.Name}\r\nГонорар   {Theme.Money(kart.Pilot.Salary)}", 14, Theme.Fg,
                align: ContentAlignment.TopLeft);
            summary.Bounds = new Rectangle(22, 103, 470, 152);
            card.Controls.Add(summary);
            var total = Theme.Lbl($"Стоимость сборки   {Theme.Money(kart.TotalCost)}", 15, Theme.Gold, FontStyle.Bold);
            total.Bounds = new Rectangle(22, 259, 470, 36);
            card.Controls.Add(total);
        }
    }
}
