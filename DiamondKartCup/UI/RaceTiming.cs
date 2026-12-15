using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace DiamondKartCup.UI
{
    internal sealed class RaceTiming : Panel
    {
        private sealed record Row(Panel Panel, Label Place, Label Gap);
        private readonly Dictionary<RaceEntry, Row> rows = new();
        private readonly RaceEntry[] grid;
        private readonly RaceEntry[] standings;
        private bool started;

        public RaceTiming(RaceEntry[] grid, RaceEntry[] standings)
        {
            this.grid = grid;
            this.standings = standings;
            BackColor = Theme.Panel;
            AddCell(this, "ТАБЛИЦА ГОНКИ", 10, 212, 30, 10, FontStyle.Bold).Top = 2;
            AddCell(this, "Команда", 32, 68, 26, 8.5f).Top = 32;
            AddCell(this, "Пилот", 104, 72, 26, 8.5f).Top = 32;
            AddCell(this, "Отрыв, с", 173, 53, 26, 8.5f, align: ContentAlignment.MiddleRight).Top = 32;
            Controls.Add(new Panel { BackColor = Theme.Accent, Bounds = new Rectangle(8, 58, 222, 2) });

            foreach (var entry in grid) rows.Add(entry, AddRow(entry));
            Arrange(grid);
        }

        public void UpdateTime(double seconds)
        {
            if (seconds <= 0) return;
            if (!started)
            {
                Arrange(standings);
                started = true;
            }
            var leader = standings[0].Run;
            foreach (var entry in grid)
                rows[entry].Gap.Text = entry.Run == leader ? "Лидер" : "+" + Theme.Num(entry.Run.GapToLeader(seconds, leader), 2);
        }

        private void Arrange(RaceEntry[] order)
        {
            for (int i = 0; i < order.Length; i++)
            {
                var row = rows[order[i]];
                row.Panel.Top = 64 + i * 41;
                row.Place.Text = (i + 1).ToString();
            }
        }

        private Row AddRow(RaceEntry entry)
        {
            var row = new Panel
            {
                Bounds = new Rectangle(8, 0, 222, 36),
                BackColor = entry.IsPlayer ? Theme.CardHi : Theme.Card
            };
            row.Controls.Add(new Panel
            {
                Bounds = new Rectangle(0, 0, 5, 36),
                BackColor = entry.Color,
                BorderStyle = BorderStyle.FixedSingle
            });
            var place = AddCell(row, "", 11, 15, 36, 9, FontStyle.Bold);
            AddCell(row, entry.Team, 24, 69, 36, 9, FontStyle.Bold);
            string name = entry.Kart.Pilot.Name.Trim();
            AddCell(row, name.Substring(name.LastIndexOf(' ') + 1), 96, 70, 36, 9);
            var gap = AddCell(row, "—", 165, 53, 36, 9, FontStyle.Bold, ContentAlignment.MiddleRight);
            Controls.Add(row);
            return new Row(row, place, gap);
        }

        private static Label AddCell(Control parent, string text, int x, int width, int height, float size,
            FontStyle style = FontStyle.Regular, ContentAlignment align = ContentAlignment.MiddleLeft)
        {
            var label = Theme.Lbl(text, size, Theme.Fg, style, align);
            label.Bounds = new Rectangle(x, 0, width, height);
            label.AutoEllipsis = true;
            parent.Controls.Add(label);
            return label;
        }
    }
}
