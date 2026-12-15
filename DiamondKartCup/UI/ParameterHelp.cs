using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal static class ParameterHelp
    {
        private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

        public static string Current(SetupEstimate estimate, string priceLabel) =>
            $"{priceLabel}   {Theme.Money(estimate.PartCost)}\r\n" +
            $"Мощность болида   {Number(estimate.PowerKw)} кВт   ·   Круг   {Number(estimate.LapSeconds)} с";

        public static string Change(SetupEstimate current, SetupEstimate candidate, string priceLabel) =>
            $"{priceLabel}   {Theme.Money(candidate.PartCost)} ({Signed(candidate.PartCost - current.PartCost, "#,0")} ₽)\r\n" +
            $"Мощность   {Number(candidate.PowerKw)} кВт ({Signed(candidate.PowerKw - current.PowerKw, "0.00")} кВт)\r\n" +
            $"Время круга   {Number(candidate.LapSeconds)} с ({Signed(candidate.LapSeconds - current.LapSeconds, "0.00")} с)";

        public static void Show(IWin32Window owner, string title, string text)
        {
            using var dialog = new Form
            {
                Text = title, BackColor = Theme.Bg, ClientSize = new Size(590, 480),
                StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false
            };
            var content = new TextBox
            {
                Text = text, ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.None, BackColor = Theme.Card, ForeColor = Theme.Fg,
                Font = Theme.F(11), Bounds = new Rectangle(24, 22, 542, 382)
            };
            var close = Theme.Btn("Закрыть", Theme.Card, Theme.Fg);
            close.Bounds = new Rectangle(410, 424, 156, 38);
            close.DialogResult = DialogResult.OK;
            dialog.Controls.Add(content);
            dialog.Controls.Add(close);
            dialog.AcceptButton = close;
            dialog.CancelButton = close;
            dialog.ActiveControl = close;
            dialog.ShowDialog(owner);
        }

        private static string Number(double value) => value.ToString("0.00", Russian);

        private static string Signed(double value, string format) =>
            value.ToString("+" + format + ";−" + format + ";" + format, Russian);
    }
}
