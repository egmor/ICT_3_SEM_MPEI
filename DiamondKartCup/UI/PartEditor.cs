using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal sealed class PartEditor : Form
    {
        private readonly record struct FieldChange(Control Field, string Value);
        private readonly record struct HelpOption(string Caption, FieldChange Change);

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

        public static CatalogEntry<CombustionSpec> CreateEngine(IWin32Window owner, Func<CombustionSpec, SetupEstimate> estimate,
            string setup, CatalogEntry<CombustionSpec> selected = null)
        {
            using var editor = new PartEditor(selected == null ? "Создать ДВС" : "Параметры ДВС");
            var initial = selected?.Value ?? new CombustionSpec
            {
                Stroke = EngineStroke.FourStroke, DisplacementCc = 250, MaxRpm = 9500, CompressionRatio = 10, TankLiters = 1
            };
            var initialTurbo = initial as TurboCombustionSpec;
            var name = editor.Field("Название", selected?.Name ?? "Мой ДВС", 28);
            var stroke = editor.Field("Число тактов (2 или 4)", initial.Stroke == EngineStroke.TwoStroke ? "2" : "4", 1, true);
            const string volumeCaption = "Объём, см³";
            const string rpmCaption = "Обороты, об/мин";
            var displacement = editor.Field(volumeCaption, InputNumber(initial.DisplacementCc), 3, true, out var volumeLabel);
            var rpm = editor.Field(rpmCaption, InputNumber(initial.MaxRpm), 5, true, out var rpmLabel);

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
            var compression = editor.Field("Степень сжатия", InputNumber(initial.CompressionRatio), 5, true, true, () => 2);
            var tank = editor.Field("Объём бака, л", InputNumber(initial.TankLiters), 4, true, true, () => 1);
            var turbo = new CheckBox
            {
                Text = "Установить турбонаддув (4 такта)", ForeColor = Theme.Fg, Font = Theme.F(11),
                Checked = initialTurbo != null,
                Bounds = new Rectangle(24, editor.rowY, 306, 32)
            };
            editor.Controls.Add(turbo);
            editor.rowY += turbo.Height + 12;
            var pressure = editor.Field("Давление наддува, бар (0,1–2)", InputNumber(initialTurbo?.BoostBar ?? 1), 4, true, true, () => 1);
            var turbineRpm = editor.Field("Обороты турбины (40 000–220 000)", InputNumber(initialTurbo?.TurbineRpm ?? 120000), 6, true);
            pressure.Enabled = turbineRpm.Enabled = turbo.Checked;
            turbo.CheckedChanged += (s, e) => pressure.Enabled = turbineRpm.Enabled = turbo.Checked;

            CombustionSpec ReadSetup(FieldChange change)
            {
                int strokeCount = (int)Read(stroke, 2, 4, change);
                if (strokeCount == 3) throw new FormatException("Введите 2 или 4 такта.");
                var cycle = strokeCount == 2 ? EngineStroke.TwoStroke : EngineStroke.FourStroke;
                bool boosted = change.Field == turbo ? change.Value == "1" : turbo.Checked;
                if (boosted && !Limits.TurboAllowed(cycle))
                    throw new FormatException("Для турбонаддува введите 4 такта.");
                int cc = (int)Read(displacement, Limits.MinDisplacement(cycle), Limits.MaxDisplacement(cycle), change);

                CombustionSpec spec = boosted
                    ? new TurboCombustionSpec
                    {
                        BoostBar = Read(pressure, 0.1, 2, change),
                        TurbineRpm = (int)Read(turbineRpm, 40000, 220000, change)
                    }
                    : new CombustionSpec();
                spec.Stroke = cycle;
                spec.DisplacementCc = cc;
                spec.MaxRpm = (int)Read(rpm, Limits.MinRpm, Limits.MaxRpmFor(cycle, cc), change);
                spec.CompressionRatio = Read(compression, Limits.MinCompression, Limits.MaxCompressionFor(cycle, boosted), change);
                spec.TankLiters = Read(tank, Limits.MinTank, Limits.MaxTank, change);
                return spec;
            }

            SetupEstimate Calculate(FieldChange change) => estimate(ReadSetup(change));
            editor.AddHelp(stroke, "Число тактов",
                setup, Calculate, () => new[] { stroke.Text == "2"
                    ? new HelpOption("При переходе на 4 такта", new FieldChange(stroke, "4"))
                    : new HelpOption("При переходе на 2 такта", new FieldChange(stroke, "2")) });
            editor.AddNumericHelp(displacement, "Рабочий объём", 25, "см³",
                setup, Calculate);
            editor.AddNumericHelp(rpm, "Обороты двигателя", 500, "об/мин",
                setup, Calculate);
            editor.AddNumericHelp(compression, "Степень сжатия", 0.5, "",
                setup, Calculate);
            editor.AddNumericHelp(tank, "Объём бака", 0.5, "л",
                setup, Calculate);
            editor.AddHelp(turbo, "Турбонаддув",
                setup, Calculate, () => new[] { turbo.Checked
                    ? new HelpOption("При выключении", new FieldChange(turbo, "0"))
                    : new HelpOption("При включении", new FieldChange(turbo, "1")) });
            editor.AddNumericHelp(pressure, "Давление наддува", 0.1, "бар",
                setup, Calculate, () => turbo.Checked);
            editor.AddNumericHelp(turbineRpm, "Обороты турбины", 10000, "об/мин",
                setup, Calculate, () => turbo.Checked);

            return editor.Edit(owner, () => new CatalogEntry<CombustionSpec>(ReadName(name), ReadSetup(default), true),
                selected != null);
        }

        public static CatalogEntry<ElectricSpec> CreateMotor(IWin32Window owner, Func<ElectricSpec, SetupEstimate> estimate,
            string setup, CatalogEntry<ElectricSpec> selected = null)
        {
            using var editor = new PartEditor(selected == null ? "Создать электродвигатель" : "Параметры электродвигателя");
            var initial = selected?.Value ?? new ElectricSpec
            {
                PowerKw = 15, CapacityKwh = 1, Chemistry = BatteryChemistry.LiIonNmc
            };
            var name = editor.Field("Название", selected?.Name ?? "Мой электродвигатель", 28);
            var power = editor.Field("Мощность, кВт (3–30)", InputNumber(initial.PowerKw), 5, true, true);
            var battery = editor.Field("Ёмкость, кВт·ч (0,5–5)", InputNumber(initial.CapacityKwh), 5, true, true);
            var chemistryLabel = Theme.Lbl("Тип батареи", 11);
            chemistryLabel.Bounds = new Rectangle(24, editor.rowY, 340, 34);
            editor.Controls.Add(chemistryLabel);
            var chemistry = Theme.Combo("Свинцово-кислотная", "LiFePO₄", "Литий-ионная NMC");
            chemistry.AccessibleName = "Тип батареи";
            chemistry.Bounds = new Rectangle(370, editor.rowY + 4, 246, 34);
            chemistry.SelectedIndex = (int)initial.Chemistry;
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

            ElectricSpec ReadSetup(FieldChange change)
            {
                var spec = new ElectricSpec
                {
                    PowerKw = Read(power, Limits.MinMotorKw, Limits.MaxMotorKw, change),
                    CapacityKwh = Read(battery, Limits.MinCapacityKwh, Limits.MaxCapacityKwh, change),
                    Chemistry = (BatteryChemistry)(change.Field == chemistry
                        ? int.Parse(change.Value, CultureInfo.InvariantCulture)
                        : chemistry.SelectedIndex)
                };
                if (spec.PowerKw > spec.CapacityKwh * Limits.MaxCRate(spec.Chemistry) + 1e-9)
                    throw new FormatException($"При этой ёмкости батарея поддерживает до " +
                        $"{Math.Min(Limits.MaxMotorKw, spec.CapacityKwh * Limits.MaxCRate(spec.Chemistry)):g} кВт. " +
                        "Увеличьте ёмкость или смените тип батареи.");
                return spec;
            }

            SetupEstimate Calculate(FieldChange change) => estimate(ReadSetup(change));
            editor.AddNumericHelp(power, "Мощность электродвигателя", 1, "кВт",
                setup, Calculate);
            editor.AddNumericHelp(battery, "Ёмкость батареи", 0.1, "кВт·ч",
                setup, Calculate);
            editor.AddHelp(chemistry, "Тип батареи",
                setup, Calculate, () =>
                {
                    var options = new HelpOption[chemistry.Items.Count - 1];
                    int next = 0;
                    for (int i = 0; i < chemistry.Items.Count; i++)
                        if (i != chemistry.SelectedIndex)
                            options[next++] = new HelpOption(chemistry.Items[i].ToString(), new FieldChange(chemistry, InputNumber(i)));
                    return options;
                });

            return editor.Edit(owner, () => new CatalogEntry<ElectricSpec>(ReadName(name), ReadSetup(default), true),
                selected != null);
        }

        public static CatalogEntry<Pilot> CreatePilot(IWin32Window owner, Func<Pilot, SetupEstimate> estimate,
            string setup, CatalogEntry<Pilot> selected = null)
        {
            using var editor = new PartEditor(selected == null ? "Создать пилота" : "Характеристики пилота");
            var initial = selected?.Value ?? new Pilot("Мой пилот", 88, 65);
            var name = editor.Field("Имя и фамилия пилота", initial.Name, 28);
            var skill = editor.Field("Повороты (50–99)", InputNumber(initial.Skill), 2, true);
            var launch = editor.Field("Старт (50–99)", InputNumber(initial.LaunchSkill), 2, true);
            var brake = editor.Field("Торможение (50–99)", InputNumber(initial.BrakingSkill), 2, true);
            var weight = editor.Field("Вес, кг (55–90)", InputNumber(initial.WeightKg), 5, true, true);
            var hint = Theme.Lbl("Высокий навык поворотов помогает поддерживать скорость.\r\nТорможение позволяет позже сбросить скорость перед поворотом,\r\nа навык старта даёт преимущество на первых метрах.", 10, Theme.Muted);
            hint.Bounds = new Rectangle(24, editor.rowY, 592, 60);
            editor.Controls.Add(hint);

            Pilot ReadSetup(string pilotName, FieldChange change) => new Pilot(pilotName,
                (int)Read(skill, Pilot.MinSkillPercent, Pilot.MaxSkillPercent, change),
                Read(weight, Pilot.MinWeightKg, Pilot.MaxWeightKg, change),
                (int)Read(launch, Pilot.MinSkillPercent, Pilot.MaxSkillPercent, change),
                (int)Read(brake, Pilot.MinSkillPercent, Pilot.MaxSkillPercent, change));

            SetupEstimate Calculate(FieldChange change) => estimate(ReadSetup(name.Text, change));
            editor.AddNumericHelp(skill, "Повороты", 1, "",
                setup, Calculate);
            editor.AddNumericHelp(launch, "Старт", 5, "",
                setup, Calculate);
            editor.AddNumericHelp(brake, "Торможение", 5, "",
                setup, Calculate);
            editor.AddNumericHelp(weight, "Вес пилота", 5, "кг",
                setup, Calculate);

            return editor.Edit(owner, () => new CatalogEntry<Pilot>(name.Text.Trim(), ReadSetup(ReadName(name), default), true), selected != null);
        }

        private void AddNumericHelp(TextBox field, string caption, double step, string unit,
            string setup, Func<FieldChange, SetupEstimate> calculate,
            Func<bool> active = null)
        {
            AddHelp(field, caption, setup, calculate, () =>
            {
                double current = Read(field, double.MinValue, double.MaxValue);
                string suffix = unit.Length == 0 ? "" : " " + unit;
                HelpOption Option(string direction, double value) => new HelpOption(
                    $"{direction} (до {value:g}{suffix})", new FieldChange(field, InputNumber(value)));
                return new[] { Option("При уменьшении", current - step), Option("При увеличении", current + step) };
            }, active);
        }

        private void AddHelp(Control field, string caption, string setup,
            Func<FieldChange, SetupEstimate> calculate, Func<HelpOption[]> options, Func<bool> active = null)
        {
            int y = field is CheckBox ? field.Top + 3 : field.Top + 1;
            var help = Theme.Btn("?", Theme.Gold, Theme.Bg, 10);
            help.Bounds = new Rectangle(332, y, 25, 25);
            using (var circle = new GraphicsPath())
            {
                circle.AddEllipse(help.ClientRectangle);
                help.Region = new Region(circle);
            }
            help.AccessibleName = $"Справка. {caption}";
            help.Click += (s, e) =>
            {
                if (active != null && !active())
                {
                    ParameterHelp.Show(this, caption, "Для расчёта включите турбонаддув.", default,
                        System.Array.Empty<ParameterHelp.Section>());
                    return;
                }

                try
                {
                    var baseline = calculate(default);
                    var sections = new List<ParameterHelp.Section>();
                    foreach (var option in options())
                    {
                        try
                        {
                            sections.Add(new ParameterHelp.Section(option.Caption, calculate(option.Change)));
                        }
                        catch (FormatException error)
                        {
                            sections.Add(new ParameterHelp.Section(option.Caption, Error: error.Message));
                        }
                    }
                    ParameterHelp.Show(this, caption, $"Расчёт для {setup}.", baseline, sections);
                }
                catch (FormatException error)
                {
                    ParameterHelp.Show(this, caption, error.Message, default, System.Array.Empty<ParameterHelp.Section>());
                }
            };
            Controls.Add(help);
        }

        private static string InputNumber(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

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

        private CatalogEntry<T> Edit<T>(IWin32Window owner, Func<CatalogEntry<T>> read, bool readOnly)
        {
            if (readOnly)
            {
                foreach (Control control in Controls)
                {
                    if (control is TextBox input) input.ReadOnly = true;
                    if (control is CheckBox or ComboBox) control.Enabled = false;
                }
                save.Visible = false;
                cancel.Text = "Закрыть";
                AcceptButton = cancel;
                ActiveControl = cancel;
                ShowDialog(owner);
                return null;
            }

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

        private static double Read(TextBox field, double min, double max, FieldChange change = default)
        {
            string text = change.Field == field ? change.Value : field.Text;
            if (!double.TryParse(text.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out double number) || number < min || number > max)
                throw new FormatException($"{field.Tag} — допустимое значение от {min:g} до {max:g}.");
            return number;
        }

    }
}
