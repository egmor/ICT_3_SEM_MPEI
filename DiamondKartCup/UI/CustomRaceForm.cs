using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal sealed class CustomRaceForm : Form
    {
        private readonly NumericUpDown count;
        private readonly NumericUpDown player;
        private readonly NumericUpDown[] opponents = new NumericUpDown[5];
        private readonly Label[] opponentLabels = new Label[5];

        public RaceRules Rules => new RaceRules((int)player.Value,
            opponents.Take((int)count.Value).Select(input => (int)input.Value).ToArray(), 1);

        public CustomRaceForm(RaceRules previous)
        {
            Text = "Настраиваемая сложность";
            ClientSize = new Size(510, 510);
            BackColor = Theme.Bg;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = MaximizeBox = false;
            ShowInTaskbar = false;

            count = AddInput("Количество соперников", 24, 1, 5, previous?.OpponentBudgets.Count ?? 4, 1).Input;
            player = AddInput("Ваш бюджет, ₽", 72, RaceRules.MinimumBudget, RaceRules.MaximumBudget, previous?.PlayerBudget ?? 505000).Input;
            for (int i = 0; i < opponents.Length; i++)
            {
                int budget = previous != null && i < previous.OpponentBudgets.Count ? previous.OpponentBudgets[i] : 400000;
                (opponents[i], opponentLabels[i]) = AddInput($"Бюджет соперника {i + 1}, ₽", 132 + i * 45,
                    RaceRules.MinimumBudget, RaceRules.MaximumBudget, budget);
            }

            var hint = Theme.Lbl("Цель — 1-е место. Бюджеты от 75 000 до 5 000 000 ₽.", 10, Theme.Muted);
            hint.Bounds = new Rectangle(24, 375, 462, 48);
            Controls.Add(hint);
            var apply = Theme.Btn("Применить", Theme.Accent, Theme.Fg);
            apply.Bounds = new Rectangle(306, 441, 180, 46);
            apply.DialogResult = DialogResult.OK;
            Controls.Add(apply);
            AcceptButton = apply;
            var cancel = Theme.Btn("Отмена", Theme.Card, Theme.Fg);
            cancel.Bounds = new Rectangle(24, 441, 145, 46);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);
            CancelButton = cancel;

            void UpdateFields()
            {
                for (int i = 0; i < opponents.Length; i++)
                    opponentLabels[i].Visible = opponents[i].Visible = i < count.Value;
            }
            count.ValueChanged += (s, e) => UpdateFields();
            UpdateFields();
        }

        private (NumericUpDown Input, Label Caption) AddInput(string caption, int y, int minimum, int maximum, int value, int increment = 1000)
        {
            var label = Theme.Lbl(caption, 11);
            label.Bounds = new Rectangle(24, y, 280, 34);
            Controls.Add(label);
            var input = new NumericUpDown
            {
                Bounds = new Rectangle(306, y + 4, 180, 30), AccessibleName = caption, Font = Theme.F(12),
                Minimum = minimum, Maximum = maximum, Value = value, Increment = increment,
                ThousandsSeparator = increment > 1, BackColor = Theme.Card, ForeColor = Theme.Fg
            };
            Controls.Add(input);
            return (input, label);
        }
    }
}
