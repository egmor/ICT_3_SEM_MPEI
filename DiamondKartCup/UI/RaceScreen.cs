using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal sealed class RaceScreen : UserControl
    {
        private const double CountdownSeconds = 3;
        private readonly TrackView view = new TrackView();
        private readonly Timer timer = new Timer();
        private readonly Stopwatch watch = new Stopwatch();
        private readonly Label clock;
        private readonly RaceTiming timing;
        private readonly CompetitorRun player;
        private readonly CompetitorRun opponent;
        private readonly double endTime;

        public event Action<double, double> Finished;

        public RaceScreen(GameSession session)
        {
            BackColor = Theme.Bg;
            player = RaceSimulator.Run(session.PlayerConfig, session.Track);
            opponent = RaceSimulator.Run(session.OpponentConfig, session.Track);
            endTime = Math.Max(player.TotalTime, opponent.TotalTime);

            view.Bounds = new Rectangle(16, 16, 894, 708);
            view.Setup(session.Track, player, opponent, session.PlayerColor, session.OpponentColor, "ВЫ", "СОПЕРНИК");
            view.Banner = "3";
            Controls.Add(view);

            var heading = Theme.Lbl("Круг 1 из 1", 23, Theme.Fg, FontStyle.Bold);
            heading.Bounds = new Rectangle(930, 34, 230, 54);
            Controls.Add(heading);

            clock = Theme.Lbl("0.00 с", 17, Theme.Fg);
            clock.Bounds = new Rectangle(930, 92, 230, 50);
            Controls.Add(clock);
            var trackName = Theme.Lbl(Track.Name, 13, Theme.Muted, FontStyle.Bold);
            trackName.Bounds = new Rectangle(930, 284, 230, 42);
            Controls.Add(trackName);
            AddLegend("Вы", session.PlayerColor, 174);
            AddLegend("Соперник", session.OpponentColor, 224);

            timing = new RaceTiming(session, player, opponent) { Bounds = new Rectangle(926, 349, 238, 150) };
            Controls.Add(timing);
            timer.Interval = 16;
            timer.Tick += OnTick;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (watch.IsRunning) return;
            watch.Start();
            timer.Start();
        }

        private void AddLegend(string name, Color color, int y)
        {
            var swatch = new Panel { BackColor = color, BorderStyle = BorderStyle.FixedSingle,
                Bounds = new Rectangle(930, y + 9, 24, 24) };
            Controls.Add(swatch);
            var label = Theme.Lbl(name, 13);
            label.Bounds = new Rectangle(968, y, 192, 42);
            Controls.Add(label);
        }

        private void OnTick(object sender, EventArgs e)
        {
            double elapsed = watch.Elapsed.TotalSeconds - CountdownSeconds;
            double time = Math.Clamp(elapsed, 0, endTime);
            view.Banner = elapsed < 0 ? Math.Ceiling(-elapsed).ToString() : elapsed < 0.65 ? "СТАРТ" : "";
            view.SimTime = time;
            clock.Text = Theme.Num(time, 2) + " с";
            timing.UpdateTime(time);
            if (time < endTime) return;

            timer.Stop();
            Finished?.Invoke(player.TotalTime, opponent.TotalTime);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Stop();
                timer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
