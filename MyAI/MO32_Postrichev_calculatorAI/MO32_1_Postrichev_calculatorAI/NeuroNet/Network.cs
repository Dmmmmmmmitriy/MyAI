using System;
using System.IO;

namespace MO32_1_Postrichev_calculatorAI.NeuroNet
{
    class Network
    {
        //все слои сети
        private InputLayer input_layer = null;
        private HiddenLayer hidden_layer1 = new HiddenLayer(71, 15, NeuronType.Hidden, nameof(hidden_layer1));
        private HiddenLayer hidden_layer2 = new HiddenLayer(36, 71, NeuronType.Hidden, nameof(hidden_layer2));
        private OutputLayer output_layer = new OutputLayer(10, 36, NeuronType.Output, nameof(output_layer));

        private double[] fact = new double[10]; //массив фактического выхода сети
        private double[] e_error_avr; //среднее значение энергии ошибки эпохи обучения
        private double accuracy; //точность распознавания на тестовой выборке, %

        //свойства
        public double[] Fact { get => fact; } //массив фактического выхода сети

        //среднее значение энергии ошибки эпохи обучения 
        public double[] E_error_avr { get => e_error_avr; set => e_error_avr = value; }

        //точность распознавания на тестовой выборке, %
        public double Accuracy { get => accuracy; }

        //конструктор
        public Network() { }

        public void ForwardPass(double[] netInput)
        {
            //ЭКСПЕРИМЕНТ: центрирование входов 0/1 -> -1/+1 улучшает обусловленность
            //функции стоимости и ускоряет спуск. Чтобы отключить — передавай netInput напрямую
            double[] centered = new double[netInput.Length];
            for (int j = 0; j < netInput.Length; j++)
                centered[j] = netInput[j] * 2 - 1;

            hidden_layer1.Data = centered;
            hidden_layer1.Recognize(null, hidden_layer2);
            hidden_layer2.Recognize(null, output_layer);
            output_layer.Recognize(this, null);
        }

        //непосредственное обучение
        public void Traine(Network net) //backpropagation method
        {
            //каждое обучение стартует с чистых начальных весов из memory\ —
            //удалять файлы вручную больше не нужно никогда
            hidden_layer1.ResetToInitialWeights();
            hidden_layer2.ResetToInitialWeights();
            output_layer.ResetToInitialWeights();

            input_layer = new InputLayer(NetworkMode.Traine);

            int epoches = 4; //кол-во эпох (с запасом, чтобы видеть точку сходимости; целевая — 3-4)
            double[] errors;
            double[] temp_gsum1;
            double[] temp_gsum2;

            e_error_avr = new double[epoches];
            for (int k = 0; k < epoches; k++)
            {
                e_error_avr[k] = 0;
                input_layer.Shuffling_Array_Rows(input_layer.Trainset);
                for (int i = 0; i < input_layer.Trainset.GetLength(0); i++)
                {
                    double[] tmpTraine = new double[15];
                    for (int j = 0; j < tmpTraine.Length; j++)
                        tmpTraine[j] = input_layer.Trainset[i, j + 1];

                    ForwardPass(tmpTraine);

                    //вычисление ошибки по итерации
                    double tmpSumError = 0; //для каждого обуч образа среднее знач ошибки обнул
                    errors = new double[fact.Length];
                    for (int x = 0; x < errors.Length; x++)
                    {
                        if (x == input_layer.Trainset[i, 0]) //если номер выходного нейрона совпадает с желаемым откликом
                            errors[x] = 1.0 - fact[x];
                        else
                            errors[x] = -fact[x]; //errors[x] = 0.0 - net.fact[x];

                        tmpSumError += errors[x] * errors[x] / 2;
                    }
                    e_error_avr[k] += tmpSumError / errors.Length; //суммируемое значение энергии ошибки k-ой эпохи

                    //обратный проход и коррекция весов
                    temp_gsum2 = output_layer.BackwardPass(errors);
                    temp_gsum1 = hidden_layer2.BackwardPass(temp_gsum2);
                    hidden_layer1.BackwardPass(temp_gsum1);
                }
                e_error_avr[k] /= input_layer.Trainset.GetLength(0); //среднее значение энергии ошибки одной эпохи
            }

            input_layer = null; //обнуление входного слоя

            //обученные веса сохраняются рядом с exe в trained\ (перезаписываются, файлов не прибавляется)
            hidden_layer1.SaveTrainedWeights();
            hidden_layer2.SaveTrainedWeights();
            output_layer.SaveTrainedWeights();
        }

        //проверка качества обучения на тестовой выборке (веса не меняются)
        //три прохода по выборке дают три замера — на графике это линия, а не точка
        public void Test()
        {
            input_layer = new InputLayer(NetworkMode.Test);

            int epoches = 3; //кол-во контрольных проходов по тестовой выборке
            double[] errors;
            e_error_avr = new double[epoches];
            int correct = 0; //число правильно распознанных примеров

            for (int k = 0; k < epoches; k++)
            {
                double sumError = 0;
                for (int i = 0; i < input_layer.Testset.GetLength(0); i++)
                {
                    double[] tmpTest = new double[15];
                    for (int j = 0; j < tmpTest.Length; j++)
                        tmpTest[j] = input_layer.Testset[i, j + 1];

                    ForwardPass(tmpTest);

                    //вычисление ошибки по тестовому образу
                    double tmpSumError = 0;
                    errors = new double[fact.Length];
                    for (int x = 0; x < errors.Length; x++)
                    {
                        if (x == input_layer.Testset[i, 0]) //если номер выходного нейрона совпадает с желаемым откликом
                            errors[x] = 1.0 - fact[x];
                        else
                            errors[x] = -fact[x];

                        tmpSumError += errors[x] * errors[x] / 2;
                    }
                    sumError += tmpSumError / errors.Length;

                    //угадана ли цифра: считаем один раз, на первом проходе
                    if (k == 0)
                    {
                        int maxIdx = 0;
                        for (int x = 1; x < fact.Length; x++)
                            if (fact[x] > fact[maxIdx])
                                maxIdx = x;
                        if (maxIdx == (int)input_layer.Testset[i, 0])
                            correct++;
                    }
                }
                e_error_avr[k] = sumError / input_layer.Testset.GetLength(0); //средняя ошибка прохода
            }

            accuracy = 100.0 * correct / input_layer.Testset.GetLength(0); //точность распознавания в процентах

            input_layer = null; //обнуление входного слоя
        }
    }
}