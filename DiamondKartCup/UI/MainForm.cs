using System.Drawing;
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
            var menu = new MenuScreen(difficulty, playerColor);
            menu.InfoRequested += (s, e) =>
            {
                using var form = new InfoForm();
                form.ShowDialog(this);
            };
            menu.StartRequested += ShowGarage;
            Swap(menu);
        }

        private void ShowGarage(Difficulty level, Color color)
        {
            difficulty = level;
            playerColor = color;
            session = new GameSession
            {
                PlayerBudget = DifficultyInfo.PlayerBudget(level),
                PlayerColor = color,
                OpponentColor = ColorUtil.Opposite(color),
                Track = track,
                OpponentConfig = OpponentAi.Build(level)
            };

            var garage = new GarageScreen(session, workshop);
            garage.BackRequested += (s, e) => ShowMenu();
            garage.RaceRequested += (s, e) =>
            {
                var race = new RaceScreen(session);
                race.Finished += won => ShowResults(won);
                Swap(race);
            };
            Swap(garage);
        }

        private void ShowResults(bool won)
        {
            var result = new ResultScreen(won);
            result.MenuRequested += (s, e) => ShowMenu();
            Swap(result);
        }
    }
}
