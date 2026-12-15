using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace DiamondKartCup.UI
{
    internal static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(8, 8, 8);
        public static readonly Color Panel = Color.FromArgb(20, 20, 20);
        public static readonly Color Card = Color.FromArgb(28, 28, 28);
        public static readonly Color CardHi = Color.FromArgb(43, 43, 43);
        public static readonly Color Line = Color.FromArgb(76, 76, 76);
        public static readonly Color Fg = Color.FromArgb(255, 255, 255);
        public static readonly Color Muted = Color.FromArgb(185, 185, 185);
        public static readonly Color Accent = Color.FromArgb(224, 0, 0);
        public static readonly Color Good = Color.FromArgb(245, 245, 245);
        public static readonly Color Bad = Color.FromArgb(255, 106, 106);
        public static readonly Color Gold = Color.FromArgb(255, 200, 60);

        private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static Font F(float size, FontStyle style = FontStyle.Regular) =>
            new Font("Segoe UI", size, style, GraphicsUnit.Point);

        public static string Money(double v) => string.Format(Ru, "{0:N0} ₽", Math.Round(v));

        public static string Time(double seconds)
        {
            int m = (int)(seconds / 60.0);
            double s = seconds - m * 60.0;
            return m > 0 ? string.Format(Inv, "{0}:{1:00.00}", m, s) : string.Format(Inv, "{0:0.00}", s);
        }

        public static string Num(double v, int decimals) => v.ToString("F" + decimals, Inv);

        public static Label Lbl(string text, float size = 10f, Color? color = null,
            FontStyle style = FontStyle.Regular, ContentAlignment align = ContentAlignment.MiddleLeft)
        {
            return new Label
            {
                Text = text, AutoSize = false, Font = F(size, style), ForeColor = color ?? Fg,
                BackColor = Color.Transparent, TextAlign = align
            };
        }

        public static Button Btn(string text, Color back, Color fore, float size = 11f)
        {
            var b = new Button
            {
                Text = text, FlatStyle = FlatStyle.Flat, BackColor = back, ForeColor = fore,
                Font = F(size, FontStyle.Bold), Cursor = Cursors.Hand, UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(
                Math.Min(255, back.R + 22), Math.Min(255, back.G + 22), Math.Min(255, back.B + 22));
            return b;
        }

        public static ComboBox Combo(params string[] items)
        {
            var c = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat,
                BackColor = CardHi, ForeColor = Fg, Font = F(10f)
            };
            c.Items.AddRange(items);
            return c;
        }
    }

    internal static class Gfx
    {
        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            float d = radius * 2f;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, Brush b, RectangleF r, float radius)
        {
            using (var p = RoundRect(r, radius)) g.FillPath(b, p);
        }

        public static void DrawRound(Graphics g, Pen pen, RectangleF r, float radius)
        {
            using (var p = RoundRect(r, radius)) g.DrawPath(pen, p);
        }

        public static void Text(Graphics g, string s, Font f, Color c, RectangleF r,
            StringAlignment h = StringAlignment.Near, StringAlignment v = StringAlignment.Center, bool wrap = false)
        {
            using (var br = new SolidBrush(c))
            using (var sf = new StringFormat { Alignment = h, LineAlignment = v, Trimming = StringTrimming.EllipsisCharacter })
            {
                if (!wrap) sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(s, f, br, r, sf);
            }
        }
    }
}
