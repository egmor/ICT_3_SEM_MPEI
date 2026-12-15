using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal sealed class RaceScreen : UserControl
    {
        private readonly TrackView view = new TrackView();
        private readonly Timer timer = new Timer();
        private readonly Stopwatch watch = new Stopwatch();
        private readonly RaceStart start = new RaceStart(0.65 + Random.Shared.NextDouble() * 1.15);
        private readonly RacePlayback playback = new RacePlayback();
        private readonly Label clock;
        private readonly RaceTiming timing;
        private readonly CompetitorRun playerLap;
        private CompetitorRun player;
        private readonly CompetitorRun opponent;
        private readonly Label reactions;
        private readonly double opponentReaction = RaceStart.PickOpponentReaction(Random.Shared);
        private int selectedSpeed = 1;

        public event Action<RaceResult> Finished;

        public RaceScreen(GameSession session)
        {
            BackColor = Theme.Bg;
            playerLap = RaceSimulator.Run(session.PlayerConfig, session.Track);
            player = playerLap.WithStartDelay(RaceStart.ReactionLimitSeconds);
            opponent = RaceSimulator.Run(session.OpponentConfig, session.Track).WithStartDelay(opponentReaction);

            view.Bounds = new Rectangle(16, 16, 894, 708);
            view.Setup(session.Track, player, opponent, session.PlayerColor, session.OpponentColor, "ВЫ", "СОПЕРНИК");
            view.StartLights = 0;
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
            AddPlaybackControls();

            reactions = Theme.Lbl("", 10, Theme.Muted);
            reactions.Bounds = new Rectangle(930, 626, 230, 72);
            Controls.Add(reactions);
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

        private void AddPlaybackControls()
        {
            var caption = Theme.Lbl("СКОРОСТЬ ПРОСМОТРА", 10, Theme.Muted, FontStyle.Bold);
            caption.Bounds = new Rectangle(930, 531, 230, 26);
            Controls.Add(caption);

            int[] speeds = { 1, 2, 10 };
            var buttons = new Button[speeds.Length];
            for (int i = 0; i < speeds.Length; i++)
            {
                int speed = speeds[i];
                var button = Theme.Btn($"×{speed}", Theme.Card, Theme.Fg);
                button.Bounds = new Rectangle(930 + 78 * i, 567, 74, 42);
                button.AccessibleName = $"Скорость просмотра ×{speed}";
                button.Click += (s, e) =>
                {
                    selectedSpeed = speed;
                    if (start.ReactionTime.HasValue)
                        playback.SetSpeed(speed, watch.Elapsed.TotalSeconds - start.SignalTime.Value);
                    RefreshButtons();
                };
                buttons[i] = button;
                Controls.Add(button);
            }
            RefreshButtons();

            void RefreshButtons()
            {
                for (int i = 0; i < buttons.Length; i++)
                {
                    bool selected = speeds[i] == selectedSpeed;
                    buttons[i].BackColor = selected ? Theme.Accent : Theme.Card;
                    buttons[i].FlatAppearance.MouseOverBackColor = selected ? Theme.Accent : Theme.CardHi;
                    buttons[i].AccessibleDescription = selected ? "Выбрано" : "";
                }
            }
        }

        public void PressStart()
        {
            if (!watch.IsRunning || start.ReactionTime.HasValue) return;

            double now = watch.Elapsed.TotalSeconds;
            start.Press(now);
            if (start.Penalty != StartPenalty.None)
            {
                FinishDisqualified();
                return;
            }

            double reaction = start.ReactionTime.Value;
            player = playerLap.WithStartDelay(reaction);
            view.SetPlayerRun(player);
            timing.SetPlayerRun(player);
            playback.SetSpeed(selectedSpeed, reaction);
            UpdateRace(now);
        }

        private void OnTick(object sender, EventArgs e)
        {
            double now = watch.Elapsed.TotalSeconds;
            start.Update(now);
            if (start.Penalty != StartPenalty.None)
            {
                FinishDisqualified();
                return;
            }
            UpdateRace(now);
        }

        private void UpdateRace(double now)
        {
            double end = Math.Max(player.TotalTime, opponent.TotalTime);
            double elapsed = start.SignalTime is double signal ? now - signal : 0;
            double time = Math.Min(playback.TimeAt(elapsed), end);
            view.StartLights = start.ReactionTime.HasValue ? null : start.LitLightsAt(now);
            view.StartSignal = start.SignalTime.HasValue;
            view.SimTime = time;
            clock.Text = Theme.Num(time, 2) + " с";
            timing.UpdateTime(time);
            if (start.ReactionTime.HasValue || elapsed >= opponentReaction)
            {
                string yourTime = start.ReactionTime is double reaction ? Theme.Num(reaction, 2) + " с" : "—";
                string rivalTime = elapsed >= opponentReaction ? Theme.Num(opponentReaction, 2) + " с" : "—";
                reactions.Text = $"Ваша реакция   {yourTime}\r\nРеакция соперника   {rivalTime}";
            }
            if (start.ReactionTime.HasValue && time >= end)
                Finish(new RaceResult(player.TotalTime, opponent.TotalTime, start.ReactionTime, opponentReaction));
        }

        private void FinishDisqualified()
        {
            double? rivalReaction = start.SignalTime.HasValue ? opponentReaction : null;
            Finish(new RaceResult(null, null, null, rivalReaction, start.Penalty));
        }

        private void Finish(RaceResult result)
        {
            timer.Stop();
            watch.Stop();
            Finished?.Invoke(result);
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
