using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal sealed class MainForm : Form
    {
        private Control current;
        private GameSession session;
        private readonly Track track = Track.Create(2.0);
        private readonly Workshop workshop = new Workshop();
        private Difficulty difficulty = Difficulty.Amateur;
        private RaceRules customRules;
        private Color playerColor = ColorUtil.Palette[0];

        public MainForm()
        {
            Text = "Diamond Kart Cup";
            ClientSize = new Size(1180, 740);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            DoubleBuffered = true;
            ShowMenu();
        }

        private void Swap(Control next)
        {
            SuspendLayout();
            if (current != null)
            {
                Controls.Remove(current);
                current.Dispose();
            }
            current = next;
            next.Dock = DockStyle.Fill;
            Controls.Add(next);
            ResumeLayout(true);
        }

        private void ShowMenu()
        {
            var menu = new MenuScreen(difficulty, playerColor, customRules);
            menu.StartRequested += ShowGarage;
            Swap(menu);
        }

        private void ShowGarage(Difficulty level, Color color, RaceRules custom)
        {
            difficulty = level;
            playerColor = color;
            customRules = custom;
            var rules = custom ?? RaceRules.Standard(level);
            session = new GameSession
            {
                Rules = rules,
                PlayerColor = color,
                Track = track,
                Opponents = custom == null ? OpponentAi.Grid(level, Random.Shared.Next(2) == 1) :
                    rules.OpponentBudgets.Select((budget, slot) => OpponentAi.Custom(budget, track, slot)).ToArray()
            };

            var garage = new GarageScreen(session, workshop);
            garage.BackRequested += (s, e) => ShowMenu();
            garage.RaceRequested += (s, e) =>
            {
                var race = new RaceScreen(session);
                race.Finished += ShowResults;
                Swap(race);
            };
            Swap(garage);
        }

        private void ShowResults(RaceEntry[] standings)
        {
            var result = new ResultScreen(session, standings);
            result.MenuRequested += (s, e) => ShowMenu();
            Swap(result);
        }
    }
}
