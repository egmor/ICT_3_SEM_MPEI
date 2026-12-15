using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal abstract class CanvasControl : Control
    {
        protected CanvasControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
    }

    internal sealed class DifficultyCard : CanvasControl
    {
        public Difficulty Level { get; }
        private bool selected;
        public bool Selected { get { return selected; } set { selected = value; Invalidate(); } }

        public DifficultyCard(Difficulty level)
        {
            Level = level;
            Cursor = Cursors.Hand;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);
            var r = new RectangleF(1.5f, 1.5f, Width - 3f, Height - 3f);
            using (var br = new SolidBrush(selected ? Theme.CardHi : Theme.Card)) Gfx.FillRound(g, br, r, 14);
            using (var pen = new Pen(selected ? Theme.Accent : Theme.Line, selected ? 3f : 1.5f)) Gfx.DrawRound(g, pen, r, 14);

            Gfx.Text(g, DifficultyInfo.Title(Level), Theme.F(17f, FontStyle.Bold), Theme.Fg, new RectangleF(16, 10, Width - 32, 34));
            Gfx.Text(g, DifficultyInfo.Description(Level), Theme.F(9f), Theme.Muted, new RectangleF(16, 42, Width - 32, 38), StringAlignment.Near, StringAlignment.Near, true);
            Gfx.Text(g, "Ваш бюджет", Theme.F(9f), Theme.Muted, new RectangleF(16, 100, Width - 32, 20));
            Gfx.Text(g, Theme.Money(DifficultyInfo.PlayerBudget(Level)), Theme.F(17f, FontStyle.Bold), Theme.Good, new RectangleF(16, 122, Width - 32, 35));
        }
    }

    internal sealed class TrackView : CanvasControl
    {
        private readonly Bitmap map = LoadMap();
        private RectangleF imageBounds;
        private Track track;
        private CompetitorRun runA, runB;
        private Color colorA, colorB;
        private string nameA = "Вы", nameB = "Соперник";
        private double simTime;
        private readonly List<PointF> trailA = new List<PointF>();
        private readonly List<PointF> trailB = new List<PointF>();
        public int? StartLights { get; set; }
        public bool StartSignal { get; set; }

        public void SetPlayerRun(CompetitorRun player) => runA = player;

        private static Bitmap LoadMap()
        {
            using var stream = typeof(TrackView).Assembly.GetManifestResourceStream("DiamondKartCup.SochiMap");
            using var original = new Bitmap(stream);
            return new Bitmap(original);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) map?.Dispose();
            base.Dispose(disposing);
        }

        public void Setup(Track t, CompetitorRun a, CompetitorRun b, Color ca, Color cb, string na, string nb)
        {
            track = t; runA = a; runB = b; colorA = ca; colorB = cb; nameA = na; nameB = nb;
            simTime = 0;
            trailA.Clear(); trailB.Clear();
            Relayout();
            Invalidate();
        }

        private void Relayout()
        {
            if (track == null || Width <= 0 || Height <= 0) return;
            float scale = Math.Min((float)Width / map.Width, (float)Height / map.Height);
            float width = map.Width * scale;
            float height = map.Height * scale;
            imageBounds = new RectangleF((Width - width) / 2, (Height - height) / 2, width, height);
            trailA.Clear();
            trailB.Clear();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Relayout();
        }

        public double SimTime
        {
            get { return simTime; }
            set
            {
                simTime = value;
                if (track != null && runA != null)
                {
                    Push(trailA, runA);
                    Push(trailB, runB);
                }
                Invalidate();
            }
        }

        private PointF Where(CompetitorRun run)
        {
            var point = SochiMap.PositionAt(run.DistanceAt(simTime) / track.Length);
            return new PointF(imageBounds.Left + point.X * imageBounds.Width / map.Width,
                imageBounds.Top + point.Y * imageBounds.Height / map.Height);
        }

        private void Push(List<PointF> trail, CompetitorRun run)
        {
            var p = Where(run);
            if (trail.Count == 0 || Math.Abs(trail[trail.Count - 1].X - p.X) + Math.Abs(trail[trail.Count - 1].Y - p.Y) > 3f)
            {
                trail.Add(p);
                if (trail.Count > 40) trail.RemoveAt(0);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Color.White);
            if (track == null || imageBounds.IsEmpty) return;

            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(map, imageBounds);

            DrawTrail(g, trailA, colorA);
            DrawTrail(g, trailB, colorB);
            if (runA != null)
            {
                var a = Where(runA);
                var b = Where(runB);
                if (Math.Abs(a.X - b.X) < 19 && Math.Abs(a.Y - b.Y) < 19)
                {
                    using (var ring = new Pen(colorB, 4f))
                        g.DrawEllipse(ring, b.X - 12, b.Y - 12, 24, 24);
                    DrawCar(g, a, colorA, nameA + " / " + nameB);
                }
                else
                {
                    DrawCar(g, b, colorB, nameB);
                    DrawCar(g, a, colorA, nameA);
                }
            }

            if (StartLights is int lights) DrawStartLights(g, lights);
        }

        private void DrawStartLights(Graphics g, int lit)
        {
            const int diameter = 70, spacing = 86;
            const int groupWidth = (RaceStart.LightCount - 1) * spacing + diameter;
            float x = (Width - groupWidth) / 2f;
            float y = Height * 0.55f - 118;
            float left = x - 34;
            const int panelWidth = groupWidth + 68;
            using var panel = new SolidBrush(Color.FromArgb(244, 16, 18, 24));
            using var red = new SolidBrush(Color.FromArgb(255, 48, 48));
            using var dark = new SolidBrush(Color.FromArgb(65, 68, 74));
            using var outline = new Pen(Color.FromArgb(126, 130, 139), 2f);
            Gfx.FillRound(g, panel, new RectangleF(left, y, panelWidth, 236), 18);

            for (int i = 0; i < RaceStart.LightCount; i++)
            {
                var lamp = new RectangleF(x + i * spacing, y + 28, diameter, diameter);
                g.FillEllipse(i < lit ? red : dark, lamp);
                g.DrawEllipse(outline, lamp);
            }

            using var titleFont = Theme.F(23, FontStyle.Bold);
            using var instructionFont = Theme.F(12);
            string prompt = StartSignal ? "ПРОБЕЛ!" : "Ждите выключения огней";
            Gfx.Text(g, prompt, titleFont, StartSignal ? Theme.Gold : Theme.Fg,
                new RectangleF(left, y + 116, panelWidth, 48), StringAlignment.Center);
            Gfx.Text(g, "Нажмите пробел в течение 1 с после сигнала.", instructionFont, Theme.Fg,
                new RectangleF(left, y + 169, panelWidth, 25), StringAlignment.Center);
            Gfx.Text(g, "Фальстарт или пропуск старта — DSQ.", instructionFont, Theme.Muted,
                new RectangleF(left, y + 197, panelWidth, 25), StringAlignment.Center);
        }

        private static void DrawTrail(Graphics g, List<PointF> trail, Color c)
        {
            for (int i = 1; i < trail.Count; i++)
            {
                int alpha = (int)(170.0 * i / trail.Count);
                using (var pen = new Pen(Color.FromArgb(alpha, c), 4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLine(pen, trail[i - 1], trail[i]);
            }
        }

        private static void DrawCar(Graphics g, PointF p, Color c, string label)
        {
            using (var sh = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillEllipse(sh, p.X - 8, p.Y - 6, 18, 18);
            using (var br = new SolidBrush(c)) g.FillEllipse(br, p.X - 9, p.Y - 9, 18, 18);
            using (var border = new Pen(Color.FromArgb(32, 36, 40), 3.5f))
                g.DrawEllipse(border, p.X - 9, p.Y - 9, 18, 18);
            using (var pen = new Pen(Color.White, 1.4f)) g.DrawEllipse(pen, p.X - 9, p.Y - 9, 18, 18);
            var r = new RectangleF(p.X - 67, p.Y - 33, 134, 18);
            using (var br = new SolidBrush(Color.FromArgb(170, 16, 18, 24))) Gfx.FillRound(g, br, r, 6);
            Gfx.Text(g, label, Theme.F(8.5f, FontStyle.Bold), Color.White, r, StringAlignment.Center);
        }
    }
}
