using System;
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
        private readonly AchievementProgress achievements = new AchievementProgress();
        private readonly Workshop workshop = new Workshop();
        private Difficulty difficulty = Difficulty.Amateur;
        private CustomRaceSettings customSettings;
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

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (current is RaceScreen race && (keyData & Keys.KeyCode) == Keys.Space)
            {
                // Бит 30 отличает первое нажатие от автоповтора уже зажатой клавиши.
                if ((msg.LParam.ToInt64() & (1L << 30)) == 0)
                    race.PressStart();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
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
            var menu = new MenuScreen(difficulty, playerColor, customSettings, achievements);
            menu.StartRequested += ShowGarage;
            Swap(menu);
        }

        private void ShowGarage(Difficulty level, Color color, CustomRaceSettings custom)
        {
            difficulty = level;
            playerColor = color;
            customSettings = custom;
            session = new GameSession
            {
                PlayerBudget = custom?.PlayerBudget ?? DifficultyInfo.PlayerBudget(level),
                PlayerColor = color,
                OpponentColor = ColorUtil.Opposite(color),
                Track = track,
                OpponentConfig = custom == null ? OpponentAi.Build(level, Random.Shared.Next(2) == 1) :
                    OpponentAi.BuildCustom(custom.OpponentBudget, track)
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

        private void ShowResults(RaceResult race)
        {
            var earned = achievements.RecordRace(customSettings == null ? difficulty : null, race,
                session.PlayerConfig, session.OpponentConfig);
            var result = new ResultScreen(session, race, earned);
            result.MenuRequested += (s, e) => ShowMenu();
            Swap(result);
        }
    }
}
