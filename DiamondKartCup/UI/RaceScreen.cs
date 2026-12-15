using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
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
        private readonly RaceEntry[] standings;
        private readonly double endTime;

        public event Action<RaceEntry[]> Finished;

        public RaceScreen(GameSession session)
        {
            BackColor = Theme.Bg;
            var grid = session.BuildGrid();
            standings = grid.OrderBy(entry => entry.Run.TotalTime).ToArray();
            endTime = standings[^1].Run.TotalTime;

            view.Bounds = new Rectangle(16, 16, 894, 708);
            view.Setup(session.Track, grid);
            view.Banner = "3";
            Controls.Add(view);

            AddLabel("Круг 1 из 1", 34, 54, 23, Theme.Fg, FontStyle.Bold);
            clock = AddLabel("0.00 с", 92, 50, 17, Theme.Fg);
            AddLabel(Track.Name, 159, 38, 13, Theme.Muted, FontStyle.Bold);
            string target = session.Rules.TargetPlace == 1 ? "Цель — 1-е место" : $"Цель — топ-{session.Rules.TargetPlace}";
            AddLabel(target, 197, 35, 12, Theme.Gold);
            timing = new RaceTiming(grid, standings)
            {
                Bounds = new Rectangle(926, 251, 238, 68 + grid.Length * 41)
            };
            Controls.Add(timing);
            timer.Interval = 16;
            timer.Tick += OnTick;
        }

        private Label AddLabel(string text, int y, int height, float size, Color color, FontStyle style = FontStyle.Regular)
        {
            var label = Theme.Lbl(text, size, color, style);
            label.Bounds = new Rectangle(930, y, 230, height);
            Controls.Add(label);
            return label;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (watch.IsRunning) return;
            watch.Start();
            timer.Start();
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
            Finished?.Invoke(standings);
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
