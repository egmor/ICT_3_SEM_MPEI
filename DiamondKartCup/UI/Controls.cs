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
            Gfx.Text(g, "Ваш бюджет", Theme.F(9f), Theme.Muted, new RectangleF(16, 86, Width - 32, 18));
            Gfx.Text(g, Theme.Money(DifficultyInfo.PlayerBudget(Level)), Theme.F(13f, FontStyle.Bold), Theme.Good, new RectangleF(16, 102, Width - 32, 26));
            Gfx.Text(g, "Бюджет соперника", Theme.F(9f), Theme.Muted, new RectangleF(16, 132, Width - 32, 18));
            Gfx.Text(g, Theme.Money(DifficultyInfo.OpponentBudget(Level)), Theme.F(13f, FontStyle.Bold), Theme.Bad, new RectangleF(16, 148, Width - 32, 26));
        }
    }

    internal sealed class TrackView : CanvasControl
    {
        // Границы спутникового кадра в тех же игровых координатах, что и осевая линия.
        private static readonly RectangleF SatelliteBounds = RectangleF.FromLTRB(-30, -60, 365, 272);
        private readonly Bitmap satellite = LoadSatellite();
        private Track track;
        private CompetitorRun runA, runB;
        private Color colorA, colorB;
        private string nameA = "Вы", nameB = "Соперник";
        private double simTime;
        private PointF[] pts;
        private float scale, offX, offY;
        private readonly List<PointF> trailA = new List<PointF>();
        private readonly List<PointF> trailB = new List<PointF>();
        public string Banner { get; set; }

        private static Bitmap LoadSatellite()
        {
            using var stream = typeof(TrackView).Assembly.GetManifestResourceStream("DiamondKartCup.SochiSatellite");
            using var original = new Bitmap(stream);
            return new Bitmap(original);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) satellite?.Dispose();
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
            if (track == null || Width < 50 || Height < 50) return;
            double minX = double.MaxValue, maxX = double.MinValue, minY = double.MaxValue, maxY = double.MinValue;
            for (int i = 0; i < track.Count; i++)
            {
                if (track.X[i] < minX) minX = track.X[i];
                if (track.X[i] > maxX) maxX = track.X[i];
                if (track.Y[i] < minY) minY = track.Y[i];
                if (track.Y[i] > maxY) maxY = track.Y[i];
            }
            const float margin = 46f;
            scale = (float)Math.Min((Width - 2 * margin) / (maxX - minX), (Height - 2 * margin) / (maxY - minY));
            offX = (float)(Width / 2.0 - (minX + maxX) / 2.0 * scale);
            offY = (float)(Height / 2.0 - (minY + maxY) / 2.0 * scale);
            pts = new PointF[track.Count];
            for (int i = 0; i < track.Count; i++) pts[i] = Map(track.X[i], track.Y[i]);
        }

        private PointF Map(double x, double y) => new PointF((float)(x * scale + offX), (float)(y * scale + offY));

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
            double x, y;
            track.PositionAt(run.DistanceAt(simTime), out x, out y);
            return Map(x, y);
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
            g.Clear(Color.FromArgb(22, 26, 20));
            if (track == null || pts == null) return;

            var topLeft = Map(SatelliteBounds.Left, SatelliteBounds.Top);
            var bottomRight = Map(SatelliteBounds.Right, SatelliteBounds.Bottom);
            var imageBounds = RectangleF.FromLTRB(topLeft.X, topLeft.Y, bottomRight.X, bottomRight.Y);
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            g.DrawImage(satellite, imageBounds);
            using (var tint = new SolidBrush(Color.FromArgb(50, 0, 0, 0)))
                g.FillRectangle(tint, ClientRectangle);

            const float width = 14f;
            using (var outline = new Pen(Color.FromArgb(210, 19, 23, 24), 6f) { LineJoin = LineJoin.Round })
                g.DrawPolygon(outline, pts);
            using (var centerline = new Pen(Color.FromArgb(218, 255, 238, 179), 2f) { LineJoin = LineJoin.Round })
                g.DrawPolygon(centerline, pts);

            DrawStartLine(g, width);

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

            if (!string.IsNullOrEmpty(Banner))
            {
                var r = new RectangleF(Width / 2f - 150, 18, 300, 56);
                using (var br = new SolidBrush(Color.FromArgb(200, 16, 18, 24))) Gfx.FillRound(g, br, r, 12);
                Gfx.Text(g, Banner, Theme.F(26f, FontStyle.Bold), Theme.Fg, r, StringAlignment.Center);
            }
        }

        private void DrawStartLine(Graphics g, float width)
        {
            PointF a = pts[0], b = pts[1];
            float dx = b.X - a.X, dy = b.Y - a.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f) return;
            float nx = -dy / len, ny = dx / len;
            int cells = 6;
            for (int i = 0; i < cells; i++)
            {
                float t0 = -width / 2 + width * i / cells, t1 = -width / 2 + width * (i + 1) / cells;
                var p0 = new PointF(a.X + nx * t0, a.Y + ny * t0);
                var p1 = new PointF(a.X + nx * t1, a.Y + ny * t1);
                using (var pen = new Pen(i % 2 == 0 ? Color.White : Color.Black, 5f)) g.DrawLine(pen, p0, p1);
            }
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
            using (var pen = new Pen(Color.White, 2.2f)) g.DrawEllipse(pen, p.X - 9, p.Y - 9, 18, 18);
            var r = new RectangleF(p.X - 67, p.Y - 33, 134, 18);
            using (var br = new SolidBrush(Color.FromArgb(170, 16, 18, 24))) Gfx.FillRound(g, br, r, 6);
            Gfx.Text(g, label, Theme.F(8.5f, FontStyle.Bold), Color.White, r, StringAlignment.Center);
        }
    }
}
