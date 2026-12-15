using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal sealed class CustomRaceForm : Form
    {
        public CustomRaceSettings Settings { get; private set; }

        public CustomRaceForm(CustomRaceSettings previous)
        {
            Text = "Настраиваемая сложность";
            ClientSize = new Size(500, 264);
            BackColor = Theme.Bg;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = MaximizeBox = false;
            ShowInTaskbar = false;

            var player = AddBudget("Ваш бюджет, ₽", 26, previous?.PlayerBudget ?? DifficultyInfo.PlayerBudget(Difficulty.Amateur));
            var opponent = AddBudget("Бюджет соперника, ₽", 78,
                previous?.OpponentBudget ?? DifficultyInfo.OpponentBudget(Difficulty.Amateur));
            var hint = Theme.Lbl("Введите бюджет от 200 000 до 600 000 ₽.", 11, Theme.Muted);
            hint.Bounds = new Rectangle(24, 133, 452, 50);
            Controls.Add(hint);

            var cancel = Theme.Btn("Отмена", Theme.Card, Theme.Fg);
            cancel.Bounds = new Rectangle(24, 194, 150, 44);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);
            CancelButton = cancel;

            var apply = Theme.Btn("Применить", Theme.Accent, Theme.Fg);
            apply.Bounds = new Rectangle(300, 194, 176, 44);
            apply.Click += (s, e) =>
            {
                bool playerValid = CustomRaceSettings.TryReadBudget(player.Text, out int playerBudget);
                bool opponentValid = CustomRaceSettings.TryReadBudget(opponent.Text, out int opponentBudget);
                if (!playerValid || !opponentValid)
                {
                    hint.ForeColor = Theme.Bad;
                    var input = playerValid ? opponent : player;
                    input.Focus();
                    input.SelectAll();
                    return;
                }
                Settings = new CustomRaceSettings(playerBudget, opponentBudget);
                DialogResult = DialogResult.OK;
            };
            Controls.Add(apply);
            AcceptButton = apply;
            ActiveControl = player;
        }

        private TextBox AddBudget(string caption, int y, int budget)
        {
            var label = Theme.Lbl(caption, 11);
            label.Bounds = new Rectangle(24, y, 260, 34);
            Controls.Add(label);
            string previous = budget.ToString(CultureInfo.InvariantCulture);
            var input = new TextBox
            {
                Text = previous, MaxLength = CustomRaceSettings.BudgetDigits, AccessibleName = caption,
                Bounds = new Rectangle(300, y + 4, 176, 30), BackColor = Theme.Card,
                ForeColor = Theme.Fg, Font = Theme.F(12), BorderStyle = BorderStyle.FixedSingle
            };
            input.TextChanged += (s, e) =>
            {
                if (CustomRaceSettings.HasValidBudgetDigits(input.Text))
                {
                    previous = input.Text;
                    return;
                }
                int cursor = input.SelectionStart;
                input.Text = previous;
                input.SelectionStart = Math.Min(cursor, previous.Length);
            };
            Controls.Add(input);
            return input;
        }
    }
}
