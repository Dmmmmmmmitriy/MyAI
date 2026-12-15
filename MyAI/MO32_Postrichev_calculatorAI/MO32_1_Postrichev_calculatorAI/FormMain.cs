using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using MO32_1_Postrichev_calculatorAI.NeuroNet;
using System.IO;

namespace MO32_1_Postrichev_calculatorAI
{
    public partial class FormMain : Form
    {

        private double[] inputPixels;
        private Network network;

        public FormMain()
        {
            InitializeComponent();

            inputPixels = new double[15];
            network = new Network();

            //ЕДИНСТВЕННАЯ серия графика (создана в Designer): один поток точек,
            //одна шкала Y, сквозная ось X; этап помечается цветом каждой точки
            chart_Eavr.Series[0].BorderWidth = 3;
        }

        private void Changing_State_Pixel_Button(object sender, EventArgs e)
        {
            if (((Button)sender).BackColor == Color.White)
            {
                ((Button)sender).BackColor = Color.Black;
                inputPixels[((Button)sender).TabIndex] = 1d;
            }
            else
            {
                ((Button)sender).BackColor = Color.White;
                inputPixels[((Button)sender).TabIndex] = 0d;
            }
        }

        private void button_SaveTraineSample_Click(object sender, EventArgs e)
        {
            string path = AppDomain.CurrentDomain.BaseDirectory + "traine.txt";
            string tmpstr = numericUpDownNumber.Value.ToString();

            for (int i = 0; i < inputPixels.Length; i++)
            {
                tmpstr += " " + inputPixels[i].ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            tmpstr += "\n";

            File.AppendAllText(path, tmpstr);
        }

        private void button_SaveTestSample_Click(object sender, EventArgs e)
        {
            string path = AppDomain.CurrentDomain.BaseDirectory + "test.txt";
            string tmpstr = numericUpDownNumber.Value.ToString();

            for (int i = 0; i < inputPixels.Length; i++)
            {
                tmpstr += " " + inputPixels[i].ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            tmpstr += "\n";

            File.AppendAllText(path, tmpstr);
        }

        private void Button_Recognize_Click(object sender, EventArgs e)
        {
            network.ForwardPass(inputPixels);
            label_Output.Text = network.Fact.ToList().IndexOf(network.Fact.Max()).ToString();
            label_Probability.Text = (100 * network.Fact.Max()).ToString("0.00") + " %";
        }

        private void buttonTraine_Click(object sender, EventArgs e)
        {
            network.Traine(network);

            //новая порция эпох продолжается ИЗ последней нарисованной точки,
            //кем бы она ни была — эпохой обучения или замером теста
            Series s = chart_Eavr.Series[0];
            int startX = s.Points.Count > 0 ? (int)s.Points.Last().XValue : 0;

            for (int i = 0; i < network.E_error_avr.Length; i++)
            {
                int idx = s.Points.AddXY(startX + i + 1, network.E_error_avr[i]);
                s.Points[idx].Color = Color.DarkViolet; //этап: обучение
            }

            MessageBox.Show("Обучение успешно завершено.", "Информация",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void buttonTest_Click(object sender, EventArgs e)
        {
            network.Test();

            //контрольные замеры продолжаются ИЗ последней точки обучения (или теста)
            Series s = chart_Eavr.Series[0];
            int startX = s.Points.Count > 0 ? (int)s.Points.Last().XValue : 0;

            for (int i = 0; i < network.E_error_avr.Length; i++)
            {
                int idx = s.Points.AddXY(startX + i + 1, network.E_error_avr[i]);
                s.Points[idx].Color = Color.OrangeRed; //этап: тестирование
            }

            MessageBox.Show("Тестирование успешно завершено.\n" +
                "Средняя энергия ошибки: " + network.E_error_avr[0].ToString("0.0000") + "\n" +
                "Точность распознавания: " + network.Accuracy.ToString("0.0") + " %",
                "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}