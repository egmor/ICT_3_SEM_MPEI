using System.Drawing;
using System.Windows.Forms;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal sealed class AchievementsForm : Form
    {
        public AchievementsForm(AchievementProgress progress)
        {
            Text = "Достижения";
            BackColor = Theme.Bg;
            ClientSize = new Size(680, 670);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;

            var count = Theme.Lbl($"Открыто {progress.UnlockedCount} из {AchievementProgress.Catalog.Count}", 15,
                Theme.Gold, FontStyle.Bold);
            count.Bounds = new Rectangle(20, 12, 640, 33);
            Controls.Add(count);

            for (int i = 0; i < AchievementProgress.Catalog.Count; i++)
            {
                var achievement = AchievementProgress.Catalog[i];
                bool unlocked = progress.IsUnlocked(achievement.Id);
                var row = new Panel
                {
                    Bounds = new Rectangle(20, 51 + 54 * i, 640, 49),
                    BackColor = Theme.Card
                };
                Controls.Add(row);
                var status = Theme.Lbl(unlocked ? "✓" : "○", 16, unlocked ? Theme.Gold : Theme.Muted,
                    FontStyle.Bold, ContentAlignment.MiddleCenter);
                status.Bounds = new Rectangle(4, 0, 40, 49);
                status.AccessibleName = unlocked ? "Открыто" : "Закрыто";
                row.Controls.Add(status);

                var title = Theme.Lbl(achievement.Name, 11, unlocked ? Theme.Gold : Theme.Fg, FontStyle.Bold);
                title.Bounds = new Rectangle(50, 2, 575, 22);
                row.Controls.Add(title);
                var condition = Theme.Lbl(achievement.Condition, 9.5f, Theme.Muted);
                condition.Bounds = new Rectangle(50, 24, 575, 22);
                row.Controls.Add(condition);
            }

            var close = Theme.Btn("Закрыть", Theme.Card, Theme.Fg);
            close.Bounds = new Rectangle(500, 612, 160, 38);
            close.DialogResult = DialogResult.OK;
            Controls.Add(close);
            AcceptButton = close;
            CancelButton = close;
            ActiveControl = close;
        }
    }
}
