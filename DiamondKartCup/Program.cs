using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System;
using DiamondKartCup.Core;
using DiamondKartCup.UI;

namespace DiamondKartCup
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}

namespace DiamondKartCup.UI
{
    // Главное меню и смена экранов

    internal sealed class MainForm : Form
    {
        [DllImport("user32.dll")]
        private static extern int GetMessageTime();

        private Control current;
        private GameSession session;
        private readonly Track track = Track.Create(2.0);
        private static readonly string AchievementPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DiamondKartCup", "progress.txt");
        private readonly AchievementProgress achievements = AchievementProgress.Load(AchievementPath);
        private readonly Workshop workshop = new Workshop();
        private readonly Random random = new Random();
        private Difficulty difficulty = Difficulty.Amateur;
        private CustomRaceSettings customSettings;
        private Color playerColor = ColorUtil.Palette[0];
        private bool achievementSavePending;

        public MainForm()
        {
            Text = "Diamond Kart Cup";
            ClientSize = new Size(1180, 740);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            DoubleBuffered = true;
            ShowMenu();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (current is RaceScreen race && (keyData & Keys.KeyCode) == Keys.Space)
            {
                // Бит 30 отличает первое нажатие от автоповтора уже зажатой клавиши.
                if ((msg.LParam.ToInt64() & (1L << 30)) == 0)
                    race.PressStart(GetMessageTime());
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Swap(Control next)
        {
            SuspendLayout();
            if (current != null)
            {
                Controls.Remove(current);
                current.Dispose();
            }
            current = next;
            next.Dock = DockStyle.Fill;
            Controls.Add(next);
            ResumeLayout(true);
        }

        private void ShowMenu()
        {
            var menu = new MenuScreen(difficulty, playerColor, customSettings, achievements);
            menu.StartRequested += ShowGarage;
            Swap(menu);
        }

        private void ShowGarage(Difficulty level, Color color, CustomRaceSettings custom)
        {
            difficulty = level;
            playerColor = color;
            customSettings = custom;
            session = new GameSession
            {
                StandardDifficulty = custom == null ? level : (Difficulty?)null,
                PlayerBudget = custom?.PlayerBudget ?? DifficultyInfo.PlayerBudget(level),
                PlayerColor = color,
                OpponentColor = ColorUtil.Opposite(color),
                Track = track,
                OpponentConfig = custom == null ? OpponentAi.Build(level, random.Next(2) == 1) :
                    OpponentAi.BuildCustom(custom.OpponentBudget, track)
            };

            var garage = new GarageScreen(session, workshop);
            garage.BackRequested += (s, e) => ShowMenu();
            garage.RaceRequested += (s, e) => StartRace();
            Swap(garage);
        }

        private void StartRace()
        {
            var race = new RaceScreen(session, random);
            race.Finished += ShowResults;
            Swap(race);
        }

        private void ShowResults(RaceResult race)
        {
            var lockedBeforeRace = race.Completed
                ? AchievementProgress.Catalog.Where(item => !achievements.IsUnlocked(item.Id)).ToArray()
                : Array.Empty<Achievement>();
            achievements.RecordRace(session.StandardDifficulty, race,
                session.PlayerConfig, session.OpponentConfig);
            if (achievementSavePending || race.Completed)
                achievementSavePending = !achievements.TrySave(AchievementPath);

            var earned = lockedBeforeRace.Where(item => achievements.IsUnlocked(item.Id)).ToArray();
            var result = new ResultScreen(session, race, earned, !achievementSavePending);
            result.MenuRequested += (s, e) => ShowMenu();
            result.ReplayRequested += (s, e) => StartRace();
            Swap(result);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (achievementSavePending) achievements.TrySave(AchievementPath);
            base.OnFormClosed(e);
        }
    }

    internal sealed class GameSession
    {
        public Difficulty? StandardDifficulty { get; set; }
        public int PlayerBudget { get; set; }
        public Color PlayerColor { get; set; }
        public Color OpponentColor { get; set; }
        public Track Track { get; set; }
        public KartConfig PlayerConfig { get; set; }
        public KartConfig OpponentConfig { get; set; }
    }

    internal sealed class MenuScreen : UserControl
    {
        private readonly DifficultyCard[] cards;
        private readonly Panel playerSwatch;
        private readonly Panel rivalSwatch;
        private readonly Label colorCode;
        private readonly int[] customColors = new int[16];
        private Difficulty level;
        private Color selectedColor;
        private CustomRaceSettings customSettings;
        private CustomRaceSettings lastCustomSettings;
        private readonly Label modeSummary;

        public event Action<Difficulty, Color, CustomRaceSettings> StartRequested;

        public MenuScreen(Difficulty level, Color color, CustomRaceSettings previousCustom, AchievementProgress progress)
        {
            BackColor = Theme.Bg;
            DoubleBuffered = true;

            var title = Theme.Lbl("DIAMOND KART CUP", 32, Theme.Fg, FontStyle.Bold, ContentAlignment.MiddleCenter);
            title.Bounds = new Rectangle(30, 28, 568, 64);
            title.BackColor = Theme.Accent;
            Controls.Add(title);

            Theme.AddLabel(this, "Соберите болид, выберите пилота и выиграйте заезд.", 32, 102, 1080, 34, 12, Theme.Muted);
            Theme.AddLabel(this, "СЛОЖНОСТЬ", 32, 153, 310, 26, 11, Theme.Fg);

            var levels = DifficultyInfo.StandardLevels;
            cards = new DifficultyCard[levels.Count];
            for (int i = 0; i < levels.Count; i++)
            {
                var card = new DifficultyCard(levels[i]) { Bounds = new Rectangle(30 + i * 284, 188, 268, 184) };
                card.Click += (s, e) => SelectLevel(card.Level);
                cards[i] = card;
                Controls.Add(card);
            }

            Theme.AddLabel(this, "ЦВЕТ ВАШЕГО БОЛИДА", 32, 408, 310, 26, 11, Theme.Fg);
            for (int i = 0; i < ColorUtil.Palette.Length; i++)
            {
                Color paletteColor = ColorUtil.Palette[i];
                var swatch = Theme.Btn("", paletteColor, Theme.Fg);
                swatch.Bounds = new Rectangle(32 + i * 42, 448, 34, 36);
                swatch.AccessibleName = ColorUtil.PaletteNames[i];
                swatch.Click += (s, e) => SelectColor(paletteColor);
                Controls.Add(swatch);
            }

            var picker = Theme.Btn("Выбрать любой цвет…", Theme.Card, Theme.Fg);
            picker.Bounds = new Rectangle(384, 444, 250, 44);
            picker.Click += (s, e) =>
            {
                using var dialog = new ColorDialog
                {
                    Color = selectedColor, FullOpen = true, AnyColor = true, CustomColors = customColors
                };
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
                dialog.CustomColors.CopyTo(customColors, 0);
                SelectColor(dialog.Color);
            };
            Controls.Add(picker);

            Theme.AddLabel(this, "ВАШ БОЛИД", 714, 408, 160, 26, 11, Theme.Fg);
            playerSwatch = AddSwatch(714);
            colorCode = Theme.AddLabel(this, "", 762, 446, 100, 38, 11, Theme.Fg);
            Theme.AddLabel(this, "СОПЕРНИК", 932, 408, 160, 26, 11, Theme.Fg);
            rivalSwatch = AddSwatch(932);

            modeSummary = Theme.AddLabel(this, "", 32, 622, 790, 35, 12, Theme.Muted);
            var custom = Theme.Btn("Настраиваемая сложность…", Theme.Card, Theme.Fg, 12);
            custom.Bounds = new Rectangle(32, 547, 375, 58);
            custom.Click += (s, e) =>
            {
                using var dialog = new CustomRaceForm(lastCustomSettings);
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
                customSettings = lastCustomSettings = dialog.Settings;
                RefreshMode();
            };
            Controls.Add(custom);

            var start = Theme.Btn("В ГАРАЖ  →", Theme.Accent, Theme.Fg, 15);
            start.Bounds = new Rectangle(840, 540, 310, 70);
            start.Click += (s, e) => StartRequested?.Invoke(this.level, selectedColor, customSettings);
            Controls.Add(start);

            var grading = Theme.Btn("Как считаются оценки?", Theme.Card, Theme.Fg, 10);
            grading.Bounds = new Rectangle(925, 622, 225, 35);
            grading.Click += (s, e) => MessageBox.Show(FindForm(),
                $"A — {RaceRating.Describe('A')}.\r\n\r\n" +
                $"B — {RaceRating.Describe('B')}.\r\n\r\n" +
                $"C — {RaceRating.Describe('C')}.\r\n\r\n" +
                $"F — {RaceRating.Describe('F')}.",
                "Оценка за гонку", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Controls.Add(grading);

            var achievements = Theme.Btn($"Достижения   {progress.UnlockedCount}/{AchievementProgress.Catalog.Count}",
                Theme.Card, Theme.Fg, 10);
            achievements.Bounds = new Rectangle(925, 665, 225, 35);
            achievements.Click += (s, e) =>
            {
                using var dialog = new AchievementsForm(progress);
                dialog.ShowDialog(FindForm());
            };
            Controls.Add(achievements);

            this.level = level;
            customSettings = lastCustomSettings = previousCustom;
            RefreshMode();
            SelectColor(color);
        }

        private Panel AddSwatch(int x)
        {
            var panel = new Panel { Bounds = new Rectangle(x, 446, 38, 38), BorderStyle = BorderStyle.FixedSingle };
            Controls.Add(panel);
            return panel;
        }

        private void SelectLevel(Difficulty selected)
        {
            level = selected;
            customSettings = null;
            RefreshMode();
        }

        private void RefreshMode()
        {
            foreach (var card in cards) card.Selected = customSettings == null && card.Level == level;
            modeSummary.Text = customSettings == null ? "" :
                $"Ваш бюджет   {Theme.Money(customSettings.PlayerBudget)}     Бюджет соперника   {Theme.Money(customSettings.OpponentBudget)}";
        }

        private void SelectColor(Color color)
        {
            selectedColor = color;
            playerSwatch.BackColor = color;
            rivalSwatch.BackColor = ColorUtil.Opposite(color);
            colorCode.Text = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        }
    }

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
            Theme.Place(this, count, new Rectangle(20, 12, 260, 33));

            string best = progress.BestReaction is double reaction ? Theme.Num(reaction, 3) + " с" : "—";
            Theme.AddLabel(this, $"Самая быстрая реакция   {best}", 280, 12, 380, 33, 12, Theme.Fg,
                FontStyle.Bold, ContentAlignment.MiddleRight);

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
                Theme.Place(row, title, new Rectangle(50, 2, 575, 22));
                string description = achievement.Id == AchievementId.Schumacher && !unlocked
                    ? DescribeSchumacherProgress(progress) : achievement.Condition;
                var condition = Theme.Lbl(description, 9.5f, Theme.Muted);
                Theme.Place(row, condition, new Rectangle(50, 24, 575, 22));
            }

            var close = Theme.Btn("Закрыть", Theme.Card, Theme.Fg);
            close.Bounds = new Rectangle(500, 612, 160, 38);
            close.DialogResult = DialogResult.OK;
            Controls.Add(close);
            AcceptButton = close;
            CancelButton = close;
            ActiveControl = close;
        }

        private static string DescribeSchumacherProgress(AchievementProgress progress)
        {
            var levels = DifficultyInfo.StandardLevels;
            var missing = levels.Where(level => !progress.HasTopGrade(level)).Select(DifficultyInfo.Title).ToArray();
            return $"Победы на A {levels.Count - missing.Length}/{levels.Count}   ·   Осталось: {string.Join(", ", missing)}";
        }
    }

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
            Theme.Place(this, hint, new Rectangle(24, 133, 452, 50));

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
            Theme.Place(this, label, new Rectangle(24, y, 260, 34));
            string previous = budget.ToString(CultureInfo.InvariantCulture);
            var input = new TextBox
            {
                Text = previous, MaxLength = CustomRaceSettings.BudgetDigits, AccessibleName = caption,
                Bounds = new Rectangle(300, y + 4, 176, 30), BackColor = Theme.Card,
                ForeColor = Theme.Fg, Font = Theme.F(12), BorderStyle = BorderStyle.FixedSingle
            };
            Theme.FilterInput(input, CustomRaceSettings.HasValidBudgetDigits);
            Controls.Add(input);
            return input;
        }
    }

    // Гараж и настройка болида

    internal sealed class CatalogEntry<T>
    {
        public T Value { get; }
        public string Name { get; }
        public bool CreatedByPlayer { get; }

        public CatalogEntry(string name, T value, bool createdByPlayer = false)
        {
            Name = name;
            Value = value;
            CreatedByPlayer = createdByPlayer;
        }

        public override string ToString() => Name;
    }

    internal sealed class Workshop
    {
        public List<CatalogEntry<CombustionSpec>> Engines { get; } = new List<CatalogEntry<CombustionSpec>>
        {
            new CatalogEntry<CombustionSpec>("Старт 120", new CombustionSpec()),
            new CatalogEntry<CombustionSpec>("Город 100", new CombustionSpec
            {
                DisplacementCc = 100, MaxRpm = 8500, CompressionRatio = 9, TankLiters = 1
            }),
            new CatalogEntry<CombustionSpec>("Трек 160", new CombustionSpec
            {
                Stroke = EngineStroke.FourStroke, DisplacementCc = 160,
                MaxRpm = 11000, CompressionRatio = 11, TankLiters = 1
            }),
            new CatalogEntry<CombustionSpec>("Кубок 240", new CombustionSpec
            {
                DisplacementCc = 240, MaxRpm = 12000, CompressionRatio = 12, TankLiters = 1
            }),
            new CatalogEntry<CombustionSpec>("Спринт 200", new CombustionSpec
            {
                DisplacementCc = 200, MaxRpm = 12000, CompressionRatio = 11, TankLiters = 1
            }),
            new CatalogEntry<CombustionSpec>("Турбо 320", new TurboCombustionSpec
            {
                Stroke = EngineStroke.FourStroke, DisplacementCc = 320, MaxRpm = 9000,
                CompressionRatio = 10, TankLiters = 1, BoostBar = 1.2, TurbineRpm = 140000
            })
        };

        public List<CatalogEntry<ElectricSpec>> Motors { get; } = new List<CatalogEntry<ElectricSpec>>
        {
            new CatalogEntry<ElectricSpec>("Импульс 12", new ElectricSpec()),
            new CatalogEntry<ElectricSpec>("Эконом 5", new ElectricSpec
            {
                PowerKw = 5, CapacityKwh = 1, Chemistry = BatteryChemistry.LeadAcid
            }),
            new CatalogEntry<ElectricSpec>("Вектор 10", new ElectricSpec
            {
                PowerKw = 10, CapacityKwh = 0.5, Chemistry = BatteryChemistry.LiIonNmc
            }),
            new CatalogEntry<ElectricSpec>("Темп 16", new ElectricSpec
            {
                PowerKw = 16, CapacityKwh = 1.4, Chemistry = BatteryChemistry.LiFePO4
            }),
            new CatalogEntry<ElectricSpec>("Разгон 20", new ElectricSpec
            {
                PowerKw = 20, CapacityKwh = 1, Chemistry = BatteryChemistry.LiIonNmc
            }),
            new CatalogEntry<ElectricSpec>("Пик 30", new ElectricSpec
            {
                PowerKw = 30, CapacityKwh = 1.5, Chemistry = BatteryChemistry.LiIonNmc
            })
        };

        public List<CatalogEntry<Pilot>> Pilots { get; } = new List<CatalogEntry<Pilot>>();

        public Workshop()
        {
            foreach (var pilot in PilotPool.All)
                Pilots.Add(new CatalogEntry<Pilot>(pilot.Name, pilot));
        }
    }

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

            title = Theme.AddLabel(this, "", 30, 28, 900, 58, 28, Theme.Fg, FontStyle.Bold, ellipsis: true);
            summary = Theme.AddLabel(this, "", 32, 96, 1116, 42, 12, ellipsis: true);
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
            Theme.AddLabel(page, budget, 490, 374, 610, 44, 12, CanPrepare ? Theme.Muted : Theme.Bad,
                align: ContentAlignment.MiddleRight);
        }

        private void ShowEngines()
        {
            OpenPage("ДВС");
            ShowCatalog(workshop.Engines, engine, EngineDetails, EngineModel.Cost, entry =>
            {
                engine = entry;
                useEngine = true;
                useMotor = false;
                UpdateSummary();
            }, source => PartEditor.CreateEngine(FindForm(), source), "Создать ДВС", "Установить ДВС");
        }

        private void ShowMotors()
        {
            OpenPage("ЭЛЕКТРОДВИГАТЕЛЬ");
            ShowCatalog(workshop.Motors, motor, MotorDetails, MotorModel.Cost, entry =>
            {
                motor = entry;
                useEngine = false;
                useMotor = true;
                UpdateSummary();
            }, source => PartEditor.CreateMotor(FindForm(), source), "Создать электродвигатель", "Установить электродвигатель");
        }

        private void ShowCatalog<T>(List<CatalogEntry<T>> entries, CatalogEntry<T> selected,
            Func<T, string> describe, Func<T, int> price, Action<CatalogEntry<T>> install, Func<T, CatalogEntry<T>> edit,
            string createText, string installText) where T : class
        {
            var list = CatalogList(entries, selected, price);
            var details = Theme.AddLabel(page, "", 462, 16, 630, 288, 15, Theme.Fg, align: ContentAlignment.TopLeft, ellipsis: true);
            var feedback = Theme.AddLabel(page, "", 462, 392, 630, 52, 12, Theme.Fg);
            void RefreshDetails()
            {
                var entry = (CatalogEntry<T>)list.SelectedItem;
                details.ForeColor = entry.CreatedByPlayer ? Theme.Gold : Theme.Fg;
                details.Text = entry.Name + "\r\n\r\n" + describe(entry.Value);
                feedback.Text = "";
            }
            list.SelectedIndexChanged += (s, e) => RefreshDetails();
            RefreshDetails();
            AddCreationButtons(entries, list, createText, edit);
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

        private void AddCreationButtons<T>(List<CatalogEntry<T>> entries, ListBox list, string createText,
            Func<T, CatalogEntry<T>> edit) where T : class
        {
            AddButton(page, createText, 0, 456, 235, 55, Theme.Card,
                () => AddCreated(entries, list, edit(null)), size: 11);
            AddButton(page, "Взять за основу", 245, 456, 175, 55, Theme.Card,
                () => AddCreated(entries, list, edit(((CatalogEntry<T>)list.SelectedItem).Value)), size: 11);
        }

        private static void AddCreated<T>(List<CatalogEntry<T>> entries, ListBox list, CatalogEntry<T> entry)
        {
            if (entry == null) return;
            entries.Add(entry);
            list.Items.Add(entry);
            list.SelectedItem = entry;
        }

        private void ShowHybrid()
        {
            OpenPage("ГИБРИД");
            Theme.AddLabel(page, "ДВС", 0, 18, 415, 28, 12);
            Theme.AddLabel(page, "Электродвигатель", 0, 111, 415, 28, 12);
            var engines = CatalogCombo(workshop.Engines, engine, 52, EngineModel.Cost);
            var motors = CatalogCombo(workshop.Motors, motor, 145, MotorModel.Cost);

            var details = Theme.AddLabel(page, "", 462, 20, 630, 260, 17, Theme.Fg, align: ContentAlignment.TopLeft);
            var feedback = Theme.AddLabel(page, "", 462, 360, 630, 42, 13);
            void UpdatePower()
            {
                var ice = ((CatalogEntry<CombustionSpec>)engines.SelectedItem).Value;
                var electric = ((CatalogEntry<ElectricSpec>)motors.SelectedItem).Value;
                double iceKw = EngineModel.PeakPowerKw(ice);
                double total = iceKw + electric.PowerKw;
                double icePercent = 100 * iceKw / total;
                var hybrid = ice + electric;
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
            var details = Theme.AddLabel(page, "", 462, 16, 630, 105, 15, Theme.Fg, align: ContentAlignment.TopLeft, ellipsis: true);
            var hired = Theme.AddLabel(page, "", 462, 134, 630, 35, 13);
            var estimate = Theme.AddLabel(page, "", 462, 183, 630, 58, 21, Theme.Fg, FontStyle.Bold);
            var cost = Theme.AddLabel(page, "", 462, 255, 630, 38, 13);
            var weightHint = Theme.AddLabel(page, "Повороты помогают отыгрывать отрыв. Вес влияет на разгон.", 462, 384, 630, 44, 12, Theme.Muted);
            weightHint.BackColor = Theme.Card;
            weightHint.Padding = new Padding(12, 0, 0, 0);
            var hire = AddButton(page, "Нанять пилота", 462, 318, 300, 48, Theme.Card);
            var rivalPilot = Theme.AddLabel(page, "Пилот нанят соперником", 462, 318, 300, 48, 12,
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
            AddCreationButtons(workshop.Pilots, list, "Создать пилота", source => PartEditor.CreatePilot(FindForm(), source));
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

    internal sealed class PartEditor : Form
    {
        private readonly Label message;
        private readonly Button save;
        private int rowY = 24;
        private TextBox firstField;

        private PartEditor(string title)
        {
            Text = title;
            ClientSize = new Size(720, 620);
            BackColor = Theme.Bg;
            ForeColor = Theme.Fg;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;

            message = Theme.Lbl("", 11, Theme.Bad);
            Theme.Place(this, message, new Rectangle(24, 474, 672, 72));
            var cancel = Theme.Btn("Отмена", Theme.Card, Theme.Fg);
            cancel.DialogResult = DialogResult.Cancel;
            Theme.Place(this, cancel, new Rectangle(24, 558, 168, 42));
            CancelButton = cancel;
            save = Theme.Btn("Сохранить", Theme.Accent, Theme.Fg);
            Theme.Place(this, save, new Rectangle(496, 558, 200, 42));
            AcceptButton = save;
        }

        public static CatalogEntry<CombustionSpec> CreateEngine(IWin32Window owner, CombustionSpec source = null)
        {
            using var editor = new PartEditor("Создать ДВС");
            var draft = source?.Copy() ?? new CombustionSpec(EngineStroke.FourStroke, 250, 9500, 10, 1);
            var turboDraft = draft as TurboCombustionSpec;
            var name = editor.NameField("Название", "Мой ДВС");
            var stroke = editor.Field("Число тактов (2 или 4)", draft.Stroke == EngineStroke.TwoStroke ? "2" : "4", 1, true);
            const string volumeCaption = "Объём, см³";
            const string rpmCaption = "Обороты, об/мин";
            var displacement = editor.Field(volumeCaption, FieldValue(draft.DisplacementCc), 3, true, out var volumeLabel);
            var rpm = editor.Field(rpmCaption, FieldValue(draft.MaxRpm), 5, true, out var rpmLabel);

            EngineStroke ReadCycle() => stroke.Text switch
            {
                "2" => EngineStroke.TwoStroke,
                "4" => EngineStroke.FourStroke,
                _ => throw new FormatException("Введите 2 или 4 такта.")
            };

            int ReadVolume(EngineStroke cycle) => (int)Read(displacement, Limits.MinDisplacement(cycle), Limits.MaxDisplacement(cycle));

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
            var compression = editor.Field("Степень сжатия", FieldValue(draft.CompressionRatio), 5, true, true, 2);
            var tank = editor.Field("Объём бака, л", FieldValue(draft.TankLiters), 4, true, true, 1);
            var turbo = editor.Choice("Турбонаддув (4 такта)", turboDraft == null ? 0 : 1, "Выключен", "Включён");
            bool TurboEnabled() => turbo.SelectedIndex == 1;
            var pressure = editor.Field("Давление наддува, бар (0,1–2)", FieldValue(turboDraft?.BoostBar ?? 1), 4, true, true, 1);
            var turbineRpm = editor.Field("Обороты турбины (40 000–220 000)", FieldValue(turboDraft?.TurbineRpm ?? 120000), 6, true);
            pressure.Enabled = turbineRpm.Enabled = TurboEnabled();
            turbo.SelectedIndexChanged += (s, e) => pressure.Enabled = turbineRpm.Enabled = TurboEnabled();

            editor.AddHelp(stroke, "Число тактов", PartParameter.Stroke);
            editor.AddHelp(displacement, "Рабочий объём", PartParameter.Displacement);
            editor.AddHelp(rpm, "Обороты двигателя", PartParameter.EngineRpm);
            editor.AddHelp(compression, "Степень сжатия", PartParameter.Compression);
            editor.AddHelp(tank, "Объём бака", PartParameter.FuelTank);
            editor.AddHelp(turbo, "Турбонаддув", PartParameter.Turbo);
            editor.AddHelp(pressure, "Давление наддува", PartParameter.BoostPressure);
            editor.AddHelp(turbineRpm, "Обороты турбины", PartParameter.TurbineRpm);

            editor.AddStepButtons(stroke, 2, 2, 4);
            editor.AddStepButtons(displacement, 25, () =>
            {
                var cycle = ReadCycle();
                return (Limits.MinDisplacement(cycle), Limits.MaxDisplacement(cycle));
            });
            editor.AddStepButtons(rpm, 500, () =>
            {
                var cycle = ReadCycle();
                return (Limits.MinRpm, Limits.MaxRpmFor(cycle, ReadVolume(cycle)));
            });
            editor.AddStepButtons(compression, 0.5, () =>
                (Limits.MinCompression, Limits.MaxCompressionFor(ReadCycle(), TurboEnabled())));
            editor.AddStepButtons(tank, 0.5, Limits.MinTank, Limits.MaxTank);
            editor.AddStepButtons(pressure, 0.1, 0.1, 2);
            editor.AddStepButtons(turbineRpm, 10000, 40000, 220000);

            return editor.Edit(owner, () =>
            {
                var title = ReadName(name);
                var cycle = ReadCycle();
                if (TurboEnabled() && !Limits.TurboAllowed(cycle))
                    throw new FormatException("Для турбонаддува введите 4 такта.");
                int cc = ReadVolume(cycle);

                CombustionSpec spec = TurboEnabled()
                    ? new TurboCombustionSpec
                    {
                        BoostBar = Read(pressure, 0.1, 2),
                        TurbineRpm = (int)Read(turbineRpm, 40000, 220000)
                    }
                    : new CombustionSpec();
                spec.Stroke = cycle;
                spec.DisplacementCc = cc;
                spec.MaxRpm = (int)Read(rpm, Limits.MinRpm, Limits.MaxRpmFor(cycle, cc));
                spec.CompressionRatio = Read(compression, Limits.MinCompression, Limits.MaxCompressionFor(cycle, TurboEnabled()));
                spec.TankLiters = Read(tank, Limits.MinTank, Limits.MaxTank);
                return new CatalogEntry<CombustionSpec>(title, spec, true);
            });
        }

        public static CatalogEntry<ElectricSpec> CreateMotor(IWin32Window owner, ElectricSpec source = null)
        {
            using var editor = new PartEditor("Создать электродвигатель");
            var draft = source == null
                ? new ElectricSpec { PowerKw = 15, CapacityKwh = 1, Chemistry = BatteryChemistry.LiIonNmc }
                : new ElectricSpec(source);
            var name = editor.NameField("Название", "Мой электродвигатель");
            var power = editor.Field("Мощность, кВт (3–30)", FieldValue(draft.PowerKw), 5, true, true);
            var battery = editor.Field("Ёмкость, кВт·ч (0,5–5)", FieldValue(draft.CapacityKwh), 5, true, true);
            var chemistry = editor.Choice("Тип батареи", (int)draft.Chemistry,
                "Свинцово-кислотная", "LiFePO₄", "Литий-ионная NMC");
            BatteryChemistry BatteryType() => (BatteryChemistry)chemistry.SelectedIndex;

            string Formula(BatteryChemistry type) =>
                $"P ≤ {Limits.MaxCRate(type):g} × ёмкость";
            var hint = Theme.Lbl(
                "Для всех батарей: 3–30 кВт, 0,5–5 кВт·ч.\r\n" +
                "В формулах мощность P в кВт, ёмкость в кВт·ч.\r\n\r\n" +
                "Свинцово-кислотная   ·   Самая дешёвая, но тяжёлая и с низким током разряда. " + Formula(BatteryChemistry.LeadAcid) + ".\r\n\r\n" +
                "LiFePO₄   ·   Средняя цена и масса, самый большой процент доступной ёмкости. Меньше отдаваемой мощности, чем у NMC. " + Formula(BatteryChemistry.LiFePO4) + ".\r\n\r\n" +
                "Литий-ионная NMC   ·   Самая лёгкая и выдерживает наибольший ток. Самая дорогая. " + Formula(BatteryChemistry.LiIonNmc) + ".",
                11, Theme.Muted, align: ContentAlignment.TopLeft);
            Theme.Place(editor, hint, new Rectangle(24, editor.rowY + 10, 672, 238));

            editor.AddHelp(power, "Мощность электродвигателя", PartParameter.MotorPower);
            editor.AddHelp(battery, "Ёмкость батареи", PartParameter.BatteryCapacity);
            editor.AddHelp(chemistry, "Тип батареи", PartParameter.BatteryType);

            editor.AddStepButtons(power, 1, () =>
            {
                double max = Limits.MaxPowerFor(BatteryType(), Read(battery, Limits.MinCapacityKwh, Limits.MaxCapacityKwh));
                if (max < Limits.MinMotorKw)
                    throw new FormatException("Увеличьте ёмкость батареи: она не поддерживает минимальную мощность 3 кВт.");
                return (Limits.MinMotorKw, max);
            });
            editor.AddStepButtons(battery, 0.1, Limits.MinCapacityKwh, Limits.MaxCapacityKwh);

            return editor.Edit(owner, () =>
            {
                var title = ReadName(name);
                var spec = new ElectricSpec
                {
                    PowerKw = Read(power, Limits.MinMotorKw, Limits.MaxMotorKw),
                    CapacityKwh = Read(battery, Limits.MinCapacityKwh, Limits.MaxCapacityKwh),
                    Chemistry = BatteryType()
                };
                double max = Limits.MaxPowerFor(spec.Chemistry, spec.CapacityKwh);
                if (spec.PowerKw > max)
                    throw new FormatException($"Для этой батареи при ёмкости {spec.CapacityKwh:g} кВт·ч " +
                        $"допустимо до {max:g} кВт.");
                return new CatalogEntry<ElectricSpec>(title, spec, true);
            });
        }

        public static CatalogEntry<Pilot> CreatePilot(IWin32Window owner, Pilot source = null)
        {
            using var editor = new PartEditor("Создать пилота");
            const string defaultName = "Мой пилот";
            var draft = source == null ? new Pilot(defaultName, 88, 65) : new Pilot(source);
            var name = editor.NameField("Имя и фамилия пилота", defaultName, allowDigits: false);
            var skill = editor.Field("Повороты (50–99)", FieldValue(draft.Skill), 2, true);
            var launch = editor.Field("Старт (50–99)", FieldValue(draft.LaunchSkill), 2, true);
            var brake = editor.Field("Торможение (50–99)", FieldValue(draft.BrakingSkill), 2, true);
            var weight = editor.Field("Вес, кг (55–90)", FieldValue(draft.WeightKg), 5, true, true);
            var hint = Theme.Lbl("Высокий навык поворотов помогает поддерживать скорость.\r\nТорможение позволяет позже сбросить скорость перед поворотом,\r\nа навык старта даёт преимущество на первых метрах.", 10, Theme.Muted);
            Theme.Place(editor, hint, new Rectangle(24, editor.rowY, 592, 60));

            editor.AddHelp(skill, "Повороты", PartParameter.Cornering);
            editor.AddHelp(launch, "Старт", PartParameter.Launch);
            editor.AddHelp(brake, "Торможение", PartParameter.Braking);
            editor.AddHelp(weight, "Вес пилота", PartParameter.Weight);

            editor.AddStepButtons(skill, 1, Pilot.MinSkillPercent, Pilot.MaxSkillPercent);
            editor.AddStepButtons(launch, 5, Pilot.MinSkillPercent, Pilot.MaxSkillPercent);
            editor.AddStepButtons(brake, 5, Pilot.MinSkillPercent, Pilot.MaxSkillPercent);
            editor.AddStepButtons(weight, 5, Pilot.MinWeightKg, Pilot.MaxWeightKg);

            return editor.Edit(owner, () =>
            {
                string title = ReadName(name, allowDigits: false);
                int driving = (int)Read(skill, Pilot.MinSkillPercent, Pilot.MaxSkillPercent);
                double mass = Read(weight, Pilot.MinWeightKg, Pilot.MaxWeightKg);
                int launching = (int)Read(launch, Pilot.MinSkillPercent, Pilot.MaxSkillPercent);
                int braking = (int)Read(brake, Pilot.MinSkillPercent, Pilot.MaxSkillPercent);
                return new CatalogEntry<Pilot>(title, new Pilot(title, driving, mass, launching, braking), true);
            });
        }

        private ComboBox Choice(string caption, int selected, params string[] items)
        {
            Theme.AddLabel(this, caption, 24, rowY, 306, 34, 11);
            var choice = Theme.Combo(items);
            choice.AccessibleName = caption;
            choice.Bounds = new Rectangle(370, rowY + 4, 326, 30);
            choice.SelectedIndex = selected;
            Controls.Add(choice);
            rowY += 46;
            AddStepButtons(choice, 1, () => (0, items.Length - 1), () => choice.SelectedIndex,
                value => choice.SelectedIndex = (int)value);
            return choice;
        }

        private void AddStepButtons(TextBox field, double step, double min, double max) =>
            AddStepButtons(field, step, () => (min, max));

        private void AddStepButtons(TextBox field, double step, Func<(double Min, double Max)> range) =>
            AddStepButtons(field, step, range, () => ParseNumber(field), value => field.Text = FieldValue(value));

        private void AddStepButtons(Control field, double step, Func<(double Min, double Max)> range,
            Func<double> read, Action<double> write)
        {
            const int width = 54;
            const int gap = 4;
            string amount = field is ComboBox ? "" : step.ToString("0.##", CultureInfo.GetCultureInfo("ru-RU"));

            void AddButton(string sign, bool increase, int x)
            {
                var button = Theme.Btn(sign + amount, Theme.Card, Theme.Fg, 10);
                button.Bounds = new Rectangle(x, field.Top, width, field.Height);
                button.AccessibleName = $"{field.AccessibleName}. {(increase ? "Следующее значение" : "Предыдущее значение")}";
                button.Enabled = field.Enabled;
                field.EnabledChanged += (s, e) => button.Enabled = field.Enabled;
                button.Click += (s, e) =>
                {
                    try
                    {
                        var (min, max) = range();
                        var parameter = new AdjustableParameter(read(), min, max, step);
                        if (increase) ++parameter;
                        else --parameter;
                        write(parameter.Value);
                        message.Text = "";
                    }
                    catch (FormatException error)
                    {
                        message.Text = error.Message;
                    }
                };
                Controls.Add(button);
            }

            int right = field.Right;
            AddButton("−", false, field.Left);
            field.SetBounds(field.Left + width + gap, field.Top, field.Width - 2 * (width + gap), field.Height);
            AddButton("+", true, right - width);
        }

        private static string FieldValue(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        private void AddHelp(Control field, string caption, PartParameter parameter)
        {
            var help = Theme.Btn("?", Theme.Gold, Theme.Bg, 10);
            help.Bounds = new Rectangle(332, field.Top + 1, 25, 25);
            using var circle = new GraphicsPath();
            circle.AddEllipse(help.ClientRectangle);
            help.Region = new Region(circle);
            help.AccessibleName = $"Справка. {caption}";
            help.Click += (s, e) => ParameterHelp.Show(this, caption, parameter);
            Controls.Add(help);
        }

        private TextBox Field(string caption, string value, int maxLength, bool numeric = false, bool fraction = false, int? wholeDigits = null)
            => Field(caption, value, maxLength, numeric, out _, fraction, wholeDigits);

        private TextBox Field(string caption, string value, int maxLength, bool numeric, out Label label,
            bool fraction = false, int? wholeDigits = null)
        {
            label = Theme.Lbl(caption, 11);
            Theme.Place(this, label, new Rectangle(24, rowY, 306, 34));

            var field = new TextBox
            {
                Text = value, MaxLength = maxLength, AccessibleName = caption, Tag = caption,
                Bounds = new Rectangle(370, rowY + 4, 326, 30), BackColor = Theme.Card,
                ForeColor = Theme.Fg, Font = Theme.F(12), BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(field);
            firstField ??= field;
            rowY += 46;
            if (numeric)
            {
                int digits = wholeDigits ?? (fraction ? maxLength - 3 : maxLength);
                string pattern = $@"\A[0-9]{{0,{digits}}}" + (fraction ? @"([.,][0-9]{0,2})?\z" : @"\z");
                Theme.FilterInput(field, text => Regex.IsMatch(text, pattern));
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

        private TextBox NameField(string caption, string value, bool allowDigits = true)
        {
            var field = Field(caption, value, 28);
            Theme.FilterInput(field, text => HasValidNameCharacters(text, allowDigits));
            return field;
        }

        private static bool HasValidNameCharacters(string text, bool allowDigits) =>
            Regex.IsMatch(text, allowDigits ? @"\A[\p{L}\p{Nd} ]*\z" : @"\A[\p{L} ]*\z");

        private static string ReadName(TextBox field, bool allowDigits = true)
        {
            if (!HasValidNameCharacters(field.Text, allowDigits))
                throw new FormatException(allowDigits
                    ? "В названии двигателя допустимы только буквы, цифры и пробелы."
                    : "В имени пилота допустимы только буквы и пробелы.");
            string name = field.Text.Trim(' ');
            if (name.Length == 0) throw new FormatException("Введите название или имя.");
            return name;
        }

        private static double ParseNumber(TextBox field)
        {
            if (!double.TryParse(field.Text.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out double number))
                throw new FormatException($"Введите число в поле «{field.Tag}».");
            return number;
        }

        private static double Read(TextBox field, double min, double max)
        {
            double number = ParseNumber(field);
            if (number < min || number > max)
                throw new FormatException($"{field.Tag} — допустимое значение от {min:g} до {max:g}.");
            return number;
        }

    }

    internal static class ParameterHelp
    {
        private static readonly Color[] FavorableColors =
        {
            Color.FromArgb(184, 246, 193),
            Color.FromArgb(104, 224, 148),
            Color.FromArgb(49, 196, 141)
        };

        private static readonly Color[] UnfavorableColors =
        {
            Color.FromArgb(255, 192, 192),
            Color.FromArgb(255, 137, 142),
            Color.FromArgb(255, 95, 101)
        };

        public static void Show(IWin32Window owner, string title, PartParameter parameter)
        {
            var sections = ParameterExamples.For(parameter);
            using var dialog = new Form
            {
                Text = title, BackColor = Theme.Bg, ClientSize = new Size(560, 354),
                StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false
            };

            for (int i = 0; i < sections.Length; i++)
            {
                var section = sections[i];
                var panel = new Panel
                {
                    Bounds = new Rectangle(20, 20 + 116 * i, 520, 108),
                    BackColor = Theme.Card
                };
                dialog.Controls.Add(panel);
                Theme.AddLabel(panel, section.Heading, 12, 4, 496, 27, 10, Theme.Gold, FontStyle.Bold);
                AddMetric("Цена", section.Before.PartCost, section.After.PartCost, 32);
                AddMetric("Мощность", section.Before.PowerKw, section.After.PowerKw, 55, higherIsBetter: true);
                AddMetric("Время круга", section.Before.LapSeconds, section.After.LapSeconds, 78);

                void AddMetric(string name, double current, double next, int y, bool higherIsBetter = false)
                {
                    Theme.AddLabel(panel, name, 12, y, 148, 22, 10, Theme.Muted);
                    var impact = ParameterImpact.Compare(current, next);
                    Theme.AddLabel(panel, impact.Description, 160, y, 348, 22, 10, ImpactColor(impact, higherIsBetter));
                }
            }

            Theme.AddLabel(dialog, $"Значительное — от {ParameterImpact.SignificantPercent}%\r\n" +
                $"Среднее — от {ParameterImpact.ModeratePercent}% до {ParameterImpact.SignificantPercent}% (не включительно)\r\n" +
                $"Незначительное — меньше {ParameterImpact.ModeratePercent}%",
                20, 257, 345, 78, 10, Theme.Muted);

            var close = Theme.Btn("Закрыть", Theme.Card, Theme.Fg);
            close.Bounds = new Rectangle(398, 295, 142, 39);
            close.DialogResult = DialogResult.OK;
            dialog.Controls.Add(close);
            dialog.AcceptButton = close;
            dialog.CancelButton = close;
            dialog.ActiveControl = close;
            dialog.ShowDialog(owner);
        }

        private static Color ImpactColor(ParameterImpact impact, bool higherIsBetter)
        {
            if (impact.Magnitude == ImpactMagnitude.None) return Theme.Fg;

            var palette = impact.Increased == higherIsBetter ? FavorableColors : UnfavorableColors;
            return palette[(int)impact.Magnitude - 1];
        }
    }

    // Гонка и результаты

    internal sealed class RaceScreen : UserControl
    {
        private readonly TrackView view = new TrackView();
        private readonly Timer timer = new Timer();
        private readonly Stopwatch watch = new Stopwatch();
        private readonly RaceStart start;
        private readonly RacePlayback playback = new RacePlayback();
        private readonly Label clock;
        private readonly RaceTiming timing;
        private readonly CompetitorRun playerLap;
        private CompetitorRun player;
        private readonly CompetitorRun opponent;
        private readonly Label reactions;
        private readonly double opponentReaction;
        private int signalTick;
        private int selectedSpeed = 1;

        public event Action<RaceResult> Finished;

        public RaceScreen(GameSession session, Random random)
        {
            start = new RaceStart(0.65 + random.NextDouble() * 1.15);
            opponentReaction = RaceStart.PickOpponentReaction(random);
            BackColor = Theme.Bg;
            playerLap = RaceSimulator.Run(session.PlayerConfig, session.Track);
            player = playerLap.WithStartDelay(RaceStart.ReactionLimitSeconds);
            opponent = RaceSimulator.Run(session.OpponentConfig, session.Track).WithStartDelay(opponentReaction);

            view.Bounds = new Rectangle(16, 16, 894, 708);
            view.Setup(session.Track, player, opponent, session.PlayerColor, session.OpponentColor, "ВЫ", "СОПЕРНИК");
            view.StartLights = 0;
            Controls.Add(view);

            var heading = Theme.Lbl("Круг 1 из 1", 23, Theme.Fg, FontStyle.Bold);
            Theme.Place(this, heading, new Rectangle(930, 34, 230, 54));

            clock = Theme.Lbl("0.00 с", 17, Theme.Fg);
            Theme.Place(this, clock, new Rectangle(930, 92, 230, 50));
            var trackName = Theme.Lbl(Track.Name, 13, Theme.Muted, FontStyle.Bold);
            Theme.Place(this, trackName, new Rectangle(930, 284, 230, 42));
            AddLegend("Вы", session.PlayerColor, 174);
            AddLegend("Соперник", session.OpponentColor, 224);

            timing = new RaceTiming(session, player, opponent) { Bounds = new Rectangle(926, 349, 238, 150) };
            Controls.Add(timing);
            AddPlaybackControls();

            reactions = Theme.Lbl("", 10, Theme.Muted);
            Theme.Place(this, reactions, new Rectangle(930, 626, 230, 54));
            var retire = Theme.Btn("Сойти с дистанции", Theme.Card, Theme.Fg, 11);
            retire.Click += (s, e) => FinishDisqualified(RacePenalty.Retired);
            Theme.Place(this, retire, new Rectangle(930, 688, 230, 40));
            timer.Interval = 16;
            timer.Tick += OnTick;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (watch.IsRunning) return;
            watch.Start();
            timer.Start();
        }

        private void AddLegend(string name, Color color, int y)
        {
            var swatch = new Panel { BackColor = color, BorderStyle = BorderStyle.FixedSingle,
                Bounds = new Rectangle(930, y + 9, 24, 24) };
            Controls.Add(swatch);
            var label = Theme.Lbl(name, 13);
            Theme.Place(this, label, new Rectangle(968, y, 192, 42));
        }

        private void AddPlaybackControls()
        {
            var caption = Theme.Lbl("СКОРОСТЬ ПРОСМОТРА", 10, Theme.Muted, FontStyle.Bold);
            Theme.Place(this, caption, new Rectangle(930, 531, 230, 26));

            int[] speeds = { 1, 2, 10 };
            var buttons = new Button[speeds.Length];
            for (int i = 0; i < speeds.Length; i++)
            {
                int speed = speeds[i];
                var button = Theme.Btn($"×{speed}", Theme.Card, Theme.Fg);
                button.Bounds = new Rectangle(930 + 78 * i, 567, 74, 42);
                button.AccessibleName = $"Скорость просмотра ×{speed}";
                button.Click += (s, e) =>
                {
                    selectedSpeed = speed;
                    if (start.ReactionTime.HasValue)
                        playback.SetSpeed(speed, watch.Elapsed.TotalSeconds - start.SignalTime.Value);
                    RefreshButtons();
                };
                buttons[i] = button;
                Controls.Add(button);
            }
            RefreshButtons();

            void RefreshButtons()
            {
                for (int i = 0; i < buttons.Length; i++)
                {
                    bool selected = speeds[i] == selectedSpeed;
                    buttons[i].BackColor = selected ? Theme.Accent : Theme.Card;
                    buttons[i].FlatAppearance.MouseOverBackColor = selected ? Theme.Accent : Theme.CardHi;
                    buttons[i].AccessibleDescription = selected ? "Выбрано" : "";
                }
            }
        }

        public void PressStart(int keyTick)
        {
            if (!watch.IsRunning || start.ReactionTime.HasValue) return;

            double now = watch.Elapsed.TotalSeconds;
            // Время сообщения сохраняет порядок событий, даже если нажатие ждало в очереди Windows.
            double pressedAt = start.SignalTime is double signal
                ? signal + unchecked(keyTick - signalTick) / 1000.0
                : now;
            start.Press(pressedAt);
            if (start.Penalty != RacePenalty.None)
            {
                FinishDisqualified(start.Penalty);
                return;
            }

            double reaction = start.ReactionTime.Value;
            player = playerLap.WithStartDelay(reaction);
            view.SetPlayerRun(player);
            timing.SetPlayerRun(player);
            playback.SetSpeed(selectedSpeed, reaction);
            UpdateRace(now);
        }

        private void OnTick(object sender, EventArgs e)
        {
            double now = watch.Elapsed.TotalSeconds;
            start.Update(now, ShowStartSignal);
            if (start.Penalty != RacePenalty.None)
            {
                FinishDisqualified(start.Penalty);
                return;
            }
            UpdateRace(Math.Max(now, start.SignalTime.GetValueOrDefault()));
        }

        private double ShowStartSignal()
        {
            view.StartLights = 0;
            view.StartSignal = true;
            view.Refresh();
            signalTick = Environment.TickCount;
            return watch.Elapsed.TotalSeconds;
        }

        private void UpdateRace(double now)
        {
            double end = Math.Max(player.TotalTime, opponent.TotalTime);
            double elapsed = start.SignalTime is double signal ? now - signal : 0;
            double time = Math.Min(playback.TimeAt(elapsed), end);
            view.StartLights = start.ReactionTime.HasValue ? null : start.LitLightsAt(now);
            view.StartSignal = start.SignalTime.HasValue;
            view.SimTime = time;
            clock.Text = Theme.Num(time, 2) + " с";
            timing.UpdateTime(time);
            if (start.ReactionTime.HasValue || elapsed >= opponentReaction)
            {
                string yourTime = start.ReactionTime is double reaction ? Theme.Num(reaction, 2) + " с" : "—";
                string rivalTime = elapsed >= opponentReaction ? Theme.Num(opponentReaction, 2) + " с" : "—";
                reactions.Text = $"Ваша реакция   {yourTime}\r\nРеакция соперника   {rivalTime}";
            }
            if (start.ReactionTime.HasValue && time >= end)
                Finish(new RaceResult(player.TotalTime, opponent.TotalTime, start.ReactionTime, opponentReaction));
        }

        private void FinishDisqualified(RacePenalty penalty)
        {
            double? rivalReaction = start.SignalTime.HasValue ? opponentReaction : null;
            Finish(new RaceResult(null, null, start.ReactionTime, rivalReaction, penalty));
        }

        private void Finish(RaceResult result)
        {
            if (!watch.IsRunning) return;

            timer.Stop();
            watch.Stop();
            Finished?.Invoke(result);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Stop();
                timer.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class RaceTiming : Panel
    {
        private const int FirstRowY = 64;
        private const int SecondRowY = 105;
        private CompetitorRun player;
        private readonly CompetitorRun opponent;
        private readonly Panel playerRow;
        private readonly Panel opponentRow;
        private readonly Label playerGap;
        private readonly Label opponentGap;
        private readonly Label playerPlace;
        private readonly Label opponentPlace;

        public RaceTiming(GameSession session, CompetitorRun player, CompetitorRun opponent)
        {
            this.player = player;
            this.opponent = opponent;
            BackColor = Theme.Panel;

            var heading = AddCell(this, "ТАБЛИЦА ГОНКИ", 10, 212, 30, 10, FontStyle.Bold);
            heading.Top = 2;
            AddCell(this, "Команда", 32, 68, 26, 8.5f).Top = 32;
            AddCell(this, "Пилот", 104, 72, 26, 8.5f).Top = 32;
            AddCell(this, "Отрыв, с", 173, 53, 26, 8.5f, align: ContentAlignment.MiddleRight).Top = 32;
            Controls.Add(new Panel { BackColor = Theme.Accent, Bounds = new Rectangle(8, 58, 222, 2) });

            playerRow = AddRow("Diamond", session.PlayerConfig.Pilot, session.PlayerColor, true, out playerPlace, out playerGap);
            opponentRow = AddRow("Apex", session.OpponentConfig.Pilot, session.OpponentColor, false, out opponentPlace, out opponentGap);
            UpdateTime(0);
        }

        public void SetPlayerRun(CompetitorRun run) => player = run;

        public void UpdateTime(double seconds)
        {
            bool playerLeads = player.Leads(opponent, seconds);
            playerRow.Top = playerLeads ? FirstRowY : SecondRowY;
            opponentRow.Top = playerLeads ? SecondRowY : FirstRowY;
            playerPlace.Text = playerLeads ? "1" : "2";
            opponentPlace.Text = playerLeads ? "2" : "1";
            playerGap.Text = seconds <= 0 ? "—" : playerLeads ? "Лидер" : FormatGap(player.GapToLeader(seconds, opponent));
            opponentGap.Text = seconds <= 0 ? "—" : playerLeads ? FormatGap(opponent.GapToLeader(seconds, player)) : "Лидер";
        }

        private Panel AddRow(string team, Pilot pilot, Color color, bool isPlayer, out Label place, out Label gap)
        {
            var row = new Panel
            {
                Bounds = new Rectangle(8, FirstRowY, 222, 36),
                BackColor = isPlayer ? Theme.CardHi : Theme.Card
            };
            var swatch = new Panel { Bounds = new Rectangle(0, 0, 5, 36), BackColor = color, BorderStyle = BorderStyle.FixedSingle };
            row.Controls.Add(swatch);
            place = AddCell(row, "", 11, 15, 36, 9, FontStyle.Bold);
            AddCell(row, team, 24, 69, 36, 9, FontStyle.Bold);
            string name = pilot.Name.Trim();
            AddCell(row, name.Substring(name.LastIndexOf(' ') + 1), 96, 70, 36, 9);
            gap = AddCell(row, "", 165, 53, 36, 9, FontStyle.Bold, ContentAlignment.MiddleRight);
            Controls.Add(row);
            return row;
        }

        private static string FormatGap(double seconds) => "+" + Theme.Num(seconds, 2);

        private static Label AddCell(Control parent, string text, int x, int width, int height, float size,
            FontStyle style = FontStyle.Regular, ContentAlignment align = ContentAlignment.MiddleLeft)
        {
            var label = Theme.Lbl(text, size, Theme.Fg, style, align);
            label.Bounds = new Rectangle(x, 0, width, height);
            label.AutoEllipsis = true;
            parent.Controls.Add(label);
            return label;
        }
    }

    internal sealed class ResultScreen : UserControl
    {
        public event EventHandler MenuRequested;
        public event EventHandler ReplayRequested;

        public ResultScreen(GameSession session, RaceResult race, IReadOnlyList<Achievement> earned, bool progressSaved)
        {
            BackColor = Theme.Bg;
            bool disqualified = race.Penalty != RacePenalty.None;
            bool won = race.Won;
            int playerCost = session.PlayerConfig.TotalCost;
            int opponentCost = session.OpponentConfig.TotalCost;
            char grade = RaceRating.For(won, playerCost, opponentCost);

            var title = Theme.Lbl(disqualified ? "Дисквалификация" : won ? "Вы выиграли" : "Вы проиграли", 36, Theme.Fg,
                FontStyle.Bold, ContentAlignment.MiddleCenter);
            Theme.Place(this, title, new Rectangle(110, 30, 960, 85));

            string raceSummary = race.Penalty switch
            {
                RacePenalty.FalseStart => "Фальстарт — пробел нажат до выключения огней",
                RacePenalty.MissedStart => "Пропущен старт — прошло больше 1 секунды",
                RacePenalty.Retired => "Вы сошли с дистанции",
                _ => $"Разница   {Theme.Num(Math.Abs(race.PlayerTime.Value - race.OpponentTime.Value), 2)} с"
            };
            string mode = session.StandardDifficulty is Difficulty level ? DifficultyInfo.Title(level) : "Настраиваемая сложность";
            var gap = Theme.Lbl($"{mode}   ·   {raceSummary}", 15, Theme.Muted, align: ContentAlignment.MiddleCenter);
            Theme.Place(this, gap, new Rectangle(110, 115, 960, 40));
            var rating = Theme.Lbl($"Оценка {grade}   ·   {RaceRating.Describe(grade)}", 17, won ? Theme.Gold : Theme.Bad,
                FontStyle.Bold, ContentAlignment.MiddleCenter);
            Theme.Place(this, rating, new Rectangle(110, 160, 960, 43));

            AddSummary(55, "Ваш болид", session.PlayerConfig, disqualified ? "DSQ" : FormatTime(race.PlayerTime), race.PlayerReaction);
            AddSummary(607, "Соперник", session.OpponentConfig, FormatTime(race.OpponentTime), race.OpponentReaction);

            int difference = playerCost - opponentCost;
            string comparison = difference == 0 ? "Обе сборки стоят одинаково" :
                $"Ваша сборка {(difference < 0 ? "дешевле" : "дороже")} на {Theme.Money(Math.Abs(difference))}";
            var costs = Theme.Lbl(comparison, 15, Theme.Fg, FontStyle.Bold, ContentAlignment.MiddleCenter);
            Theme.Place(this, costs, new Rectangle(110, 540, 960, 34));

            if (earned.Count > 0)
            {
                string names = string.Join("  ·  ", earned.Select(achievement => achievement.Name));
                var unlocked = Theme.Lbl($"Открыто   {names}", 11, Theme.Gold,
                    FontStyle.Bold, ContentAlignment.MiddleCenter);
                Theme.Place(this, unlocked, new Rectangle(55, 574, 1070, 42));
            }

            var menu = Theme.Btn("Вернуться в меню", Theme.Card, Theme.Fg, 15);
            menu.Click += (s, e) => MenuRequested?.Invoke(this, EventArgs.Empty);
            Theme.Place(this, menu, new Rectangle(260, 618, 320, 62));

            var replay = Theme.Btn("Сыграть снова", Theme.Accent, Theme.Fg, 15);
            replay.Click += (s, e) => ReplayRequested?.Invoke(this, EventArgs.Empty);
            Theme.Place(this, replay, new Rectangle(600, 618, 320, 62));

            if (!progressSaved)
                Theme.AddLabel(this, "Не удалось сохранить прогресс достижений.", 110, 686, 960, 34, 11, Theme.Bad,
                    align: ContentAlignment.MiddleCenter);
        }

        private static string FormatTime(double? seconds) =>
            seconds.HasValue ? Theme.Num(seconds.Value, 2) + " с" : "—";

        private void AddSummary(int x, string heading, KartConfig kart, string time, double? reaction)
        {
            var card = new Panel { Bounds = new Rectangle(x, 220, 518, 307), BackColor = Theme.Card };
            Controls.Add(card);
            var title = Theme.Lbl($"{heading}   ·   {time}", 20, Theme.Fg, FontStyle.Bold);
            Theme.Place(card, title, new Rectangle(22, 16, 470, 55));
            var start = Theme.Lbl($"Реакция на старте   {FormatTime(reaction)}", 11, Theme.Muted);
            Theme.Place(card, start, new Rectangle(22, 69, 470, 26));

            var drive = kart.CreatePowertrain();
            var summary = Theme.Lbl(
                $"Тип   {drive.Name}\r\nНазвание   {kart.PowertrainName}\r\nЦена двигателя   {Theme.Money(drive.CostRub)}\r\n" +
                $"Пилот   {kart.Pilot.Name}\r\nГонорар   {Theme.Money(kart.Pilot.Salary)}", 14, Theme.Fg,
                align: ContentAlignment.TopLeft);
            Theme.Place(card, summary, new Rectangle(22, 103, 470, 152));
            var total = Theme.Lbl($"Стоимость сборки   {Theme.Money(kart.TotalCost)}", 15, Theme.Gold, FontStyle.Bold);
            Theme.Place(card, total, new Rectangle(22, 259, 470, 36));
        }
    }

    internal static class SochiMap
    {
        // Осевая линия на схеме в пикселях, начиная со стартовой прямой.
        private static readonly PointF[] Centerline =
        {
            new PointF(1288.2f, 257.8f), new PointF(1171.5f, 408.5f), new PointF(1151.0f, 428.0f),
            new PointF(1126.5f, 444.5f), new PointF(1082.5f, 462.0f), new PointF(670.0f, 533.5f),
            new PointF(662.5f, 527.5f), new PointF(657.5f, 504.5f), new PointF(650.5f, 493.5f),
            new PointF(595.5f, 431.0f), new PointF(561.5f, 403.0f), new PointF(528.5f, 390.0f),
            new PointF(506.0f, 386.5f), new PointF(475.5f, 389.0f), new PointF(444.5f, 400.0f),
            new PointF(419.5f, 416.5f), new PointF(402.5f, 435.0f), new PointF(385.0f, 466.5f),
            new PointF(377.0f, 500.0f), new PointF(378.0f, 527.0f), new PointF(383.0f, 549.0f),
            new PointF(420.5f, 641.5f), new PointF(416.5f, 656.0f), new PointF(394.0f, 669.5f),
            new PointF(175.5f, 774.5f), new PointF(158.5f, 777.5f), new PointF(144.5f, 766.5f),
            new PointF(99.5f, 637.5f), new PointF(95.5f, 614.0f), new PointF(97.5f, 589.0f),
            new PointF(118.0f, 516.0f), new PointF(122.5f, 507.0f), new PointF(130.5f, 502.5f),
            new PointF(319.5f, 492.0f), new PointF(326.5f, 487.5f), new PointF(344.5f, 440.5f),
            new PointF(347.5f, 422.0f), new PointF(305.0f, 255.5f), new PointF(307.0f, 244.0f),
            new PointF(316.0f, 236.5f), new PointF(370.5f, 218.5f), new PointF(424.5f, 210.5f),
            new PointF(483.0f, 212.5f), new PointF(541.5f, 224.5f), new PointF(605.0f, 242.5f),
            new PointF(655.0f, 261.0f), new PointF(706.5f, 286.5f), new PointF(805.5f, 342.0f),
            new PointF(856.5f, 363.0f), new PointF(897.0f, 371.5f), new PointF(939.0f, 372.5f),
            new PointF(1012.0f, 360.0f), new PointF(1016.5f, 365.5f), new PointF(1029.5f, 421.5f),
            new PointF(1039.5f, 429.0f), new PointF(1059.0f, 432.5f), new PointF(1087.5f, 426.0f),
            new PointF(1109.5f, 412.5f), new PointF(1169.5f, 338.0f), new PointF(1168.0f, 330.5f),
            new PointF(1132.5f, 298.5f), new PointF(1130.5f, 286.0f), new PointF(1133.0f, 279.0f),
            new PointF(1275.5f, 91.0f), new PointF(1280.0f, 87.5f), new PointF(1289.0f, 89.0f),
            new PointF(1374.0f, 137.0f), new PointF(1375.5f, 146.5f), new PointF(1370.5f, 156.5f),
            new PointF(1308.5f, 231.5f)
        };

        private static readonly double[] Distances = Measure();

        // Сопоставление поворотов в симуляции и на схеме: масштаб рисунка местами отличается.
        private static readonly double[] TrackAnchors =
            { 0, 0.03428, 0.16465, 0.27250, 0.39027, 0.46741, 0.58342, 0.77317, 0.83467, 0.85408, 0.91812, 0.94580, 1 };
        private static readonly int[] MapAnchors =
            { 0, 1, 5, 18, 25, 32, 39, 52, 58, 62, 65, 67, Centerline.Length };

        public static PointF PositionAt(double progress)
        {
            double distance = MapDistance(Limits.Clamp(progress, 0, 1));
            if (distance == Distances[Distances.Length - 1]) return Centerline[0];

            int index = Array.BinarySearch(Distances, distance);
            if (index >= 0) return Centerline[index];

            int next = ~index;
            var a = Centerline[next - 1];
            var b = Centerline[next % Centerline.Length];
            float fraction = (float)((distance - Distances[next - 1]) / (Distances[next] - Distances[next - 1]));
            return new PointF(a.X + (b.X - a.X) * fraction, a.Y + (b.Y - a.Y) * fraction);
        }

        private static double MapDistance(double progress)
        {
            int index = Array.BinarySearch(TrackAnchors, progress);
            if (index >= 0) return Distances[MapAnchors[index]];
            int next = ~index;
            int previous = next - 1;
            double length = TrackAnchors[next] - TrackAnchors[previous];
            double t = (progress - TrackAnchors[previous]) / length;
            double first = Distances[MapAnchors[previous]];
            double last = Distances[MapAnchors[next]];

            double Slope(int segment) => (Distances[MapAnchors[segment + 1]] - Distances[MapAnchors[segment]]) /
                (TrackAnchors[segment + 1] - TrackAnchors[segment]);
            double slope = (last - first) / length;
            double firstSlope = Math.Min(slope, Slope(previous == 0 ? TrackAnchors.Length - 2 : previous - 1));
            double lastSlope = Math.Min(slope, Slope(next == TrackAnchors.Length - 1 ? 0 : next));
            // Монотонная интерполяция сохраняет скорость непрерывной на границах участков.
            return first + (last - first) * t * t * (3 - 2 * t) +
                length * t * (1 - t) * (firstSlope * (1 - t) - lastSlope * t);
        }

        private static double[] Measure()
        {
            var distances = new double[Centerline.Length + 1];
            for (int i = 0; i < Centerline.Length; i++)
            {
                var a = Centerline[i];
                var b = Centerline[(i + 1) % Centerline.Length];
                double dx = b.X - a.X, dy = b.Y - a.Y;
                distances[i + 1] = distances[i] + Math.Sqrt(dx * dx + dy * dy);
            }
            return distances;
        }
    }

    internal abstract class CanvasControl : Control
    {
        protected CanvasControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
    }

    internal sealed class DifficultyCard : CanvasControl
    {
        public Difficulty Level { get; }
        private bool selected;
        public bool Selected { get { return selected; } set { selected = value; Invalidate(); } }

        public DifficultyCard(Difficulty level)
        {
            Level = level;
            Cursor = Cursors.Hand;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);
            var r = new RectangleF(1.5f, 1.5f, Width - 3f, Height - 3f);
            using (var br = new SolidBrush(selected ? Theme.CardHi : Theme.Card)) Gfx.FillRound(g, br, r, 14);
            using (var pen = new Pen(selected ? Theme.Accent : Theme.Line, selected ? 3f : 1.5f)) Gfx.DrawRound(g, pen, r, 14);

            using var large = Theme.F(17f, FontStyle.Bold);
            using var small = Theme.F(9f);
            Gfx.Text(g, DifficultyInfo.Title(Level), large, Theme.Fg, new RectangleF(16, 10, Width - 32, 34));
            Gfx.Text(g, DifficultyInfo.Description(Level), small, Theme.Muted, new RectangleF(16, 42, Width - 32, 38), StringAlignment.Near, StringAlignment.Near, true);
            Gfx.Text(g, "Ваш бюджет", small, Theme.Muted, new RectangleF(16, 100, Width - 32, 20));
            Gfx.Text(g, Theme.Money(DifficultyInfo.PlayerBudget(Level)), large, Theme.Good, new RectangleF(16, 122, Width - 32, 35));
        }
    }

    internal sealed class TrackView : CanvasControl
    {
        private readonly Bitmap map = LoadMap();
        private RectangleF imageBounds;
        private Track track;
        private CompetitorRun runA, runB;
        private Color colorA, colorB;
        private string nameA = "Вы", nameB = "Соперник";
        private double simTime;
        private readonly List<PointF> trailA = new List<PointF>();
        private readonly List<PointF> trailB = new List<PointF>();
        public int? StartLights { get; set; }
        public bool StartSignal { get; set; }

        public void SetPlayerRun(CompetitorRun player) => runA = player;

        private static Bitmap LoadMap()
        {
            using var stream = typeof(TrackView).Assembly.GetManifestResourceStream("DiamondKartCup.SochiMap");
            using var original = new Bitmap(stream);
            return new Bitmap(original);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) map?.Dispose();
            base.Dispose(disposing);
        }

        public void Setup(Track t, CompetitorRun a, CompetitorRun b, Color ca, Color cb, string na, string nb)
        {
            track = t; runA = a; runB = b; colorA = ca; colorB = cb; nameA = na; nameB = nb;
            simTime = 0;
            trailA.Clear(); trailB.Clear();
            Relayout();
            Invalidate();
        }

        private void Relayout()
        {
            if (track == null || Width <= 0 || Height <= 0) return;
            float scale = Math.Min((float)Width / map.Width, (float)Height / map.Height);
            float width = map.Width * scale;
            float height = map.Height * scale;
            imageBounds = new RectangleF((Width - width) / 2, (Height - height) / 2, width, height);
            trailA.Clear();
            trailB.Clear();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Relayout();
        }

        public double SimTime
        {
            get { return simTime; }
            set
            {
                simTime = value;
                if (track != null && runA != null)
                {
                    Push(trailA, runA);
                    Push(trailB, runB);
                }
                Invalidate();
            }
        }

        private PointF Where(CompetitorRun run)
        {
            var point = SochiMap.PositionAt(run.DistanceAt(simTime) / track.Length);
            return new PointF(imageBounds.Left + point.X * imageBounds.Width / map.Width,
                imageBounds.Top + point.Y * imageBounds.Height / map.Height);
        }

        private void Push(List<PointF> trail, CompetitorRun run)
        {
            var p = Where(run);
            if (trail.Count == 0 || Math.Abs(trail[trail.Count - 1].X - p.X) + Math.Abs(trail[trail.Count - 1].Y - p.Y) > 3f)
            {
                trail.Add(p);
                if (trail.Count > 40) trail.RemoveAt(0);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Color.White);
            if (track == null || imageBounds.IsEmpty) return;

            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(map, imageBounds);

            DrawTrail(g, trailA, colorA);
            DrawTrail(g, trailB, colorB);
            if (runA != null)
            {
                var a = Where(runA);
                var b = Where(runB);
                if (Math.Abs(a.X - b.X) < 19 && Math.Abs(a.Y - b.Y) < 19)
                {
                    using (var ring = new Pen(colorB, 4f))
                        g.DrawEllipse(ring, b.X - 12, b.Y - 12, 24, 24);
                    DrawCar(g, a, colorA, nameA + " / " + nameB);
                }
                else
                {
                    DrawCar(g, b, colorB, nameB);
                    DrawCar(g, a, colorA, nameA);
                }
            }

            if (StartLights is int lights) DrawStartLights(g, lights);
        }

        private void DrawStartLights(Graphics g, int lit)
        {
            const int diameter = 70, spacing = 86;
            const int groupWidth = (RaceStart.LightCount - 1) * spacing + diameter;
            float x = (Width - groupWidth) / 2f;
            float y = Height * 0.55f - 118;
            float left = x - 34;
            const int panelWidth = groupWidth + 68;
            using var panel = new SolidBrush(Color.FromArgb(244, 16, 18, 24));
            using var red = new SolidBrush(Color.FromArgb(255, 48, 48));
            using var dark = new SolidBrush(Color.FromArgb(65, 68, 74));
            using var outline = new Pen(Color.FromArgb(126, 130, 139), 2f);
            Gfx.FillRound(g, panel, new RectangleF(left, y, panelWidth, 236), 18);

            for (int i = 0; i < RaceStart.LightCount; i++)
            {
                var lamp = new RectangleF(x + i * spacing, y + 28, diameter, diameter);
                g.FillEllipse(i < lit ? red : dark, lamp);
                g.DrawEllipse(outline, lamp);
            }

            using var titleFont = Theme.F(23, FontStyle.Bold);
            using var instructionFont = Theme.F(12);
            string prompt = StartSignal ? "ПРОБЕЛ!" : "Ждите выключения огней";
            Gfx.Text(g, prompt, titleFont, StartSignal ? Theme.Gold : Theme.Fg,
                new RectangleF(left, y + 116, panelWidth, 48), StringAlignment.Center);
            Gfx.Text(g, "Нажмите пробел в течение 1 с после сигнала.", instructionFont, Theme.Fg,
                new RectangleF(left, y + 169, panelWidth, 25), StringAlignment.Center);
            Gfx.Text(g, "Фальстарт или пропуск старта — DSQ.", instructionFont, Theme.Muted,
                new RectangleF(left, y + 197, panelWidth, 25), StringAlignment.Center);
        }

        private static void DrawTrail(Graphics g, List<PointF> trail, Color c)
        {
            for (int i = 1; i < trail.Count; i++)
            {
                int alpha = (int)(170.0 * i / trail.Count);
                using (var pen = new Pen(Color.FromArgb(alpha, c), 4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLine(pen, trail[i - 1], trail[i]);
            }
        }

        private static void DrawCar(Graphics g, PointF p, Color c, string label)
        {
            using (var sh = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillEllipse(sh, p.X - 8, p.Y - 6, 18, 18);
            using (var br = new SolidBrush(c)) g.FillEllipse(br, p.X - 9, p.Y - 9, 18, 18);
            using (var border = new Pen(Color.FromArgb(32, 36, 40), 3.5f))
                g.DrawEllipse(border, p.X - 9, p.Y - 9, 18, 18);
            using (var pen = new Pen(Color.White, 1.4f)) g.DrawEllipse(pen, p.X - 9, p.Y - 9, 18, 18);
            var r = new RectangleF(p.X - 67, p.Y - 33, 134, 18);
            using (var br = new SolidBrush(Color.FromArgb(170, 16, 18, 24))) Gfx.FillRound(g, br, r, 6);
            using var font = Theme.F(8.5f, FontStyle.Bold);
            Gfx.Text(g, label, font, Color.White, r, StringAlignment.Center);
        }
    }

    // Оформление окон

    internal static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(8, 8, 8);
        public static readonly Color Panel = Color.FromArgb(20, 20, 20);
        public static readonly Color Card = Color.FromArgb(28, 28, 28);
        public static readonly Color CardHi = Color.FromArgb(43, 43, 43);
        public static readonly Color Line = Color.FromArgb(76, 76, 76);
        public static readonly Color Fg = Color.FromArgb(255, 255, 255);
        public static readonly Color Muted = Color.FromArgb(185, 185, 185);
        public static readonly Color Accent = Color.FromArgb(224, 0, 0);
        public static readonly Color Good = Color.FromArgb(245, 245, 245);
        public static readonly Color Bad = Color.FromArgb(255, 106, 106);
        public static readonly Color Gold = Color.FromArgb(255, 200, 60);

        private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static Font F(float size, FontStyle style = FontStyle.Regular) =>
            new Font("Segoe UI", size, style, GraphicsUnit.Point);

        public static string Money(double v) => string.Format(Ru, "{0:N0} ₽", Math.Round(v));

        public static T Place<T>(Control parent, T control, Rectangle bounds) where T : Control
        {
            control.Bounds = bounds;
            parent.Controls.Add(control);
            return control;
        }

        public static Label AddLabel(Control parent, string text, int x, int y, int width, int height,
            float size, Color? color = null, FontStyle style = FontStyle.Regular,
            ContentAlignment align = ContentAlignment.MiddleLeft, bool ellipsis = false)
        {
            var label = Lbl(text, size, color, style, align);
            label.AutoEllipsis = ellipsis;
            return Place(parent, label, new Rectangle(x, y, width, height));
        }

        public static void FilterInput(TextBox input, Func<string, bool> isValid)
        {
            string previous = input.Text;
            input.TextChanged += (sender, args) =>
            {
                if (isValid(input.Text))
                {
                    previous = input.Text;
                    return;
                }
                int caret = Math.Min(input.SelectionStart, previous.Length);
                input.Text = previous;
                input.SelectionStart = caret;
            };
        }

        public static string Num(double v, int decimals) => v.ToString("F" + decimals, Inv);

        public static Label Lbl(string text, float size = 10f, Color? color = null,
            FontStyle style = FontStyle.Regular, ContentAlignment align = ContentAlignment.MiddleLeft)
        {
            return new Label
            {
                Text = text, AutoSize = false, Font = F(size, style), ForeColor = color ?? Fg,
                BackColor = Color.Transparent, TextAlign = align
            };
        }

        public static Button Btn(string text, Color back, Color fore, float size = 11f)
        {
            var b = new Button
            {
                Text = text, FlatStyle = FlatStyle.Flat, BackColor = back, ForeColor = fore,
                Font = F(size, FontStyle.Bold), Cursor = Cursors.Hand, UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(
                Math.Min(255, back.R + 22), Math.Min(255, back.G + 22), Math.Min(255, back.B + 22));
            return b;
        }

        public static ComboBox Combo(params string[] items)
        {
            var c = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat,
                BackColor = CardHi, ForeColor = Fg, Font = F(10f)
            };
            c.Items.AddRange(items);
            return c;
        }
    }

    internal static class Gfx
    {
        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            float d = radius * 2f;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, Brush b, RectangleF r, float radius)
        {
            using (var p = RoundRect(r, radius)) g.FillPath(b, p);
        }

        public static void DrawRound(Graphics g, Pen pen, RectangleF r, float radius)
        {
            using (var p = RoundRect(r, radius)) g.DrawPath(pen, p);
        }

        public static void Text(Graphics g, string s, Font f, Color c, RectangleF r,
            StringAlignment h = StringAlignment.Near, StringAlignment v = StringAlignment.Center, bool wrap = false)
        {
            using (var br = new SolidBrush(c))
            using (var sf = new StringFormat { Alignment = h, LineAlignment = v, Trimming = StringTrimming.EllipsisCharacter })
            {
                if (!wrap) sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(s, f, br, r, sf);
            }
        }
    }
}
