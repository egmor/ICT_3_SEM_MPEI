using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Lab8
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.Run(new SplashForm());  
            Application.Run(new MenuForm());   
        }
    }

    class BaseForm : Form
    {
        protected BaseForm(string title, int w, int h, int rgb1, int rgd2, int rgb3)
        {
            Text = title; ClientSize = new Size(w, h);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(rgb1, rgd2, rgb3);
            ForeColor = Color.WhiteSmoke;
            Font = new Font("Consolas", 15);
        }
        protected T Add<T>(T c, int x, int y, int w, int h, string text = null) where T : Control
        {
            c.SetBounds(x, y, w, h);
            if (text != null) c.Text = text;
            Controls.Add(c);
            return c;
        }
        protected static void DigitsOnly(object s, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
        }
    }

    // ---------- загрузочный экран ----------
    class SplashForm : BaseForm
    {
        public SplashForm() : base("miricia", 800, 340, 0, 0, 0)
        {
            FormBorderStyle = FormBorderStyle.None; ClientSize = new Size(800, 340);

            var logo = Add(new PictureBox(), 50, 0, 700, 270);
            logo.SizeMode = PictureBoxSizeMode.Zoom;
            string path = Path.Combine(Application.StartupPath, "loading_screen.png");
            if (File.Exists(path)) logo.Image = Image.FromFile(path);

            var bar = Add(new ProgressBar(), 50, 270, 700, 16);
            var timer = new System.Windows.Forms.Timer { Interval = 30 };   
            timer.Tick += (s, e) =>
            {
                if (bar.Value >= 100) { timer.Stop(); Close(); }
                else bar.Value += 2;
            };
            timer.Start();
        }
    }

    // ---------- главное меню ----------
    class MenuForm : BaseForm
    {
        public MenuForm() : base("ЛР 8, вариант 14", 1000, 720, 0, 0, 0)
        {
            var logo = Add(new PictureBox(), 890, 610, 100, 100);
            logo.SizeMode = PictureBoxSizeMode.Zoom;

            string logoPath = Path.Combine(Application.StartupPath, "logo.jpg");
            if (File.Exists(logoPath))
                logo.Image = Image.FromFile(logoPath);

            string[] names = { "1. Линейная программа", "2. Циклическая программа", "3. Одномерные массивы",
                               "4. Двумерные массивы", "5. Строки", "6. Регулярные выражения" };
            Func<Form>[] makers = { () => new LinearForm(), () => new CycleForm(), () => new Array1Form(),
                                    () => new Array2Form(), () => new StringsForm(), () => new RegexForm() };
            for (int i = 0; i < 6; i++)
            {
                var maker = makers[i];
                var b = Add(new Button(), 125, 75 + i * 95, 750, 85, names[i]);
                b.BackColor = Color.FromArgb(200 - i * 30, 0 + i * 10, 0 + i * 15);
                b.Click += (s, e) => maker().Show();
            }
        }
    }

    // ---------- 1. Линейная программа ----------
    class LinearForm : BaseForm
    {
        TextBox tbA; Label lbZ;
        public LinearForm() : base("Лин. программа Z = cos(A) + sin(A) + cos(3*A) + sin(3*A)", 500, 115, 30, 0, 0)
        {
            Add(new Label(), 35, 20, 30, 20, "A");
            tbA = Add(new TextBox(), 70, 17, 120, 23);
            tbA.BackColor = Color.FromArgb(255, 255, 255);
            var calc = Add(new Button(), 200, 15, 140, 75, "Расчёт");
            calc.BackColor = Color.FromArgb(0, 200, 0);
            var clr = Add(new Button(), 345, 15, 140, 75, "Очистить");
            clr.BackColor = Color.FromArgb(200, 36, 0);
            lbZ = Add(new Label(), 35, 65, 300, 25, "Z = ");
            calc.Click += (s, e) => Calc();
            clr.Click += (s, e) => { tbA.Clear(); lbZ.Text = "Z = "; tbA.Focus(); };
            tbA.TextChanged += (s, e) => lbZ.Text = "Z = ";

            tbA.KeyPress += (s, e) =>
            {
                if (char.IsDigit(e.KeyChar))
                {
                    int digits = tbA.Text.Count(char.IsDigit);
                    if (digits >= 4 && tbA.SelectedText.Length == 0)
                        e.Handled = true;
                }
            };
        }
        void Calc()
        {
            if (!double.TryParse(tbA.Text.Replace('.', ','), NumberStyles.Float,
                                 new CultureInfo("ru-RU"), out double a))
            { MessageBox.Show("Введите число"); return; }

            double z = Math.Cos(a) + Math.Sin(a) + Math.Cos(3 * a) + Math.Sin(3 * a);
            lbZ.Text = "Z = " + z.ToString("F4");
        }
    }

    // ---------- 2. Циклическая программа: сумма цифр ----------
    class CycleForm : BaseForm
    {
        TextBox textBox1; Label lbRes;
        public CycleForm() : base("Сумма цифр числа", 500, 115, 60, 10, 15)
        {
            Add(new Label(), 15, 20, 70, 20, "Число ");
            textBox1 = Add(new TextBox(), 85, 17, 110, 23);
            var calc = Add(new Button(), 200, 15, 140, 75, "Сумма\nЦифр");
            calc.BackColor = Color.FromArgb(0, 200, 0);
            var clr = Add(new Button(), 345, 15, 140, 75, "Очистить");
            clr.BackColor = Color.FromArgb(200, 36, 0);
            lbRes = Add(new Label(), 15, 60, 300, 25, "Результат: ");
            textBox1.KeyPress += DigitsOnly;
            textBox1.KeyPress += (s, e) =>
            {
                if (char.IsDigit(e.KeyChar))
                {
                    int digits = textBox1.Text.Count(char.IsDigit);
                    if (digits >= 9 && textBox1.SelectedText.Length == 0)
                        e.Handled = true;
                }
            };
            textBox1.TextChanged += (s, e) => lbRes.Text = "Результат: ";
            calc.Click += (s, e) =>
            {
                if (textBox1.Text.Length == 0) return;
                int sum = 0;
                foreach (char c in textBox1.Text) sum += c - '0';
                lbRes.Text = "Результат: " + sum;
            };
            clr.Click += (s, e) => { textBox1.Clear(); lbRes.Text = "Результат: "; };
        }
    }

    // ---------- 3. Одномерный массив ----------
    class Array1Form : BaseForm
    {
        TextBox textBox1, tbSrc, tbSorted; Label lbRes;
        static readonly Random rnd = new Random();
        public Array1Form() : base("Одномерный массив (вар. 14) [размер до 99 элементов]", 480, 330, 90, 20, 30)
        {
            Add(new Label(), 15, 20, 140, 20, "Количество элементов n:");
            textBox1 = Add(new TextBox(), 160, 17, 60, 50);
            textBox1.KeyPress += DigitsOnly;
            textBox1.KeyPress += (s, e) =>
            {
                if (char.IsDigit(e.KeyChar))
                {
                    int digits = textBox1.Text.Count(char.IsDigit);
                    if (digits >= 2 && textBox1.SelectedText.Length == 0)
                        e.Handled = true;
                }
            };
            var go = Add(new Button(), 285, 15, 180, 50, "Выполнить");
            go.BackColor = Color.FromArgb(0, 200, 0);
            Add(new Label(), 15, 55, 200, 20, "Исходный массив:");
            tbSrc = Add(new TextBox(), 15, 75, 450, 80);
            Add(new Label(), 15, 165, 350, 20, "Отсортированный массив:");
            tbSorted = Add(new TextBox(), 15, 185, 450, 80);
            tbSrc.Multiline = tbSorted.Multiline = true;
            tbSrc.ReadOnly = tbSorted.ReadOnly = true;
            tbSrc.ScrollBars = tbSorted.ScrollBars = ScrollBars.Vertical;
            lbRes = Add(new Label(), 15, 265, 450, 60, "");
            go.Click += (s, e) => Run();
        }
        void Run()
        {
            if (!int.TryParse(textBox1.Text, out int n) || n < 1 || n > 99)
            { MessageBox.Show("Введите n от 1 до 99"); return; }

            double[] a = new double[n];
            for (int i = 0; i < n; i++) a[i] = Math.Round(rnd.NextDouble() * 20 - 10, 2);
            tbSrc.Text = string.Join("; ", a.Select(x => x.ToString("F2")));

            double prod = 1;
            for (int i = 0; i < n; i += 2) prod *= a[i];

            for (int i = 0; i < n - 1; i++)
            {
                int min = i;
                for (int j = i + 1; j < n; j++) if (a[j] < a[min]) min = j;
                (a[i], a[min]) = (a[min], a[i]);
            }
            tbSorted.Text = string.Join("; ", a.Select(x => x.ToString("F2")));
            lbRes.Text = "Произведение элементов с нечётными номерами (1, 3, 5, ...): " + prod.ToString("G6");
        }
    }

    // ---------- 4. Двумерный массив ----------
    class Array2Form : BaseForm
    {
        TextBox tbRows, tbCols; DataGridView g1, g2;
        int[,] src, res;                                  
        enum Stage { Empty, Filled, Done, Marked }        
        Stage stage = Stage.Empty;
        static readonly Random rnd = new Random();

        static bool isComplete = true;
        public Array2Form() : base("Двумерный массив [максимальный размер 9x9]", 700, 320, 120, 30, 45)
        {
            Add(new Label(), 15, 20, 80, 20, "Строк:");
            tbRows = Add(new TextBox(), 95, 17, 50, 23);
            Add(new Label(), 150, 20, 110, 20, "Столбцов:");
            tbCols = Add(new TextBox(), 260, 17, 50, 23);
            var fill = Add(new Button(), 320, 12, 120, 40, "Заполнить\nслучайными");
            fill.BackColor = Color.FromArgb(0, 120, 215);
            var go = Add(new Button(), 445, 12, 120, 40, "Выполнить");
            go.BackColor = Color.FromArgb(0, 200, 0);
            var mark = Add(new Button(), 570, 12, 120, 40, "Подсветить\nизменённые");
            mark.BackColor = Color.FromArgb(200, 120, 0);
            fill.Font = go.Font = mark.Font = new Font("Consolas", 10);
            fill.Click += (s, e) => FillRandom();
            mark.Click += (s, e) => HighlightChanged();
            Add(new Label(), 15, 55, 200, 20, "Исходная матрица:");
            g1 = MakeGrid(15, 75);
            Add(new Label(), 355, 55, 200, 20, "Результат:");
            g2 = MakeGrid(355, 75);
            tbRows.KeyPress += DigitsOnly;
            tbRows.KeyPress += (s, e) =>
            {
                if (char.IsDigit(e.KeyChar))
                {
                    int digits = tbRows.Text.Count(char.IsDigit);
                    if (digits >= 1 && tbRows.SelectedText.Length == 0)
                        e.Handled = true;
                }
            };
            tbCols.KeyPress += DigitsOnly;
            tbCols.KeyPress += (s, e) =>
            {
                if (char.IsDigit(e.KeyChar))
                {
                    int digits = tbCols.Text.Count(char.IsDigit);
                    if (digits >= 1 && tbCols.SelectedText.Length == 0)
                        e.Handled = true;
                }
            };
            if (isComplete) go.Click += (s, e) => Run(isComplete);
        }
        DataGridView MakeGrid(int x, int y)
        {
            var g = Add(new DataGridView(), x, y, 318, 228);
            g.AllowUserToAddRows = false; g.ReadOnly = true; g.RowHeadersVisible = false;
            g.ColumnHeadersVisible = false;
            g.BackgroundColor = Color.White;
            g.EnableHeadersVisualStyles = false;

            g.DefaultCellStyle.BackColor = Color.White;
            g.DefaultCellStyle.ForeColor = Color.Black;

            g.DefaultCellStyle.SelectionBackColor = Color.LightSteelBlue;
            g.DefaultCellStyle.SelectionForeColor = Color.Black;

            g.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            g.ClearSelection();
            return g;
        }
        void Fill(DataGridView g, int[,] a)
        {
            int n = a.GetLength(0), m = a.GetLength(1);
            g.Rows.Clear(); g.Columns.Clear();
            for (int j = 0; j < m; j++)
            {
                int idx = g.Columns.Add("c" + j, "");   
                g.Columns[idx].Width = 35;
            }
            for (int i = 0; i < n; i++)
            {
                object[] row = new object[m];
                for (int j = 0; j < m; j++) row[j] = a[i, j];
                g.Rows.Add(row);
            }
        }
        bool ReadSize(out int n, out int m)
        {
            if (!int.TryParse(tbRows.Text, out n) || !int.TryParse(tbCols.Text, out m)
                || n < 1 || m < 1 || n > 9 || m > 9)
            { MessageBox.Show("Введите размеры от 1 до 9"); n = m = 0; return false; }
            return true;
        }
        void FillRandom()
        {
            if (!ReadSize(out int n, out int m)) return;
            src = new int[n, m];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < m; j++) src[i, j] = rnd.Next(-9, 10);
            res = null;
            Fill(g1, src);
            g2.Rows.Clear(); g2.Columns.Clear();
            stage = Stage.Filled;
        }
        void HighlightChanged()
        {
            switch (stage)
            {
                case Stage.Empty:
                    MessageBox.Show("Сначала заполните таблицу случайными числами и нажмите «Выполнить»"); return;
                case Stage.Filled:
                    MessageBox.Show("Сначала нажмите «Выполнить»"); return;
                case Stage.Marked:
                    MessageBox.Show("Изменённые элементы уже подсвечены. Заполните таблицу новыми числами"); return;
            }

            int count = 0;
            for (int i = 0; i < src.GetLength(0); i++)
                for (int j = 0; j < src.GetLength(1); j++)
                    if (src[i, j] != res[i, j])
                    {
                        var c = g2.Rows[i].Cells[j];
                        c.Style.BackColor = Color.FromArgb(252, 237, 194);
                        c.Style.SelectionBackColor = Color.FromArgb(250, 224, 150);
                        count++;
                    }
            g2.ClearSelection();
            stage = Stage.Marked;
            if (count == 0) MessageBox.Show("Изменённых элементов нет");
        }
        void Run(bool isComplete)
        {
            if (stage == Stage.Empty)
            { MessageBox.Show("Сначала заполните таблицу случайными числами"); return; }
            if (stage != Stage.Filled)
            { MessageBox.Show("Таблица уже обработана. Заполните её новыми числами"); return; }
            if (!ReadSize(out int n, out int m)) return;
            if (n != src.GetLength(0) || m != src.GetLength(1))
            { MessageBox.Show("Размеры в полях не совпадают с таблицей. Заполните таблицу новыми числами"); return; }

            int[,] a = (int[,])src.Clone();
            for (int j = 0; j < m; j++)
            {
                int p = -1, q = -1;
                for (int i = 0; i < n && (p < 0 || q < 0); i++)
                {
                    if (p < 0 && a[i, j] > 0) p = i;
                    if (q < 0 && a[i, j] < 0) q = i;
                }
                if (p >= 0 && q >= 0)
                    (a[p, j], a[q, j]) = (a[q, j], a[p, j]);
            }
            res = a;
            Fill(g2, a);
            stage = Stage.Done;
            isComplete = true;
        }
    }

    // ---------- 5. Строки ----------
    class StringsForm : BaseForm
    {
        TextBox tbIn, tbOut;
        public StringsForm() : base("Строки (вар. 14)", 520, 400, 150, 40, 60)
        {
            Add(new Label(), 15, 10, 450, 20, "Введите текст (несколько предложений):");
            tbIn = Add(new TextBox(), 15, 30, 480, 120);
            tbIn.Multiline = true; tbIn.ScrollBars = ScrollBars.Vertical;
            var go = Add(new Button(), 15, 160, 150, 27, "Найти слова");
            go.BackColor = Color.FromArgb(0, 200, 0);
            Add(new Label(), 15, 200, 450, 20, "Слова на гласную и с гласной на конце:");
            tbOut = Add(new TextBox(), 15, 220, 480, 150);
            tbOut.Multiline = true; tbOut.ReadOnly = true; tbOut.ScrollBars = ScrollBars.Vertical;
            go.Click += (s, e) => Run();
        }
        static bool IsVowel(char c) => "аеёиоуыэюяaeiouy".IndexOf(char.ToLower(c)) >= 0;
        void Run()
        {
            char[] seps = { ' ', '\t', '\r', '\n' };
            char[] punct = { '.', ',', '!', '?', ';', ':', '"', '\'', '(', ')', '«', '»', '-', '—', '…' };
            var sb = new StringBuilder();
            int count = 0;
            foreach (string raw in tbIn.Text.Split(seps, StringSplitOptions.RemoveEmptyEntries))
            {
                string w = raw.Trim(punct);
                if (w.Length == 0) continue;
                if (IsVowel(w[0]) && IsVowel(w[w.Length - 1]))
                {
                    sb.Append(w).Append(' ');
                    count++;
                }
            }
            tbOut.Text = count == 0 ? "Таких слов нет" : sb.ToString().Trim() + "\r\n\r\nВсего: " + count;
        }
    }

    // ---------- 6. Регулярные выражения ----------
    class RegexForm : BaseForm
    {
        TextBox tbPath, tbOut;
        public RegexForm() : base("Регулярные выражения (вар. 14)", 530, 400, 180, 50, 75)
        {
            tbPath = Add(new TextBox(), 15, 15, 500, 23);
            tbPath.ReadOnly = true;
            var create = Add(new Button(), 15, 50, 160, 27, "Создать файл");
            create.BackColor = Color.FromArgb(0, 120, 215);
            var open = Add(new Button(), 185, 50, 160, 27, "Открыть файл");
            open.BackColor = Color.FromArgb(125, 125, 125);
            var find = Add(new Button(), 355, 50, 160, 27, "Найти индекс");
            find.BackColor = Color.FromArgb(0, 200, 0);
            tbOut = Add(new TextBox(), 15, 95, 500, 280);
            tbOut.Multiline = true; tbOut.ReadOnly = true; tbOut.ScrollBars = ScrollBars.Vertical;

            create.Click += (s, e) =>
            {
                using var d = new SaveFileDialog { Filter = "Текст (*.txt)|*.txt", FileName = "index.txt" };
                if (d.ShowDialog() != DialogResult.OK) return;
                File.WriteAllText(d.FileName,
                    "Адрес: 125009, г. Москва, ул. Тверская, д. 1.\r\n" +
                    "Санкт-Петербург, 190000, Невский пр., 10; индекс 197376 тоже подходит.\r\n" +
                    "Не индексы: 012345 (начинается с 0), 1234567 (7 цифр), 12345 (5 цифр).\r\n" +
                    "Казань 420111, телефон 8 (843) 555-12-34.\r\n", Encoding.UTF8);
                tbPath.Text = d.FileName;
            };
            open.Click += (s, e) =>
            {
                using var d = new OpenFileDialog { Filter = "Текст (*.txt)|*.txt|Все файлы|*.*" };
                if (d.ShowDialog() == DialogResult.OK) tbPath.Text = d.FileName;
            };
            find.Click += (s, e) =>
            {
                if (!File.Exists(tbPath.Text)) { MessageBox.Show("Сначала создайте или откройте файл"); return; }
                string text = File.ReadAllText(tbPath.Text, Encoding.UTF8);
                var result = new List<string>();
                foreach (Match m in Regex.Matches(text, @"\d+"))
                {
                    string digits = m.Value;
                    if (digits.Length % 6 != 0) continue;
                    for (int i = 0; i < digits.Length; i += 6)
                    {
                        string part = digits.Substring(i, 6);
                        if (part[0] != '0') result.Add(part);
                    }
                }
                tbOut.Text = result.Count == 0
                    ? "Индексы не найдены"
                    : string.Join("\r\n", result) + "\r\n\r\nВсего: " + result.Count;
            };
        }
    }
}