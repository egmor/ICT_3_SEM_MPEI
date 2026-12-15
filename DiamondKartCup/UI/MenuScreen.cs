using System;
using System.Drawing;
using System.Windows.Forms;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal sealed class MenuScreen : UserControl
    {
        private readonly DifficultyCard[] cards;
        private readonly Panel playerSwatch;
        private readonly Panel rivalSwatch;
        private readonly Label colorCode;
        private readonly int[] customColors = new int[16];
        private Difficulty level;
        private Color selectedColor;

        public event Action<Difficulty, Color> StartRequested;
        public event EventHandler InfoRequested;

        public MenuScreen(Difficulty level, Color color)
        {
            BackColor = Theme.Bg;
            DoubleBuffered = true;

            var title = Theme.Lbl("DIAMOND KART CUP", 32, Theme.Fg, FontStyle.Bold, ContentAlignment.MiddleCenter);
            title.Bounds = new Rectangle(30, 28, 568, 64);
            title.BackColor = Theme.Accent;
            Controls.Add(title);

            AddLabel("Соберите болид, выберите пилота и выиграйте заезд.", 32, 102, 1080, 34, 12, Theme.Muted);
            AddLabel("СЛОЖНОСТЬ", 32, 153, 310, 26, 11, Theme.Fg);

            var levels = Enum.GetValues<Difficulty>();
            cards = new DifficultyCard[levels.Length];
            for (int i = 0; i < levels.Length; i++)
            {
                var card = new DifficultyCard(levels[i]) { Bounds = new Rectangle(30 + i * 284, 188, 268, 184) };
                card.Click += (s, e) => SelectLevel(card.Level);
                cards[i] = card;
                Controls.Add(card);
            }

            AddLabel("ЦВЕТ ВАШЕГО БОЛИДА", 32, 408, 310, 26, 11, Theme.Fg);
            for (int i = 0; i < ColorUtil.Palette.Length; i++)
            {
                Color paletteColor = ColorUtil.Palette[i];
                var swatch = Theme.Btn("", paletteColor, Theme.Fg);
                swatch.Bounds = new Rectangle(32 + i * 42, 448, 34, 36);
                swatch.AccessibleName = ColorUtil.PaletteNames[i];
                swatch.Click += (s, e) => SelectColor(paletteColor);
                Controls.Add(swatch);
            }

            var picker = Theme.Btn("Выбрать любой цвет…", Theme.Card, Theme.Fg);
            picker.Bounds = new Rectangle(384, 444, 250, 44);
            picker.Click += (s, e) =>
            {
                using var dialog = new ColorDialog
                {
                    Color = selectedColor, FullOpen = true, AnyColor = true, CustomColors = customColors
                };
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
                dialog.CustomColors.CopyTo(customColors, 0);
                SelectColor(dialog.Color);
            };
            Controls.Add(picker);

            AddLabel("ВАШ БОЛИД", 714, 408, 160, 26, 11, Theme.Fg);
            playerSwatch = AddSwatch(714);
            colorCode = AddLabel("", 762, 446, 100, 38, 11, Theme.Fg);
            AddLabel("СОПЕРНИК", 932, 408, 160, 26, 11, Theme.Fg);
            rivalSwatch = AddSwatch(932);

            AddLabel("В гараже можно установить ДВС или электродвигатель,\r\nсобрать гибрид и посмотреть прогноз круга.",
                32, 547, 700, 70, 12, Theme.Muted);

            var start = Theme.Btn("В ГАРАЖ  →", Theme.Accent, Theme.Fg, 15);
            start.Bounds = new Rectangle(840, 540, 310, 70);
            start.Click += (s, e) => StartRequested?.Invoke(this.level, selectedColor);
            Controls.Add(start);

            var info = Theme.Btn("Что такое «алмаз смерти»?", Theme.Card, Theme.Fg, 11);
            info.Bounds = new Rectangle(840, 624, 310, 44);
            info.Click += (s, e) => InfoRequested?.Invoke(this, EventArgs.Empty);
            Controls.Add(info);

            SelectLevel(level);
            SelectColor(color);
        }

        private Label AddLabel(string text, int x, int y, int width, int height, float size, Color color)
        {
            var label = Theme.Lbl(text, size, color);
            label.Bounds = new Rectangle(x, y, width, height);
            Controls.Add(label);
            return label;
        }

        private Panel AddSwatch(int x)
        {
            var panel = new Panel { Bounds = new Rectangle(x, 446, 38, 38), BorderStyle = BorderStyle.FixedSingle };
            Controls.Add(panel);
            return panel;
        }

        private void SelectLevel(Difficulty selected)
        {
            level = selected;
            foreach (var card in cards) card.Selected = card.Level == selected;
        }

        private void SelectColor(Color color)
        {
            selectedColor = color;
            playerSwatch.BackColor = color;
            rivalSwatch.BackColor = ColorUtil.Opposite(color);
            colorCode.Text = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        }
    }
}
