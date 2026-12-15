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
        private readonly Label colorCode;
        private readonly int[] customColors = new int[16];
        private Difficulty level;
        private Color selectedColor;
        private RaceRules customRules;
        private readonly Label rulesSummary;

        public event Action<Difficulty, Color, RaceRules> StartRequested;

        public MenuScreen(Difficulty level, Color color, RaceRules previousCustom)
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
            var custom = Theme.Btn("Настраиваемая сложность…", Theme.Card, Theme.Fg, 11);
            custom.Bounds = new Rectangle(885, 440, 265, 48);
            custom.Click += (s, e) =>
            {
                using var dialog = new CustomRaceForm(customRules ?? previousCustom);
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
                customRules = dialog.Rules;
                RefreshRules();
            };
            Controls.Add(custom);

            rulesSummary = AddLabel("", 32, 547, 775, 70, 12, Theme.Muted);

            var start = Theme.Btn("В ГАРАЖ  →", Theme.Accent, Theme.Fg, 15);
            start.Bounds = new Rectangle(840, 540, 310, 70);
            start.Click += (s, e) => StartRequested?.Invoke(this.level, selectedColor, customRules);
            Controls.Add(start);

            this.level = level;
            customRules = previousCustom;
            RefreshRules();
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
            customRules = null;
            RefreshRules();
        }

        private void RefreshRules()
        {
            foreach (var card in cards) card.Selected = customRules == null && card.Level == level;
            var rules = customRules ?? RaceRules.Standard(level);
            string name = customRules == null ? DifficultyInfo.Title(level) : "Настраиваемая сложность";
            string target = rules.TargetPlace == 1 ? "1-е место" : $"топ-{rules.TargetPlace}";
            rulesSummary.Text = $"{name}   ·   Болидов {rules.OpponentBudgets.Count + 1}   ·   Цель — {target}";
        }

        private void SelectColor(Color color)
        {
            selectedColor = color;
            playerSwatch.BackColor = color;
            colorCode.Text = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        }
    }
}
