using System;
using System.IO;
using System.Globalization;

namespace MO32_1_Postrichev_calculatorAI.NeuroNet
{
    class InputLayer
    {
        private double[,] trainset;
        private double[,] testset;

        public double[,] Trainset { get => trainset; }
        public double[,] Testset { get => testset; }

        public InputLayer(NetworkMode nm)
        {
            string path = AppDomain.CurrentDomain.BaseDirectory;
            string[] tmpArrStr;
            string[] tmpStr;

            switch (nm)
            {
                case NetworkMode.Traine:
                    tmpArrStr = File.ReadAllLines(path + "traine.txt"); //считывание из файла обучающей выборки
                    trainset = new double[tmpArrStr.Length, 16]; //определение массива обучающей выборки

                    for (int i = 0; i < tmpArrStr.Length; i++) //цикл перебора строк обучающей выборки
                    {
                        tmpStr = tmpArrStr[i].Split(' ');

                        for (int j = 0; j < 16; j++)
                        {
                            trainset[i, j] = double.Parse(tmpStr[j], CultureInfo.InvariantCulture);
                        }
                    }
                    break;
                case NetworkMode.Test:
                    tmpArrStr = File.ReadAllLines(path + "test.txt");
                    testset = new double[tmpArrStr.Length, 16];

                    for (int i = 0; i < tmpArrStr.Length; i++)
                    {
                        tmpStr = tmpArrStr[i].Split(' ');

                        for (int j = 0; j < 16; j++)
                        {
                            testset[i, j] = double.Parse(tmpStr[j], CultureInfo.InvariantCulture);
                        }
                    }
                    break;
            }
        }
        //Перетасовка строк массива метода Фишера-Йетса 
        public void Shuffling_Array_Rows(double[,] arr) //тасует этот же массив, ничего не возвращает
        {
            int rowCount = arr.GetLength(0); //число строк 
            int colCount = arr.GetLength(1); //число столбцов (метка + 15 пикселей = 16)
            Random random = new Random();

            //Идём с конца к началу
            for (int i = rowCount - 1; i > 0; i--)
            {
                //Выбираем случайную строку j в диапазоне [0; i]
                int j = random.Next(i + 1);

                //Меняем местами содержимое строк i и j по всем колонкам
                for (int k = 0; k < colCount; k++)
                {
                    double temp = arr[i, k];
                    arr[i, k] = arr[j, k];
                    arr[j, k] = temp;
                }
            }
        }
    }
}