using System;
using System.Drawing;
using System.Windows.Forms;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal sealed class RaceTiming : Panel
    {
        private const int FirstRowY = 64;
        private const int SecondRowY = 105;
        private CompetitorRun player;
        private readonly CompetitorRun opponent;
        private readonly Panel playerRow;
        private readonly Panel opponentRow;
        private readonly Label playerGap;
        private readonly Label opponentGap;
        private readonly Label playerPlace;
        private readonly Label opponentPlace;

        public RaceTiming(GameSession session, CompetitorRun player, CompetitorRun opponent)
        {
            this.player = player;
            this.opponent = opponent;
            BackColor = Theme.Panel;

            var heading = AddCell(this, "ТАБЛИЦА ГОНКИ", 10, 212, 30, 10, FontStyle.Bold);
            heading.Top = 2;
            AddCell(this, "Команда", 32, 68, 26, 8.5f).Top = 32;
            AddCell(this, "Пилот", 104, 72, 26, 8.5f).Top = 32;
            AddCell(this, "Отрыв, с", 173, 53, 26, 8.5f, align: ContentAlignment.MiddleRight).Top = 32;
            Controls.Add(new Panel { BackColor = Theme.Accent, Bounds = new Rectangle(8, 58, 222, 2) });

            playerRow = AddRow("Diamond", session.PlayerConfig.Pilot, session.PlayerColor, true, out playerPlace, out playerGap);
            opponentRow = AddRow("Apex", session.OpponentConfig.Pilot, session.OpponentColor, false, out opponentPlace, out opponentGap);
            UpdateTime(0);
        }

        public void SetPlayerRun(CompetitorRun run) => player = run;

        public void UpdateTime(double seconds)
        {
            bool playerLeads = player.Leads(opponent, seconds);
            playerRow.Top = playerLeads ? FirstRowY : SecondRowY;
            opponentRow.Top = playerLeads ? SecondRowY : FirstRowY;
            playerPlace.Text = playerLeads ? "1" : "2";
            opponentPlace.Text = playerLeads ? "2" : "1";
            playerGap.Text = seconds <= 0 ? "—" : playerLeads ? "Лидер" : FormatGap(player.GapToLeader(seconds, opponent));
            opponentGap.Text = seconds <= 0 ? "—" : playerLeads ? FormatGap(opponent.GapToLeader(seconds, player)) : "Лидер";
        }

        private Panel AddRow(string team, Pilot pilot, Color color, bool isPlayer, out Label place, out Label gap)
        {
            var row = new Panel
            {
                Bounds = new Rectangle(8, FirstRowY, 222, 36),
                BackColor = isPlayer ? Theme.CardHi : Theme.Card
            };
            var swatch = new Panel { Bounds = new Rectangle(0, 0, 5, 36), BackColor = color, BorderStyle = BorderStyle.FixedSingle };
            row.Controls.Add(swatch);
            place = AddCell(row, "", 11, 15, 36, 9, FontStyle.Bold);
            AddCell(row, team, 24, 69, 36, 9, FontStyle.Bold);
            string name = pilot.Name.Trim();
            AddCell(row, name.Substring(name.LastIndexOf(' ') + 1), 96, 70, 36, 9);
            gap = AddCell(row, "", 165, 53, 36, 9, FontStyle.Bold, ContentAlignment.MiddleRight);
            Controls.Add(row);
            return row;
        }

        private static string FormatGap(double seconds) => "+" + Theme.Num(seconds, 2);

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
