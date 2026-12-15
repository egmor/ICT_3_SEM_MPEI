using System;
using System.Drawing;
using System.Windows.Forms;

namespace DiamondKartCup.UI
{
    internal sealed class ResultScreen : UserControl
    {
        public event EventHandler MenuRequested;

        public ResultScreen(bool won)
        {
            BackColor = Theme.Bg;
            var title = Theme.Lbl(won ? "Вы выиграли" : "Вы проиграли", 38, Theme.Fg,
                FontStyle.Bold, ContentAlignment.MiddleCenter);
            title.Bounds = new Rectangle(110, 215, 960, 125);
            Controls.Add(title);

            var menu = Theme.Btn("Вернуться в меню", Theme.Accent, Theme.Fg, 15);
            menu.Bounds = new Rectangle(410, 378, 360, 66);
            menu.Click += (s, e) => MenuRequested?.Invoke(this, EventArgs.Empty);
            Controls.Add(menu);
        }
    }
}
