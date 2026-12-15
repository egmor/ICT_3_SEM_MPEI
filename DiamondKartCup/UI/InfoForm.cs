using System;
using System.Drawing;
using System.Windows.Forms;

namespace DiamondKartCup.UI
{
    internal sealed class InfoForm : Form
    {
        private readonly RichTextBox box;

        public InfoForm()
        {
            Text = "Алмаз смерти в игре";
            ClientSize = new Size(1080, 700);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;

            var diagram = new DiamondDiagram { Bounds = new Rectangle(24, 24, 420, 240), BackColor = Theme.Bg };
            Controls.Add(diagram);

            var legend = Theme.Lbl(
                "Три политики форсажа в игре\r\n\r\n" +
                "Приоритет ДВС: DriveForce() берёт форсаж ДВС. Электромотор тянет без форсажа.\r\n\r\n" +
                "Приоритет электромотора: форсаж у электромотора, он сильнее на малых скоростях, но быстрее разряжает батарею.\r\n\r\n" +
                "Синергия: оба форсажа по 65% силы. Нужен блок управления (+18 000 ₽).\r\n\r\n" +
                "Любую из политик вы выбираете в гараже: это и есть «разрешение ромба» вашим гибридом.",
                10.5f, Theme.Muted, FontStyle.Regular, ContentAlignment.TopLeft);
            legend.Bounds = new Rectangle(24, 284, 420, 360);
            Controls.Add(legend);

            box = new RichTextBox
            {
                Bounds = new Rectangle(470, 24, 586, 620), ReadOnly = true, BorderStyle = BorderStyle.None,
                BackColor = Theme.Card, ForeColor = Theme.Fg, Font = Theme.F(10.5f), DetectUrls = false, TabStop = false
            };
            Controls.Add(box);

            var close = Theme.Btn("Понятно", Theme.Accent, Color.White, 11f);
            close.Bounds = new Rectangle(906, 650, 150, 38);
            close.Click += (s, e) => Close();
            Controls.Add(close);
            AcceptButton = close;

            Fill();
        }

        private void Add(string text, Font font, Color color)
        {
            box.SelectionStart = box.TextLength;
            box.SelectionLength = 0;
            box.SelectionFont = font;
            box.SelectionColor = color;
            box.AppendText(text);
        }

        private void Head(string text) => Add(text + "\r\n", Theme.F(12.5f, FontStyle.Bold), Theme.Gold);
        private void Body(string text) => Add(text + "\r\n\r\n", Theme.F(10.5f), Theme.Fg);
        private void Code(string text) => Add(text + "\r\n\r\n", new Font("Consolas", 9.5f), Theme.Good);

        private void Fill()
        {
            Head("Что такое «алмаз смерти»");
            Body("Класс D наследуется от B и C, а они оба наследуются от A. Если B и C по-разному переопределяют один и тот же " +
                 "метод A, то у D два одинаково «законных» варианта, и непонятно, какой из них считать правильным.");

            Head("Как это выглядит в C#");
            Body("В C# нельзя наследоваться от нескольких классов, но можно от нескольких интерфейсов. С C# 8 у методов интерфейса " +
                 "может быть реализация по умолчанию, и ромб снова становится возможным. В игре он такой:");
            Code("IPowertrain                      // база: DriveForce(), Consume(), BoostSource\r\n" +
                 "├─ ICombustionEngine             // переопределяет их «по-ДВС-шному»\r\n" +
                 "└─ IElectricMotor                // переопределяет их «по-электрически»\r\n" +
                 "     └─ IHybridPowertrain        // наследует обоих: конфликт!");

            Head("Что скажет компилятор, если конфликт не разрешить");
            Code("error CS8705: Interface member 'IPowertrain.DriveForce(double)' does not have a\r\n" +
                 "most specific implementation. Neither 'ICombustionEngine.IPowertrain.DriveForce(double)',\r\n" +
                 "nor 'IElectricMotor.IPowertrain.DriveForce(double)' are most specific.");

            Head("Как конфликт разрешён в игре");
            Body("Интерфейс IHybridPowertrain даёт собственную явную реализацию всех трёх спорных членов: " +
                 "DriveForce(), Consume() и BoostSource. Вызвать реализации родителей напрямую нельзя, поэтому их логика вынесена " +
                 "в методы с разными именами (CombustionForce, ElectricForce, BurnFuel, DrainBattery). " +
                 "Гибрид складывает тягу обоих двигателей и решает, чей форсаж включать, по выбранной вами политике.");
            Code("double IPowertrain.DriveForce(double speed, PowertrainState st, bool boost)\r\n" +
                 "{\r\n" +
                 "    Scales(boost, out double si, out double se);   // по политике\r\n" +
                 "    return CombustionForce(speed, si, st) + ElectricForce(speed, se, st);\r\n" +
                 "}");

            Head("Где посмотреть код");
            Body("Файл Core/Powertrain.cs: интерфейсы IPowertrain, ICombustionEngine, IElectricMotor, IHybridPowertrain и классы " +
                 "CombustionEngine, TurboCombustionEngine, ElectricMotor, HybridPowertrain.");
            box.SelectionStart = 0;
            box.ScrollToCaret();
        }
    }
}
