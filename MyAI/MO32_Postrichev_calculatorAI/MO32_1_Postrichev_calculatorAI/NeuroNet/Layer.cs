using System;
using System.IO;

namespace MO32_1_Postrichev_calculatorAI.NeuroNet
{
    abstract class Layer
    {
        //ДЕМО-РЕЖИМ: false — при запуске всегда загружаются НАЧАЛЬНЫЕ (необученные) веса,
        //обученные из trained\ не подтягиваются, сеть распознаёт плохо до нажатия "Обучить".
        //true — прежнее поведение: при старте загружаются обученные веса, если они есть.
        public static bool LoadTrainedOnStart = false;

        protected string name_Layer; //наименование слоя
        string pathDirInitial; //каталог начальных весов (корень проекта\memory)
        string pathFileInitial; //файл начальных весов
        string pathDirTrained; //каталог обученных весов (рядом с exe\trained)
        string pathFileTrained; //файл обученных весов
        protected int numofneurons; //число нейронов текущего слоя
        protected int numofprevneurons; //число нейронов предыдущего
        protected const double learningrate = 0.0220; //скорость обучения (ЭКСПЕРИМЕНТ)
        protected const double momentum = 0.40; //момент инерции (ЭКСПЕРИМЕНТ)
        protected double[,] lastdeltaweights; //веса предыдущего (накопитель момента)
        protected Neuron[] neurons; //массив нейронов

        public double[] Data //передача входных данных на нейроны
        {
            set
            {
                for (int i = 0; i < numofneurons; i++)
                {
                    neurons[i].Activator(value);
                }
            }
        }

        protected Layer(int non, int nopn, NeuronType nt, string nm_Layer)
        {
            numofneurons = non;
            numofprevneurons = nopn;
            neurons = new Neuron[non];
            name_Layer = nm_Layer;

            //начальные веса: корень проекта\memory\initial_имяслоя.csv (создаются один раз)
            pathDirInitial = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.FullName + "\\memory\\";
            pathFileInitial = pathDirInitial + "initial_" + name_Layer + ".csv";

            //обученные веса: bin\Debug\trained\trained_имяслоя.csv (перезаписываются после обучений)
            pathDirTrained = AppDomain.CurrentDomain.BaseDirectory + "trained\\";
            pathFileTrained = pathDirTrained + "trained_" + name_Layer + ".csv";

            Directory.CreateDirectory(pathDirInitial);
            Directory.CreateDirectory(pathDirTrained);

            lastdeltaweights = new double[non, nopn + 1];

            //приоритет загрузки: обученные (ТОЛЬКО если разрешено флагом) -> начальные -> генерация
            double[,] Weights;
            if (LoadTrainedOnStart && File.Exists(pathFileTrained))
                Weights = ReadWeights(pathFileTrained);
            else if (File.Exists(pathFileInitial))
                Weights = ReadWeights(pathFileInitial);
            else
            {
                Weights = GenerateWeights();
                WriteWeights(pathFileInitial, Weights); //фиксируем начальные веса, дальше они не меняются
            }

            for (int i = 0; i < non; i++)
            {
                double[] tmp_weights = new double[nopn + 1];
                for (int j = 0; j < nopn + 1; j++) //копируем ВСЕ веса нейрона, включая последний
                {
                    tmp_weights[j] = Weights[i, j];
                }
                neurons[i] = new Neuron(tmp_weights, nt);
            }
        }

        //сброс к начальным весам перед каждым обучением (файлы memory не трогаются)
        public void ResetToInitialWeights()
        {
            ApplyWeights(ReadWeights(pathFileInitial));

            //обнуляем накопитель момента, чтобы старый разгон не перетекал в новый прогон
            for (int i = 0; i < numofneurons; i++)
                for (int n = 0; n < numofprevneurons + 1; n++)
                    lastdeltaweights[i, n] = 0;
        }

        //сохранение обученных весов рядом с exe (одна фиксированная тройка файлов)
        public void SaveTrainedWeights()
        {
            //не сохраняем мусор: если веса разъехались в NaN/Infinity, память остаётся нетронутой
            for (int i = 0; i < numofneurons; i++)
                for (int j = 0; j < neurons[i].Weights.Length; j++)
                    if (double.IsNaN(neurons[i].Weights[j]) || double.IsInfinity(neurons[i].Weights[j]))
                        return;

            double[,] matrix = new double[numofneurons, numofprevneurons + 1];
            for (int i = 0; i < numofneurons; i++)
                for (int j = 0; j < numofprevneurons + 1; j++)
                    matrix[i, j] = neurons[i].Weights[j];

            WriteWeights(pathFileTrained, matrix);
        }

        //чтение матрицы весов из файла
        private double[,] ReadWeights(string path)
        {
            char[] delim = new char[] { ';', ' ' };
            double[,] weights = new double[numofneurons, numofprevneurons + 1];
            string[] lines = File.ReadAllLines(path);

            for (int i = 0; i < numofneurons; i++)
            {
                string[] element = lines[i].Split(delim);
                for (int j = 0; j < numofprevneurons + 1; j++) //читаем всю строку (nopn+1 значений)
                {
                    weights[i, j] = double.Parse(element[j].Replace(',', '.'),
                        System.Globalization.CultureInfo.InvariantCulture);
                }
            }
            return weights;
        }

        //запись матрицы весов в файл (точка как разделитель дроби, разделитель полей ';')
        private void WriteWeights(string path, double[,] matrix)
        {
            string[] lines = new string[numofneurons];

            for (int i = 0; i < numofneurons; i++)
            {
                string tmpStr = matrix[i, 0].ToString(System.Globalization.CultureInfo.InvariantCulture);
                for (int j = 1; j < numofprevneurons + 1; j++)
                {
                    tmpStr += ";" + matrix[i, j].ToString(System.Globalization.CultureInfo.InvariantCulture);
                }
                lines[i] = tmpStr;
            }
            File.WriteAllLines(path, lines);
        }

        //генерация случайных весов: нормализация (среднее 0, дисперсия 1) + масштабирование Хе
        private double[,] GenerateWeights()
        {
            Random random = new Random(); //генератор случайных чисел
            double[,] weights = new double[numofneurons, numofprevneurons + 1];
            double tmpRatio; //коэффициент (стандартное отклонение)
            double tmpShift; //смещение (среднее значение)
            double[] tmpArr = new double[numofprevneurons + 1]; //массив весов одного нейрона

            for (int i = 0; i < numofneurons; i++) //цикл перебора нейронов в слое
            {
                //Генерация случайных весов для текущего нейрона
                for (int j = 0; j < numofprevneurons + 1; j++)
                    tmpArr[j] = random.NextDouble();

                //Среднее значение
                tmpShift = 0;
                for (int j = 0; j < numofprevneurons + 1; j++)
                    tmpShift += tmpArr[j];
                tmpShift /= (numofprevneurons + 1);

                //Стандартное отклонение
                tmpRatio = 0;
                for (int j = 0; j < numofprevneurons + 1; j++)
                    tmpRatio += Math.Pow(tmpArr[j] - tmpShift, 2);
                tmpRatio = Math.Sqrt(tmpRatio / (numofprevneurons + 1));

                //(x - среднее) / станд_отклонение * масштаб Хе (sqrt(2 / fan_in))
                for (int j = 0; j < numofprevneurons + 1; j++)
                {
                    tmpArr[j] = (tmpArr[j] - tmpShift) / tmpRatio;
                    weights[i, j] = tmpArr[j] * Math.Sqrt(2.0 / (numofprevneurons + 1));
                }
            }
            return weights;
        }

        //применение матрицы весов к нейронам слоя
        private void ApplyWeights(double[,] matrix)
        {
            for (int i = 0; i < numofneurons; i++)
                for (int j = 0; j < numofprevneurons + 1; j++)
                    neurons[i].Weights[j] = matrix[i, j];
        }

        abstract public void Recognize(Network net, Layer nextLayer); //для прямых проходов
        abstract public double[] BackwardPass(double[] stuff); //и обратных
    }
}