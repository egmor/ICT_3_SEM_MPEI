using System;
using System.Drawing;
using System.Drawing.Drawing2D;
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
        private readonly Button cancel;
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
            cancel = Theme.Btn("Отмена", Theme.Card, Theme.Fg);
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
            const string volumeCaption = "Объём, см³";
            const string rpmCaption = "Обороты, об/мин";
            var displacement = editor.Field(volumeCaption, "250", 3, true, out var volumeLabel);
            var rpm = editor.Field(rpmCaption, "9500", 5, true, out var rpmLabel);

            void ShowEngineLimits()
            {
                if (stroke.Text != "2" && stroke.Text != "4")
                {
                    volumeLabel.Text = volumeCaption;
                    rpmLabel.Text = rpmCaption;
                    return;
                }

                var cycle = stroke.Text == "2" ? EngineStroke.TwoStroke : EngineStroke.FourStroke;
                int minVolume = Limits.MinDisplacement(cycle);
                int maxVolume = Limits.MaxDisplacement(cycle);
                volumeLabel.Text = $"{volumeCaption} ({minVolume}–{maxVolume})";
                if (int.TryParse(displacement.Text, out int cc) && cc >= minVolume && cc <= maxVolume)
                {
                    int maxRpm = Limits.MaxRpmFor(cycle, cc);
                    rpmLabel.Text = $"{rpmCaption} ({Limits.MinRpm}–{maxRpm})";
                }
                else
                {
                    rpmLabel.Text = rpmCaption;
                }
            }

            stroke.TextChanged += (s, e) => ShowEngineLimits();
            displacement.TextChanged += (s, e) => ShowEngineLimits();
            ShowEngineLimits();
            var compression = editor.Field("Степень сжатия", "10", 5, true, true, () => 2);
            var tank = editor.Field("Объём бака, л", "1", 4, true, true, () => 1);
            var turbo = new CheckBox
            {
                Text = "Установить турбонаддув (4 такта)", ForeColor = Theme.Fg, Font = Theme.F(11),
                Bounds = new Rectangle(24, editor.rowY, 306, 32)
            };
            editor.Controls.Add(turbo);
            editor.rowY += turbo.Height + 12;
            var pressure = editor.Field("Давление наддува, бар (0,1–2)", "1", 4, true, true, () => 1);
            var turbineRpm = editor.Field("Обороты турбины (40 000–220 000)", "120000", 6, true);
            pressure.Enabled = turbineRpm.Enabled = false;
            turbo.CheckedChanged += (s, e) => pressure.Enabled = turbineRpm.Enabled = turbo.Checked;

            editor.AddHelp(stroke, "Число тактов", PartParameter.Stroke);
            editor.AddHelp(displacement, "Рабочий объём", PartParameter.Displacement);
            editor.AddHelp(rpm, "Обороты двигателя", PartParameter.EngineRpm);
            editor.AddHelp(compression, "Степень сжатия", PartParameter.Compression);
            editor.AddHelp(tank, "Объём бака", PartParameter.FuelTank);
            editor.AddHelp(turbo, "Турбонаддув", PartParameter.Turbo);
            editor.AddHelp(pressure, "Давление наддува", PartParameter.BoostPressure);
            editor.AddHelp(turbineRpm, "Обороты турбины", PartParameter.TurbineRpm);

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
            var chemistryLabel = Theme.Lbl("Тип батареи", 11);
            chemistryLabel.Bounds = new Rectangle(24, editor.rowY, 306, 34);
            editor.Controls.Add(chemistryLabel);
            var chemistry = Theme.Combo("Свинцово-кислотная", "LiFePO₄", "Литий-ионная NMC");
            chemistry.AccessibleName = "Тип батареи";
            chemistry.Bounds = new Rectangle(370, editor.rowY + 4, 246, 34);
            chemistry.SelectedIndex = (int)BatteryChemistry.LiIonNmc;
            editor.Controls.Add(chemistry);

            string Formula(BatteryChemistry type) =>
                $"P ≤ {Limits.MaxCRate(type):g} × ёмкость";
            var hint = Theme.Lbl(
                "Для всех батарей: 3–30 кВт, 0,5–5 кВт·ч.\r\n" +
                "В формулах мощность P в кВт, ёмкость в кВт·ч.\r\n\r\n" +
                "Свинцово-кислотная   ·   Самая дешёвая, но тяжёлая и с низким током разряда. " + Formula(BatteryChemistry.LeadAcid) + ".\r\n\r\n" +
                "LiFePO₄   ·   Средняя цена и масса, самый большой процент доступной ёмкости. Меньше отдаваемой мощности, чем у NMC. " + Formula(BatteryChemistry.LiFePO4) + ".\r\n\r\n" +
                "Литий-ионная NMC   ·   Самая лёгкая и выдерживает наибольший ток. Самая дорогая. " + Formula(BatteryChemistry.LiIonNmc) + ".",
                11, Theme.Muted, align: ContentAlignment.TopLeft);
            hint.Bounds = new Rectangle(24, editor.rowY + 56, 592, 238);
            editor.Controls.Add(hint);

            editor.AddHelp(power, "Мощность электродвигателя", PartParameter.MotorPower);
            editor.AddHelp(battery, "Ёмкость батареи", PartParameter.BatteryCapacity);
            editor.AddHelp(chemistry, "Тип батареи", PartParameter.BatteryType);

            return editor.Edit(owner, () =>
            {
                var title = ReadName(name);
                var spec = new ElectricSpec
                {
                    PowerKw = Read(power, Limits.MinMotorKw, Limits.MaxMotorKw),
                    CapacityKwh = Read(battery, Limits.MinCapacityKwh, Limits.MaxCapacityKwh),
                    Chemistry = (BatteryChemistry)chemistry.SelectedIndex
                };
                if (spec.PowerKw > spec.CapacityKwh * Limits.MaxCRate(spec.Chemistry) + 1e-9)
                    throw new FormatException($"Для этой батареи при ёмкости {spec.CapacityKwh:g} кВт·ч " +
                        $"допустимо до {Math.Min(Limits.MaxMotorKw, spec.CapacityKwh * Limits.MaxCRate(spec.Chemistry)):g} кВт.");
                return new CatalogEntry<ElectricSpec>(title, spec, true);
            });
        }

        public static CatalogEntry<Pilot> CreatePilot(IWin32Window owner, CatalogEntry<Pilot> selected = null)
        {
            using var editor = new PartEditor(selected == null ? "Создать пилота" : "Характеристики пилота");
            var initial = selected?.Value ?? new Pilot("Мой пилот", 88, 65);
            string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
            var name = editor.Field("Имя и фамилия пилота", initial.Name, 28);
            var skill = editor.Field("Повороты (50–99)", Number(initial.Skill), 2, true);
            var launch = editor.Field("Старт (50–99)", Number(initial.LaunchSkill), 2, true);
            var brake = editor.Field("Торможение (50–99)", Number(initial.BrakingSkill), 2, true);
            var weight = editor.Field("Вес, кг (55–90)", Number(initial.WeightKg), 5, true, true);
            var hint = Theme.Lbl("Высокий навык поворотов помогает поддерживать скорость.\r\nТорможение позволяет позже сбросить скорость перед поворотом,\r\nа навык старта даёт преимущество на первых метрах.", 10, Theme.Muted);
            hint.Bounds = new Rectangle(24, editor.rowY, 592, 60);
            editor.Controls.Add(hint);

            editor.AddHelp(skill, "Повороты", PartParameter.Cornering);
            editor.AddHelp(launch, "Старт", PartParameter.Launch);
            editor.AddHelp(brake, "Торможение", PartParameter.Braking);
            editor.AddHelp(weight, "Вес пилота", PartParameter.Weight);

            if (selected != null)
            {
                foreach (Control control in editor.Controls)
                    if (control is TextBox input) input.ReadOnly = true;
                editor.save.Visible = false;
                editor.cancel.Text = "Закрыть";
                editor.AcceptButton = editor.cancel;
                editor.ActiveControl = editor.cancel;
                editor.ShowDialog(owner);
                return null;
            }

            return editor.Edit(owner, () =>
            {
                string title = ReadName(name);
                int driving = (int)Read(skill, Pilot.MinSkillPercent, Pilot.MaxSkillPercent);
                double mass = Read(weight, Pilot.MinWeightKg, Pilot.MaxWeightKg);
                int launching = (int)Read(launch, Pilot.MinSkillPercent, Pilot.MaxSkillPercent);
                int braking = (int)Read(brake, Pilot.MinSkillPercent, Pilot.MaxSkillPercent);
                return new CatalogEntry<Pilot>(title, new Pilot(title, driving, mass, launching, braking), true);
            });
        }

        private void AddHelp(Control field, string caption, PartParameter parameter)
        {
            int y = field is CheckBox ? field.Top + 3 : field.Top + 1;
            var help = Theme.Btn("?", Theme.Gold, Theme.Bg, 10);
            help.Bounds = new Rectangle(332, y, 25, 25);
            using var circle = new GraphicsPath();
            circle.AddEllipse(help.ClientRectangle);
            help.Region = new Region(circle);
            help.AccessibleName = $"Справка. {caption}";
            help.Click += (s, e) => ParameterHelp.Show(this, caption, parameter);
            Controls.Add(help);
        }

        private TextBox Field(string caption, string value, int maxLength, bool numeric = false, bool fraction = false, Func<int> wholeDigits = null)
            => Field(caption, value, maxLength, numeric, out _, fraction, wholeDigits);

        private TextBox Field(string caption, string value, int maxLength, bool numeric, out Label label,
            bool fraction = false, Func<int> wholeDigits = null)
        {
            label = Theme.Lbl(caption, 11);
            label.Bounds = new Rectangle(24, rowY, 306, 34);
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
                string previous = value;
                field.TextChanged += (s, e) =>
                {
                    int digits = wholeDigits?.Invoke() ?? (fraction ? maxLength - 3 : maxLength);
                    string integer = $@"\A[0-9]{{0,{digits}}}";
                    string pattern = integer + (fraction ? @"([.,][0-9]{0,2})?\z" : @"\z");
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

    }
}
