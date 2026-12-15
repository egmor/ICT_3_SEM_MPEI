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
            Gfx.Text(g, "Бюджет лидера сетки", Theme.F(9f), Theme.Muted, new RectangleF(16, 132, Width - 32, 18));
            Gfx.Text(g, Theme.Money(RaceRules.Standard(Level).OpponentBudgets[0]), Theme.F(13f, FontStyle.Bold), Theme.Bad, new RectangleF(16, 148, Width - 32, 26));
        }
    }

    internal sealed class TrackView : CanvasControl
    {
        private readonly Bitmap map = LoadMap();
        private RectangleF imageBounds;
        private Track track;
        private RaceEntry[] grid;
        private double simTime;
        public string Banner { get; set; }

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

        public void Setup(Track raceTrack, RaceEntry[] raceGrid)
        {
            track = raceTrack;
            grid = raceGrid;
            Relayout();
        }

        private void Relayout()
        {
            if (track == null || Width <= 0 || Height <= 0) return;
            float scale = Math.Min((float)Width / map.Width, (float)Height / map.Height);
            float width = map.Width * scale;
            float height = map.Height * scale;
            imageBounds = new RectangleF((Width - width) / 2, (Height - height) / 2, width, height);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Relayout();
        }

        public double SimTime
        {
            set
            {
                simTime = value;
                Invalidate();
            }
        }

        private PointF Where(RaceEntry entry)
        {
            var point = SochiMap.PositionAt(entry.Run.DistanceAt(simTime) / track.Length);
            return new PointF(imageBounds.Left + point.X * imageBounds.Width / map.Width,
                imageBounds.Top + point.Y * imageBounds.Height / map.Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Color.White);
            if (grid == null || imageBounds.IsEmpty) return;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(map, imageBounds);

            // У совпавших на схеме болидов цветные маркеры сдвигаются только при отрисовке.
            var drawn = new List<PointF>(grid.Length);
            foreach (var entry in grid)
            {
                PointF position = Where(entry);
                while (drawn.Exists(p => Math.Abs(p.X - position.X) < 15 && Math.Abs(p.Y - position.Y) < 15))
                    position.Y += 15;
                drawn.Add(position);
                DrawCar(g, position, entry.Color, entry.IsPlayer);
            }

            if (!string.IsNullOrEmpty(Banner))
            {
                var r = new RectangleF(Width / 2f - 150, 18, 300, 56);
                using var background = new SolidBrush(Color.FromArgb(200, 16, 18, 24));
                using var font = Theme.F(26f, FontStyle.Bold);
                Gfx.FillRound(g, background, r, 12);
                Gfx.Text(g, Banner, font, Theme.Fg, r, StringAlignment.Center);
            }
        }

        private static void DrawCar(Graphics g, PointF point, Color color, bool player)
        {
            float radius = player ? 9 : 7;
            var bounds = new RectangleF(point.X - radius, point.Y - radius, radius * 2, radius * 2);
            using var fill = new SolidBrush(color);
            using var border = new Pen(Color.FromArgb(32, 36, 40), 3.5f);
            using var rim = new Pen(Color.White, 1.4f);
            g.FillEllipse(fill, bounds);
            g.DrawEllipse(border, bounds);
            g.DrawEllipse(rim, bounds);
        }
    }
}
