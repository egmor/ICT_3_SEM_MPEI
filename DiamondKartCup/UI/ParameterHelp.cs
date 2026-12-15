using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal static class ParameterHelp
    {
        public sealed record Section(string Heading, SetupEstimate? Estimate = null, string Error = null);

        public static void Show(IWin32Window owner, string title, string context, SetupEstimate baseline,
            IReadOnlyList<Section> sections)
        {
            using var dialog = new Form
            {
                Text = title, BackColor = Theme.Bg, ClientSize = new Size(560, 416),
                StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false
            };

            AddLabel(dialog, context, 20, 12, 520, 52, Theme.Muted);

            for (int i = 0; i < sections.Count; i++)
            {
                var section = sections[i];
                var panel = new Panel
                {
                    Bounds = new Rectangle(20, 70 + 116 * i, 520, 108),
                    BackColor = Theme.Card
                };
                dialog.Controls.Add(panel);
                AddLabel(panel, section.Heading, 12, 4, 496, 27, Theme.Gold, FontStyle.Bold);
                if (section.Estimate is SetupEstimate candidate)
                {
                    AddMetric("Цена", baseline.PartCost, candidate.PartCost, 32);
                    AddMetric("Мощность", baseline.PowerKw, candidate.PowerKw, 55);
                    AddMetric("Время круга", baseline.LapSeconds, candidate.LapSeconds, 78);
                }
                else
                {
                    AddLabel(panel, section.Error, 12, 32, 496, 68, Theme.Bad);
                }

                void AddMetric(string name, double current, double next, int y)
                {
                    AddLabel(panel, name, 12, y, 148, 22, Theme.Muted);
                    AddLabel(panel, ParameterImpact.Describe(current, next), 160, y, 348, 22, Theme.Fg);
                }
            }

            AddLabel(dialog, $"Значительное — от {ParameterImpact.SignificantPercent}%\r\n" +
                $"Среднее — от {ParameterImpact.ModeratePercent}% до {ParameterImpact.SignificantPercent}% (не включительно)\r\n" +
                $"Незначительное — меньше {ParameterImpact.ModeratePercent}%",
                20, 310, 345, 83, Theme.Muted);

            var close = Theme.Btn("Закрыть", Theme.Card, Theme.Fg);
            close.Bounds = new Rectangle(398, 354, 142, 39);
            close.DialogResult = DialogResult.OK;
            dialog.Controls.Add(close);
            dialog.AcceptButton = close;
            dialog.CancelButton = close;
            dialog.ActiveControl = close;
            dialog.ShowDialog(owner);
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
