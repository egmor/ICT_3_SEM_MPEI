using System;
using System.Drawing;
using System.Windows.Forms;

namespace DiamondKartCup.UI
{
    internal sealed class ResultScreen : UserControl
    {
        public event EventHandler MenuRequested;

        public ResultScreen(GameSession session, RaceEntry[] standings)
        {
            BackColor = Theme.Bg;
            int place = Array.FindIndex(standings, entry => entry.IsPlayer) + 1;
            bool won = place <= session.Rules.TargetPlace;
            var title = Theme.Lbl(won ? "Цель выполнена" : "Цель не выполнена", 34, Theme.Fg,
                FontStyle.Bold, ContentAlignment.MiddleCenter);
            title.Bounds = new Rectangle(110, 35, 960, 78);
            Controls.Add(title);

            var position = Theme.Lbl($"Ваше место — {place} из {standings.Length}   ·   Цель — " +
                (session.Rules.TargetPlace == 1 ? "1-е место" : $"топ-{session.Rules.TargetPlace}"),
                15, Theme.Muted, align: ContentAlignment.MiddleCenter);
            position.Bounds = new Rectangle(110, 113, 960, 42);
            Controls.Add(position);

            var results = new ListView
            {
                Bounds = new Rectangle(28, 182, 1124, 276), View = View.Details,
                FullRowSelect = true, MultiSelect = false, HideSelection = false,
                HeaderStyle = ColumnHeaderStyle.Nonclickable, BackColor = Theme.Card, ForeColor = Theme.Fg, Font = Theme.F(11)
            };
            results.Columns.Add("Место", 65);
            results.Columns.Add("Команда", 100);
            results.Columns.Add("Пилот", 205);
            results.Columns.Add("Время", 86);
            results.Columns.Add("Отрыв", 84);
            results.Columns.Add("Силовая установка", 560);
            for (int i = 0; i < standings.Length; i++)
            {
                var entry = standings[i];
                var row = new ListViewItem(new[]
                {
                    (i + 1).ToString(), entry.Team, entry.Kart.Pilot.Name, Theme.Num(entry.Run.TotalTime, 2) + " с",
                    i == 0 ? "—" : "+" + Theme.Num(entry.Run.TotalTime - standings[0].Run.TotalTime, 2) + " с",
                    entry.Kart.PowertrainName
                }) { Tag = entry, BackColor = entry.IsPlayer ? Theme.CardHi : Theme.Card };
                results.Items.Add(row);
            }
            Controls.Add(results);

            var details = Theme.Lbl("", 12, Theme.Fg, align: ContentAlignment.TopLeft);
            details.Bounds = new Rectangle(32, 476, 1116, 91);
            Controls.Add(details);
            void UpdateDetails(RaceEntry entry)
            {
                var kart = entry.Kart;
                var drive = kart.CreatePowertrain();
                details.Text = $"{entry.Team}   ·   {drive.Name}   ·   {kart.PowertrainName}\r\n" +
                    $"Цена двигателя   {Theme.Money(drive.CostRub)}     Пилот   {kart.Pilot.Name}     Гонорар   {Theme.Money(kart.Pilot.Salary)}\r\n" +
                    $"Сборка   {Theme.Money(kart.TotalCost)} из {Theme.Money(entry.Budget)}";
            }
            results.SelectedIndexChanged += (s, e) =>
            {
                if (results.SelectedItems.Count != 0) UpdateDetails((RaceEntry)results.SelectedItems[0].Tag);
            };
            results.Items[place - 1].Selected = true;
            UpdateDetails(standings[place - 1]);

            var menu = Theme.Btn("Вернуться в меню", Theme.Accent, Theme.Fg, 15);
            menu.Bounds = new Rectangle(410, 590, 360, 66);
            menu.Click += (s, e) => MenuRequested?.Invoke(this, EventArgs.Empty);
            Controls.Add(menu);
        }
    }
}
