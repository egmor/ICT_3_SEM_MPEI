using System.Drawing;
using System.Windows.Forms;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal static class ParameterHelp
    {
        private static readonly Color[] FavorableColors =
        {
            Color.FromArgb(184, 246, 193),
            Color.FromArgb(104, 224, 148),
            Color.FromArgb(49, 196, 141)
        };

        private static readonly Color[] UnfavorableColors =
        {
            Color.FromArgb(255, 192, 192),
            Color.FromArgb(255, 137, 142),
            Color.FromArgb(255, 95, 101)
        };

        public static void Show(IWin32Window owner, string title, PartParameter parameter)
        {
            var sections = ParameterExamples.For(parameter);
            using var dialog = new Form
            {
                Text = title, BackColor = Theme.Bg, ClientSize = new Size(560, 354),
                StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false
            };

            for (int i = 0; i < sections.Length; i++)
            {
                var section = sections[i];
                var panel = new Panel
                {
                    Bounds = new Rectangle(20, 20 + 116 * i, 520, 108),
                    BackColor = Theme.Card
                };
                dialog.Controls.Add(panel);
                AddLabel(panel, section.Heading, 12, 4, 496, 27, Theme.Gold, FontStyle.Bold);
                AddMetric("Цена", section.Before.PartCost, section.After.PartCost, 32);
                AddMetric("Мощность", section.Before.PowerKw, section.After.PowerKw, 55, higherIsBetter: true);
                AddMetric("Время круга", section.Before.LapSeconds, section.After.LapSeconds, 78);

                void AddMetric(string name, double current, double next, int y, bool higherIsBetter = false)
                {
                    AddLabel(panel, name, 12, y, 148, 22, Theme.Muted);
                    var impact = ParameterImpact.Compare(current, next);
                    AddLabel(panel, impact.Description, 160, y, 348, 22, ImpactColor(impact, higherIsBetter));
                }
            }

            AddLabel(dialog, $"Значительное — от {ParameterImpact.SignificantPercent}%\r\n" +
                $"Среднее — от {ParameterImpact.ModeratePercent}% до {ParameterImpact.SignificantPercent}% (не включительно)\r\n" +
                $"Незначительное — меньше {ParameterImpact.ModeratePercent}%",
                20, 257, 345, 78, Theme.Muted);

            var close = Theme.Btn("Закрыть", Theme.Card, Theme.Fg);
            close.Bounds = new Rectangle(398, 295, 142, 39);
            close.DialogResult = DialogResult.OK;
            dialog.Controls.Add(close);
            dialog.AcceptButton = close;
            dialog.CancelButton = close;
            dialog.ActiveControl = close;
            dialog.ShowDialog(owner);
        }

        private static Color ImpactColor(ParameterImpact impact, bool higherIsBetter)
        {
            if (impact.Magnitude == ImpactMagnitude.None) return Theme.Fg;

            var palette = impact.Increased == higherIsBetter ? FavorableColors : UnfavorableColors;
            return palette[(int)impact.Magnitude - 1];
        }

        private static void AddLabel(Control parent, string text, int x, int y, int width, int height,
            Color color, FontStyle style = FontStyle.Regular)
        {
            var label = Theme.Lbl(text, 10, color, style);
            label.Bounds = new Rectangle(x, y, width, height);
            parent.Controls.Add(label);
        }
    }
}
