using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal sealed class GarageScreen : UserControl
    {
        private readonly GameSession session;
        private readonly Workshop workshop;
        private readonly Label title;
        private readonly Label summary;
        private readonly Button back;
        private Panel page;
        private CatalogEntry<CombustionSpec> engine;
        private CatalogEntry<ElectricSpec> motor;
        private CatalogEntry<Pilot> pilot;
        private bool useEngine = true;
        private bool useMotor = true;

        public event EventHandler BackRequested;
        public event EventHandler RaceRequested;

        public GarageScreen(GameSession session, Workshop workshop)
        {
            this.session = session;
            this.workshop = workshop;
            engine = workshop.Engines[0];
            motor = workshop.Motors[0];
            pilot = workshop.Pilots[2];
            BackColor = Theme.Bg;

            title = AddLabel(this, "", 30, 28, 900, 58, 28, Theme.Fg, FontStyle.Bold);
            summary = AddLabel(this, "", 32, 96, 1116, 42, 12);
            back = AddButton(this, "←  В меню", 970, 38, 180, 40, Theme.Card, () =>
            {
                if (backToMenu) BackRequested?.Invoke(this, EventArgs.Empty);
                else ShowHome();
            });
            ShowHome();
        }

        private bool backToMenu;

        private void OpenPage(string caption, bool home = false)
        {
            if (page != null)
            {
                Controls.Remove(page);
                page.Dispose();
            }
            title.Text = caption;
            backToMenu = home;
            back.Text = home ? "←  В меню" : "←  В гараж";
            page = new Panel { Bounds = new Rectangle(30, 154, 1120, 550), BackColor = Theme.Bg };
            Controls.Add(page);
            UpdateSummary();
        }

        private void UpdateSummary()
        {
            string drive = useEngine && useMotor ? engine.Name + " + " + motor.Name
                : (useEngine ? engine.Name : motor.Name);
            summary.Text = $"Установлено   {drive}     ·     Бюджет   {Theme.Money(session.PlayerBudget)}";
        }

        private int RemainingBudget => session.PlayerBudget - BuildConfig(null).PowertrainCost;
        private bool CanPrepare => RemainingBudget >= Pilot.MinimumSalary;

        private void ShowHome()
        {
            OpenPage("ГАРАЖ", true);
            AddButton(page, "ДВС", 140, 36, 390, 96, Color.FromArgb(249, 201, 62), ShowEngines, 20, Theme.Bg, cornerRadius: 22);
            AddButton(page, "Электродвигатель", 590, 36, 390, 96, Color.FromArgb(114, 204, 248), ShowMotors, 20, Theme.Bg, cornerRadius: 22);
            page.Paint += (sender, e) =>
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using var pen = new Pen(Theme.Muted, 7)
                {
                    EndCap = System.Drawing.Drawing2D.LineCap.ArrowAnchor
                };
                e.Graphics.DrawLine(pen, 335, 145, 480, 216);
                e.Graphics.DrawLine(pen, 785, 145, 640, 216);
            };
            AddButton(page, "Гибрид", 365, 232, 390, 96, Color.FromArgb(106, 218, 152), ShowHybrid, 20, Theme.Bg, cornerRadius: 22);
            var prep = AddButton(page, "Подготовка к гонке", 680, 432, 420, 66, Theme.Accent, ShowPreparation, 17);
            prep.Enabled = CanPrepare;
            string budget = CanPrepare
                ? $"На пилота осталось {Theme.Money(RemainingBudget)}"
                : $"Для подготовки оставьте на пилота минимум {Theme.Money(Pilot.MinimumSalary)}.";
            AddLabel(page, budget, 490, 374, 610, 44, 12, CanPrepare ? Theme.Muted : Theme.Bad,
                align: ContentAlignment.MiddleRight);
        }

        private void ShowEngines()
        {
            OpenPage("ДВС");
            CatalogEntry<CombustionSpec> OpenEditor(CatalogEntry<CombustionSpec> selected = null)
            {
                bool hybrid = useEngine && useMotor;
                string setup = hybrid ? $"гибрида с мотором «{motor.Name}» и пилотом {pilot.Name}" : $"ДВС и пилота {pilot.Name}";
                SetupEstimate Estimate(CombustionSpec spec)
                {
                    var kart = new KartConfig { Ice = spec, Motor = hybrid ? motor.Value : null, Pilot = pilot.Value };
                    return SetupEstimate.For(kart, session.Track, kart.IceCost);
                }
                return PartEditor.CreateEngine(FindForm(), Estimate, setup, selected);
            }
            ShowCatalog(workshop.Engines, engine, EngineDetails, EngineModel.Cost, entry =>
            {
                engine = entry;
                useEngine = true;
                useMotor = false;
                UpdateSummary();
            }, () => OpenEditor(), entry => OpenEditor(entry), "Создать ДВС", "Установить ДВС");
        }

        private void ShowMotors()
        {
            OpenPage("ЭЛЕКТРОДВИГАТЕЛЬ");
            CatalogEntry<ElectricSpec> OpenEditor(CatalogEntry<ElectricSpec> selected = null)
            {
                bool hybrid = useEngine && useMotor;
                string setup = hybrid ? $"гибрида с ДВС «{engine.Name}» и пилотом {pilot.Name}" : $"электроболида с пилотом {pilot.Name}";
                SetupEstimate Estimate(ElectricSpec spec)
                {
                    var kart = new KartConfig { Ice = hybrid ? engine.Value : null, Motor = spec, Pilot = pilot.Value };
                    return SetupEstimate.For(kart, session.Track, kart.MotorCost);
                }
                return PartEditor.CreateMotor(FindForm(), Estimate, setup, selected);
            }
            ShowCatalog(workshop.Motors, motor, MotorDetails, MotorModel.Cost, entry =>
            {
                motor = entry;
                useEngine = false;
                useMotor = true;
                UpdateSummary();
            }, () => OpenEditor(), entry => OpenEditor(entry), "Создать электродвигатель", "Установить электродвигатель");
        }

        private void ShowCatalog<T>(List<CatalogEntry<T>> entries, CatalogEntry<T> selected,
            Func<T, string> describe, Func<T, int> price, Action<CatalogEntry<T>> install, Func<CatalogEntry<T>> create,
            Action<CatalogEntry<T>> inspect, string createText, string installText)
        {
            var list = CatalogList(entries, selected, price);
            var details = AddLabel(page, "", 462, 16, 630, 288, 15, Theme.Fg, align: ContentAlignment.TopLeft);
            var feedback = AddLabel(page, "", 462, 392, 630, 52, 12, Theme.Fg);
            void RefreshDetails()
            {
                var entry = (CatalogEntry<T>)list.SelectedItem;
                details.ForeColor = entry.CreatedByPlayer ? Theme.Gold : Theme.Fg;
                details.Text = entry.Name + "\r\n\r\n" + describe(entry.Value);
                feedback.Text = "";
            }
            list.SelectedIndexChanged += (s, e) => RefreshDetails();
            RefreshDetails();
            AddButton(page, "Параметры и подсказки", 462, 318, 315, 48, Theme.Card,
                () => inspect((CatalogEntry<T>)list.SelectedItem));
            AddButton(page, createText, 0, 456, 420, 55, Theme.Card, () => AddCreated(entries, list, create));
            AddButton(page, installText, 462, 456, 630, 55, Theme.Accent, () =>
            {
                install((CatalogEntry<T>)list.SelectedItem);
                feedback.Text = "Двигатель установлен.";
            });
        }

        private ListBox CatalogList<T>(List<CatalogEntry<T>> entries, CatalogEntry<T> selected, Func<T, int> price = null)
        {
            var list = new ListBox
            {
                Bounds = new Rectangle(0, 0, 420, 432), BackColor = Theme.Card,
                ForeColor = Theme.Fg, BorderStyle = BorderStyle.None, Font = Theme.F(13),
                DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 46, IntegralHeight = false
            };
            foreach (var entry in entries) list.Items.Add(entry);
            list.SelectedItem = selected;
            list.DrawItem += (s, e) =>
            {
                if (e.Index < 0) return;
                var item = (CatalogEntry<T>)list.Items[e.Index];
                bool active = (e.State & DrawItemState.Selected) != 0;
                using (var brush = new SolidBrush(active ? Theme.CardHi : Theme.Card))
                    e.Graphics.FillRectangle(brush, e.Bounds);
                DrawCatalogEntry(e, list.Font, item, price);
                if (active)
                    using (var brush = new SolidBrush(Theme.Accent))
                        e.Graphics.FillRectangle(brush, e.Bounds.X, e.Bounds.Y, 4, e.Bounds.Height);
                e.DrawFocusRectangle();
            };
            page.Controls.Add(list);
            return list;
        }

        private static void AddCreated<T>(List<CatalogEntry<T>> entries, ListBox list, Func<CatalogEntry<T>> create)
        {
            var entry = create();
            if (entry == null) return;
            entries.Add(entry);
            list.Items.Add(entry);
            list.SelectedItem = entry;
        }

        private void ShowHybrid()
        {
            OpenPage("ГИБРИД");
            AddLabel(page, "ДВС", 0, 18, 415, 28, 12);
            AddLabel(page, "Электродвигатель", 0, 111, 415, 28, 12);
            var engines = CatalogCombo(workshop.Engines, engine, 52, EngineModel.Cost);
            var motors = CatalogCombo(workshop.Motors, motor, 145, MotorModel.Cost);

            var details = AddLabel(page, "", 462, 20, 630, 260, 17, Theme.Fg, align: ContentAlignment.TopLeft);
            var feedback = AddLabel(page, "", 462, 360, 630, 42, 13);
            void UpdatePower()
            {
                var ice = ((CatalogEntry<CombustionSpec>)engines.SelectedItem).Value;
                var electric = ((CatalogEntry<ElectricSpec>)motors.SelectedItem).Value;
                double iceKw = EngineModel.PeakPowerKw(ice);
                double total = iceKw + electric.PowerKw;
                double icePercent = 100 * iceKw / total;
                var hybrid = new HybridPowertrain(ice, electric);
                details.Text = $"ДВС {icePercent:F1}%  /  Электро {100 - icePercent:F1}%\r\n\r\n" +
                    $"Общая мощность ≈ {total * 1.35962:F1} л. с.\r\n\r\nЦена   {Theme.Money(hybrid.CostRub)}";
                feedback.Text = "";
            }
            engines.SelectedIndexChanged += (s, e) => UpdatePower();
            motors.SelectedIndexChanged += (s, e) => UpdatePower();
            UpdatePower();

            AddButton(page, "Собрать и установить гибрид", 462, 456, 630, 55, Theme.Accent, () =>
            {
                engine = (CatalogEntry<CombustionSpec>)engines.SelectedItem;
                motor = (CatalogEntry<ElectricSpec>)motors.SelectedItem;
                useEngine = true;
                useMotor = true;
                UpdateSummary();
                feedback.Text = "Гибрид собран и установлен.";
            });
        }

        private ComboBox CatalogCombo<T>(List<CatalogEntry<T>> entries, CatalogEntry<T> selected, int y, Func<T, int> price)
        {
            var combo = Theme.Combo();
            combo.Bounds = new Rectangle(0, y, 420, 37);
            combo.DrawMode = DrawMode.OwnerDrawFixed;
            combo.ItemHeight = 28;
            foreach (var entry in entries) combo.Items.Add(entry);
            combo.SelectedItem = selected;
            combo.DrawItem += (s, e) =>
            {
                if (e.Index < 0) return;
                var entry = (CatalogEntry<T>)combo.Items[e.Index];
                using (var brush = new SolidBrush((e.State & DrawItemState.Selected) != 0 ? Theme.CardHi : Theme.Card))
                    e.Graphics.FillRectangle(brush, e.Bounds);
                DrawCatalogEntry(e, combo.Font, entry, price);
                e.DrawFocusRectangle();
            };
            page.Controls.Add(combo);
            return combo;
        }

        private static void DrawCatalogEntry<T>(DrawItemEventArgs e, Font font, CatalogEntry<T> entry,
            Func<T, int> price)
        {
            var bounds = Rectangle.Inflate(e.Bounds, -12, 0);
            var color = entry.CreatedByPlayer ? Theme.Gold : Theme.Fg;
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (price != null)
            {
                string amount = Theme.Money(price(entry.Value));
                TextRenderer.DrawText(e.Graphics, amount, font, bounds, color, flags | TextFormatFlags.Right);
                bounds.Width -= TextRenderer.MeasureText(e.Graphics, amount, font).Width + 14;
            }
            TextRenderer.DrawText(e.Graphics, entry.Name, font, bounds, color, flags);
        }

        private void ShowPreparation()
        {
            if (!CanPrepare) return;
            if (IsRivalPilot(pilot))
                pilot = workshop.Pilots.Find(entry => !IsRivalPilot(entry) && entry.Value.Salary <= pilot.Value.Salary
                    && entry.Value.Salary <= RemainingBudget);
            if (pilot.Value.Salary > RemainingBudget)
                pilot = workshop.Pilots.Find(entry => entry.Value.Salary == Pilot.MinimumSalary);
            OpenPage("ПОДГОТОВКА К ГОНКЕ");
            var list = CatalogList(workshop.Pilots, pilot);
            var details = AddLabel(page, "", 462, 16, 630, 105, 15, Theme.Fg, align: ContentAlignment.TopLeft);
            var hired = AddLabel(page, "", 462, 134, 630, 35, 13);
            var estimate = AddLabel(page, "", 462, 183, 630, 58, 21, Theme.Fg, FontStyle.Bold);
            var cost = AddLabel(page, "", 462, 255, 630, 38, 13);
            var weightHint = AddLabel(page, "Повороты помогают отыгрывать отрыв. Вес влияет на разгон.", 462, 384, 630, 44, 12, Theme.Muted);
            weightHint.BackColor = Theme.Card;
            weightHint.Padding = new Padding(12, 0, 0, 0);
            var hire = AddButton(page, "Нанять пилота", 462, 318, 300, 48, Theme.Card);
            var rivalPilot = AddLabel(page, "Пилот нанят соперником", 462, 318, 300, 48, 12,
                Theme.Bg, FontStyle.Bold, ContentAlignment.MiddleCenter);
            rivalPilot.BackColor = Theme.Gold;
            var race = AddButton(page, "НАЧАТЬ ГОНКУ", 462, 456, 630, 55, Theme.Accent, () =>
            {
                session.PlayerConfig = BuildConfig(pilot.Value);
                RaceRequested?.Invoke(this, EventArgs.Empty);
            });

            void RefreshPreparation()
            {
                var candidate = (CatalogEntry<Pilot>)list.SelectedItem;
                details.ForeColor = candidate.CreatedByPlayer ? Theme.Gold : Theme.Fg;
                details.Text = $"{candidate.Name}   ·   {candidate.Value.WeightKg:g} кг\r\n" +
                    $"Повороты   {candidate.Value.Skill}    Старт   {candidate.Value.LaunchSkill}    Торможение   {candidate.Value.BrakingSkill}\r\n" +
                    $"Гонорар   {Theme.Money(candidate.Value.Salary)}";
                var cfg = BuildConfig(candidate.Value);
                double seconds = RaceSimulator.Run(cfg, session.Track).TotalTime;
                hired.Text = $"Нанят   {pilot.Name}";
                estimate.Text = $"Прогноз круга   {Theme.Num(seconds, 2)} с";
                bool affordable = cfg.TotalCost <= session.PlayerBudget;
                cost.ForeColor = affordable ? Theme.Muted : Theme.Bad;
                cost.Text = $"Сборка с выбранным пилотом   {Theme.Money(cfg.TotalCost)}" +
                    (affordable ? "" : "   ·   Превышен бюджет");
                bool reserved = IsRivalPilot(candidate);
                rivalPilot.Visible = reserved;
                hire.Visible = !reserved;
                hire.Enabled = !reserved && affordable && pilot != candidate;
                race.Enabled = !reserved && affordable && pilot == candidate;
            }

            hire.Click += (s, e) =>
            {
                var candidate = (CatalogEntry<Pilot>)list.SelectedItem;
                if (IsRivalPilot(candidate) || candidate.Value.Salary > RemainingBudget) return;
                pilot = candidate;
                RefreshPreparation();
            };
            list.SelectedIndexChanged += (s, e) => RefreshPreparation();
            SetupEstimate Estimate(Pilot candidate) => SetupEstimate.For(BuildConfig(candidate), session.Track, candidate.Salary);
            string setup = $"установленной силовой установки «{BuildConfig(pilot.Value).PowertrainName}»";
            AddButton(page, "Параметры пилота", 786, 318, 306, 48, Theme.Card,
                () => PartEditor.CreatePilot(FindForm(), Estimate, setup, (CatalogEntry<Pilot>)list.SelectedItem));
            AddButton(page, "Создать пилота", 0, 456, 420, 55, Theme.Card,
                () => AddCreated(workshop.Pilots, list, () => PartEditor.CreatePilot(FindForm(), Estimate, setup)));
            RefreshPreparation();
        }

        private bool IsRivalPilot(CatalogEntry<Pilot> entry) => entry.Value == session.OpponentConfig.Pilot;

        private KartConfig BuildConfig(Pilot driver) => new KartConfig
        {
            Ice = useEngine ? engine.Value : null,
            Motor = useMotor ? motor.Value : null,
            EngineName = engine.Name,
            MotorName = motor.Name,
            Pilot = driver
        };

        private static string EngineDetails(CombustionSpec spec)
        {
            string turbo = spec is TurboCombustionSpec t
                ? $"Турбо   {t.BoostBar:g} бар   ·   {t.TurbineRpm} об/мин\r\n" : "";
            int strokes = spec.Stroke == EngineStroke.TwoStroke ? 2 : 4;
            return $"{strokes} такта   ·   {spec.DisplacementCc} см³   ·   {spec.MaxRpm} об/мин\r\n" +
                $"Сжатие   {spec.CompressionRatio:g}   ·   Бак   {spec.TankLiters:g} л\r\n" +
                turbo + $"Мощность   {EngineModel.PeakPowerKw(spec) * 1.35962:F1} л. с.\r\n" +
                $"Цена   {Theme.Money(EngineModel.Cost(spec))}";
        }

        private static string MotorDetails(ElectricSpec spec) =>
            $"{spec.PowerKw:g} кВт   ·   {spec.CapacityKwh:g} кВт·ч\r\n" +
            $"Батарея   {spec.Chemistry}\r\nЦена   {Theme.Money(MotorModel.Cost(spec))}";

        private static Label AddLabel(Control parent, string text, int x, int y, int width, int height,
            float size, Color? color = null, FontStyle style = FontStyle.Regular,
            ContentAlignment align = ContentAlignment.MiddleLeft)
        {
            var label = Theme.Lbl(text, size, color, style, align);
            label.Bounds = new Rectangle(x, y, width, height);
            label.AutoEllipsis = true;
            parent.Controls.Add(label);
            return label;
        }

        private static Button AddButton(Control parent, string text, int x, int y, int width, int height,
            Color color, Action click = null, float size = 13, Color? foreground = null, int cornerRadius = 0)
        {
            var button = Theme.Btn(text, color, foreground ?? Theme.Fg, size);
            button.Bounds = new Rectangle(x, y, width, height);
            if (cornerRadius > 0)
            {
                void RoundCorners()
                {
                    float radius = Math.Min(cornerRadius, Math.Min(button.Width, button.Height) / 2f);
                    if (radius <= 0) return;
                    using var outline = Gfx.RoundRect(button.ClientRectangle, radius);
                    var previous = button.Region;
                    button.Region = new Region(outline);
                    previous?.Dispose();
                }
                button.SizeChanged += (s, e) => RoundCorners();
                RoundCorners();
            }
            if (click != null) button.Click += (s, e) => click();
            parent.Controls.Add(button);
            return button;
        }
    }
}
