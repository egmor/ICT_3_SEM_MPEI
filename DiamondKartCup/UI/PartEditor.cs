using System;
using System.Drawing;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal sealed class PartEditor : Form
    {
        private readonly Label message;
        private readonly Button save;
        private int rowY = 24;
        private TextBox firstField;

        private PartEditor(string title)
        {
            Text = title;
            ClientSize = new Size(640, 620);
            BackColor = Theme.Bg;
            ForeColor = Theme.Fg;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;

            message = Theme.Lbl("", 11, Theme.Bad);
            message.Bounds = new Rectangle(24, 474, 592, 72);
            Controls.Add(message);
            var cancel = Theme.Btn("Отмена", Theme.Card, Theme.Fg);
            cancel.DialogResult = DialogResult.Cancel;
            cancel.Bounds = new Rectangle(24, 558, 168, 42);
            Controls.Add(cancel);
            CancelButton = cancel;
            save = Theme.Btn("Сохранить", Theme.Accent, Theme.Fg);
            save.Bounds = new Rectangle(416, 558, 200, 42);
            Controls.Add(save);
            AcceptButton = save;
        }

        public static CatalogEntry<CombustionSpec> CreateEngine(IWin32Window owner)
        {
            using var editor = new PartEditor("Создать ДВС");
            var name = editor.Field("Название", "Мой ДВС", 28);
            var stroke = editor.Field("Число тактов (2 или 4)", "4", 1, true);
            var displacement = editor.Field("Объём, см³", "250", 3, true);
            var rpm = editor.Field("Макс. обороты, об/мин", "9500", 5, true);
            var compression = editor.Field("Степень сжатия", "10", 5, true, true);
            var tank = editor.Field("Объём бака, л", "1", 5, true, true);
            var turbo = new CheckBox
            {
                Text = "Установить турбонаддув (4 такта)", ForeColor = Theme.Fg, Font = Theme.F(11),
                Bounds = new Rectangle(24, editor.rowY, 592, 34)
            };
            editor.Controls.Add(turbo);
            editor.rowY += 40;
            var pressure = editor.Field("Давление наддува, бар (0,1–2)", "1", 5, true, true);
            var turbineRpm = editor.Field("Обороты турбины (40 000–220 000)", "120000", 6, true);
            pressure.Enabled = turbineRpm.Enabled = false;
            turbo.CheckedChanged += (s, e) => pressure.Enabled = turbineRpm.Enabled = turbo.Checked;

            return editor.Edit(owner, () =>
            {
                var title = ReadName(name);
                int strokeCount = (int)Read(stroke, 2, 4);
                if (strokeCount == 3) throw new FormatException("Введите 2 или 4 такта.");
                var cycle = strokeCount == 2 ? EngineStroke.TwoStroke : EngineStroke.FourStroke;
                if (turbo.Checked && !Limits.TurboAllowed(cycle))
                    throw new FormatException("Для турбонаддува введите 4 такта.");
                int cc = (int)Read(displacement, Limits.MinDisplacement(cycle), Limits.MaxDisplacement(cycle));

                CombustionSpec spec = turbo.Checked
                    ? new TurboCombustionSpec
                    {
                        BoostBar = Read(pressure, 0.1, 2),
                        TurbineRpm = (int)Read(turbineRpm, 40000, 220000)
                    }
                    : new CombustionSpec();
                spec.Stroke = cycle;
                spec.DisplacementCc = cc;
                spec.MaxRpm = (int)Read(rpm, Limits.MinRpm, Limits.MaxRpmFor(cycle, cc));
                spec.CompressionRatio = Read(compression, Limits.MinCompression, Limits.MaxCompressionFor(cycle, turbo.Checked));
                spec.TankLiters = Read(tank, Limits.MinTank, Limits.MaxTank);
                return new CatalogEntry<CombustionSpec>(title, spec, true);
            });
        }

        public static CatalogEntry<ElectricSpec> CreateMotor(IWin32Window owner)
        {
            using var editor = new PartEditor("Создать электродвигатель");
            var name = editor.Field("Название", "Мой электродвигатель", 28);
            var power = editor.Field("Мощность, кВт (3–30)", "15", 5, true, true);
            var battery = editor.Field("Ёмкость, кВт·ч (0,5–5)", "1", 5, true, true);
            var chemistry = editor.Field("Тип батареи", "LiIonNmc", 8);
            var hint = Theme.Lbl("Типы батарей   LeadAcid, LiFePO4, LiIonNmc", 10, Theme.Muted);
            hint.Bounds = new Rectangle(24, editor.rowY, 592, 34);
            editor.Controls.Add(hint);

            return editor.Edit(owner, () =>
            {
                var title = ReadName(name);
                var spec = new ElectricSpec
                {
                    PowerKw = Read(power, Limits.MinMotorKw, Limits.MaxMotorKw),
                    CapacityKwh = Read(battery, Limits.MinCapacityKwh, Limits.MaxCapacityKwh),
                    Chemistry = ReadChemistry(chemistry.Text.Trim())
                };
                if (spec.PowerKw > spec.CapacityKwh * Limits.MaxCRate(spec.Chemistry) + 1e-9)
                    throw new FormatException("Для этой мощности увеличьте ёмкость батареи или смените её тип.");
                return new CatalogEntry<ElectricSpec>(title, spec, true);
            });
        }

        public static CatalogEntry<Pilot> CreatePilot(IWin32Window owner)
        {
            using var editor = new PartEditor("Создать пилота");
            var name = editor.Field("Имя пилота", "Мой пилот", 28);
            var skill = editor.Field("Скорость в поворотах, % (90–99)", "95", 5, true, true);
            var weight = editor.Field("Вес, кг (55–90)", "65", 5, true, true);
            var hint = Theme.Lbl("Гонорар рассчитывается по скорости в поворотах и весу.", 10, Theme.Muted);
            hint.Bounds = new Rectangle(24, editor.rowY, 592, 34);
            editor.Controls.Add(hint);

            return editor.Edit(owner, () =>
            {
                string title = ReadName(name);
                double driving = Read(skill, 90, 99) / 100;
                double mass = Read(weight, 55, 90);
                return new CatalogEntry<Pilot>(title, new Pilot(title, driving, mass, Pilot.SalaryFor(driving, mass)), true);
            });
        }

        private TextBox Field(string caption, string value, int maxLength, bool numeric = false, bool fraction = false)
        {
            var label = Theme.Lbl(caption, 11);
            label.Bounds = new Rectangle(24, rowY, 340, 34);
            Controls.Add(label);

            var field = new TextBox
            {
                Text = value, MaxLength = maxLength, AccessibleName = caption, Tag = caption,
                Bounds = new Rectangle(370, rowY + 4, 246, 30), BackColor = Theme.Card,
                ForeColor = Theme.Fg, Font = Theme.F(12), BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(field);
            firstField ??= field;
            rowY += 46;
            if (numeric)
            {
                string pattern = fraction ? @"\A[0-9]*([.,][0-9]{0,2})?\z" : @"\A[0-9]*\z";
                string previous = value;
                field.TextChanged += (s, e) =>
                {
                    if (Regex.IsMatch(field.Text, pattern))
                    {
                        previous = field.Text;
                        return;
                    }
                    int caret = Math.Clamp(field.SelectionStart - 1, 0, previous.Length);
                    field.Text = previous;
                    field.SelectionStart = caret;
                };
            }
            return field;
        }

        private CatalogEntry<T> Edit<T>(IWin32Window owner, Func<CatalogEntry<T>> read)
        {
            CatalogEntry<T> result = null;
            save.Click += (s, e) =>
            {
                try
                {
                    result = read();
                    DialogResult = DialogResult.OK;
                }
                catch (FormatException error)
                {
                    message.Text = error.Message;
                }
            };
            ActiveControl = firstField;
            return ShowDialog(owner) == DialogResult.OK ? result : null;
        }

        private static string ReadName(TextBox field)
        {
            string name = field.Text.Trim();
            if (name.Length == 0) throw new FormatException("Введите название или имя.");
            return name;
        }

        private static double Read(TextBox field, double min, double max)
        {
            if (!double.TryParse(field.Text.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out double number) || number < min || number > max)
                throw new FormatException($"{field.Tag} — допустимое значение от {min:g} до {max:g}.");
            return number;
        }

        private static BatteryChemistry ReadChemistry(string text)
        {
            foreach (var chemistry in Enum.GetValues<BatteryChemistry>())
                if (string.Equals(chemistry.ToString(), text, StringComparison.OrdinalIgnoreCase))
                    return chemistry;
            throw new FormatException("Введите LeadAcid, LiFePO4 или LiIonNmc.");
        }
    }
}
