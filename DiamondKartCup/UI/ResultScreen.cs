using System;
using System.Drawing;
using System.Windows.Forms;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal sealed class ResultScreen : UserControl
    {
        public event EventHandler MenuRequested;

        public ResultScreen(GameSession session, double playerTime, double opponentTime)
        {
            BackColor = Theme.Bg;
            var title = Theme.Lbl(playerTime <= opponentTime ? "Вы выиграли" : "Вы проиграли", 36, Theme.Fg,
                FontStyle.Bold, ContentAlignment.MiddleCenter);
            title.Bounds = new Rectangle(110, 62, 960, 90);
            Controls.Add(title);

            var gap = Theme.Lbl($"Разница   {Theme.Num(Math.Abs(playerTime - opponentTime), 2)} с",
                15, Theme.Muted, align: ContentAlignment.MiddleCenter);
            gap.Bounds = new Rectangle(110, 151, 960, 44);
            Controls.Add(gap);
            AddSummary(55, "Ваш болид", session.PlayerConfig, playerTime);
            AddSummary(607, "Соперник", session.OpponentConfig, opponentTime);

            var menu = Theme.Btn("Вернуться в меню", Theme.Accent, Theme.Fg, 15);
            menu.Bounds = new Rectangle(410, 579, 360, 66);
            menu.Click += (s, e) => MenuRequested?.Invoke(this, EventArgs.Empty);
            Controls.Add(menu);
        }

        private void AddSummary(int x, string heading, KartConfig kart, double seconds)
        {
            var card = new Panel { Bounds = new Rectangle(x, 220, 518, 307), BackColor = Theme.Card };
            Controls.Add(card);
            var title = Theme.Lbl($"{heading}   ·   {Theme.Num(seconds, 2)} с", 20, Theme.Fg, FontStyle.Bold);
            title.Bounds = new Rectangle(22, 16, 470, 55);
            card.Controls.Add(title);
            var drive = kart.CreatePowertrain();
            var summary = Theme.Lbl(
                $"Тип   {drive.Name}\r\nНазвание   {kart.PowertrainName}\r\nЦена двигателя   {Theme.Money(drive.CostRub)}\r\n\r\n" +
                $"Пилот   {kart.Pilot.Name}\r\nГонорар   {Theme.Money(kart.Pilot.Salary)}", 14, Theme.Fg,
                align: ContentAlignment.TopLeft);
            summary.Bounds = new Rectangle(22, 84, 470, 205);
            card.Controls.Add(summary);
        }
    }
}
