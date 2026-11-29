namespace Lab11
{
    // Наивный байесовский классификатор из лекции (бинарные признаки), Alpha вынесен в параметр
    // для домашнего задания "Сглаживание": сравнение Alpha = 0 и Alpha = 1.
    public class NaiveBayes
    {
        private readonly int _numClasses;
        private readonly int _numFeatures;
        private readonly double _alpha;               // Лапласово сглаживание
        private double[] _logPrior;                   // log P(C_k)
        private double[,] _p1;                        // P(x_j = 1 | C_k)

        public NaiveBayes(int numClasses, int numFeatures, double alpha = 1.0)
        {
            _numClasses = numClasses;
            _numFeatures = numFeatures;
            _alpha = alpha;
            _logPrior = new double[numClasses];
            _p1 = new double[numClasses, numFeatures];
        }

        // X: обучающие примеры (массивы 0/1), y: метки 0..numClasses-1
        public void Fit(int[][] X, int[] y)
        {
            int n = X.Length;
            var classCounts = new int[_numClasses];
            var counts = new int[_numClasses, _numFeatures];     // сколько раз признак j = 1 в классе c
            for (int i = 0; i < n; i++)
            {
                int c = y[i];
                classCounts[c]++;
                for (int j = 0; j < _numFeatures; j++)
                    if (X[i][j] == 1) counts[c, j]++;
            }
            for (int c = 0; c < _numClasses; c++)
            {
                _logPrior[c] = Math.Log((double)classCounts[c] / n);
                for (int j = 0; j < _numFeatures; j++)
                    _p1[c, j] = (counts[c, j] + _alpha) / (classCounts[c] + 2 * _alpha);   // со сглаживанием
            }
        }

        // log P(C_c) + sum log P(x_j | C_c); при Alpha=0 возможен log(0) = -inf (в этом и проблема)
        private double LogScore(int c, int[] x)
        {
            double score = _logPrior[c];
            for (int j = 0; j < _numFeatures; j++)
                score += Math.Log(x[j] == 1 ? _p1[c, j] : 1.0 - _p1[c, j]);
            return score;
        }

        public int Predict(int[] x)
        {
            int best = 0; double bestScore = double.NegativeInfinity;
            for (int c = 0; c < _numClasses; c++)
            {
                double s = LogScore(c, x);
                if (s > bestScore) { bestScore = s; best = c; }
            }
            return best;
        }

        // Апостериорные вероятности (softmax по лог-оценкам)
        public double[] PredictProba(int[] x)
        {
            var logScores = Enumerable.Range(0, _numClasses).Select(c => LogScore(c, x)).ToArray();
            double max = logScores.Max();
            double[] probs = logScores.Select(s => Math.Exp(s - max)).ToArray();
            double sum = probs.Sum();
            return probs.Select(p => p / sum).ToArray();
        }
    }

    public static class BayesDemo
    {
        // Бинаризация пикселей: "есть тёмное" если значение >= 8 (шкала 0..16)
        static (int[][] X, int[] y) Load(string path)
        {
            var lines = File.ReadAllLines(path).Where(l => l.Length > 0).ToArray();
            var X = new int[lines.Length][]; var y = new int[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                var p = lines[i].Split(',').Select(int.Parse).ToArray();
                X[i] = p.Take(64).Select(v => v >= 8 ? 1 : 0).ToArray();
                y[i] = p[64];
            }
            return (X, y);
        }

        public static void Run()
        {
            var (trX, trY) = Load("Data/optdigits-train.csv");
            var (teX, teY) = Load("Data/optdigits-test.csv");
            Console.WriteLine("Наивный Байес, 64 бинарных признака, 10 классов; сравнение сглаживания Alpha (домашнее задание лекции):");
            foreach (double alpha in new[] { 0.0, 1.0 })
            {
                var nb = new NaiveBayes(10, 64, alpha);
                nb.Fit(trX, trY);
                int ok = 0;
                for (int i = 0; i < teX.Length; i++) if (nb.Predict(teX[i]) == teY[i]) ok++;
                Console.WriteLine($"  Alpha = {alpha}: точность на тесте = {(double)ok / teX.Length:P2}");
            }
            var best = new NaiveBayes(10, 64, 1.0); best.Fit(trX, trY);
            var probs = best.PredictProba(teX[0]);
            Console.WriteLine($"Пример: истинная цифра {teY[0]}, предсказано {best.Predict(teX[0])}, P = {probs.Max():P1}");
            Console.WriteLine("Вывод: при Alpha=0 «невиданный» в классе пиксель даёт log(0) = -∞ и обнуляет класс; на этих данных (3823 примера) разница мала, но Alpha=1 надёжнее и не даёт -∞ на малых выборках.");
        }
    }
}
