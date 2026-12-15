using System;
using System.Drawing;

namespace DiamondKartCup.Core
{
    public static class ColorUtil
    {
        public static readonly Color[] Palette =
        {
            Color.FromArgb(232, 56, 56), Color.FromArgb(255, 140, 26), Color.FromArgb(250, 215, 40), Color.FromArgb(60, 200, 90),
            Color.FromArgb(40, 200, 220), Color.FromArgb(60, 110, 240), Color.FromArgb(150, 90, 230), Color.FromArgb(240, 90, 170)
        };

        public static string[] PaletteNames =
            { "Красный", "Оранжевый", "Жёлтый", "Зелёный", "Голубой", "Синий", "Фиолетовый", "Розовый" };

        private static double Lin(double c)
        {
            c /= 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        public static double Luminance(Color c) => 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);

        public static double Contrast(Color a, Color b)
        {
            double l1 = Luminance(a), l2 = Luminance(b);
            if (l1 < l2) { double t = l1; l1 = l2; l2 = t; }
            return (l1 + 0.05) / (l2 + 0.05);
        }

        public static Color FromHsv(double h, double s, double v)
        {
            h = ((h % 360.0) + 360.0) % 360.0;
            double c = v * s, x = c * (1 - Math.Abs((h / 60.0) % 2 - 1)), m = v - c;
            double r, g, b;
            if (h < 60) { r = c; g = x; b = 0; }
            else if (h < 120) { r = x; g = c; b = 0; }
            else if (h < 180) { r = 0; g = c; b = x; }
            else if (h < 240) { r = 0; g = x; b = c; }
            else if (h < 300) { r = x; g = 0; b = c; }
            else { r = c; g = 0; b = x; }
            return Color.FromArgb((int)Math.Round((r + m) * 255), (int)Math.Round((g + m) * 255), (int)Math.Round((b + m) * 255));
        }

        // Цвет соперника: противоположный оттенок; насыщенность и яркость подбираются так, чтобы
        // контраст с цветом игрока был не меньше 3.2 (сначала пробуем самые яркие, «живые» варианты).
        public static Color Opposite(Color c)
        {
            double h = c.GetHue() + 180.0;
            Color best = FromHsv(h, 0.95, 1.0);
            double bestContrast = Contrast(c, best);
            for (double s = 0.95; s >= 0.40; s -= 0.10)
                for (double v = 1.0; v >= 0.30; v -= 0.10)
                {
                    var cand = FromHsv(h, s, v);
                    double k = Contrast(c, cand);
                    if (k >= 3.2) return cand;
                    if (k > bestContrast) { bestContrast = k; best = cand; }
                }
            return best;
        }
    }
}
