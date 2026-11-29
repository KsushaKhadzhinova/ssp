using System.Globalization;
using System.Text;

namespace Lab11
{
    // Нейросеть с нуля (без библиотек): 64 -> 32 (сигмоида) -> 10 (softmax), обратное распространение ошибки,
    // оптимизаторы SGD и Adam (лекция 11 ноября). Функция потерь - перекрёстная энтропия.
    public class NeuralNet
    {
        readonly int nIn, nHid, nOut;
        double[,] W1, W2; double[] b1, b2;               // веса и смещения
        // состояния Adam: m - первый момент, v - второй момент (для каждого параметра)
        double[,] mW1, vW1, mW2, vW2; double[] mb1, vb1, mb2, vb2;
        long t;                                            // номер шага Adam
        readonly Random rnd;

        public NeuralNet(int nIn, int nHid, int nOut, int seed)
        {
            this.nIn = nIn; this.nHid = nHid; this.nOut = nOut; rnd = new Random(seed);
            W1 = Init(nIn, nHid); W2 = Init(nHid, nOut); b1 = new double[nHid]; b2 = new double[nOut];
            mW1 = new double[nIn, nHid]; vW1 = new double[nIn, nHid]; mW2 = new double[nHid, nOut]; vW2 = new double[nHid, nOut];
            mb1 = new double[nHid]; vb1 = new double[nHid]; mb2 = new double[nOut]; vb2 = new double[nOut];
        }

        double[,] Init(int a, int b)       // Xavier: разброс ~ 1/sqrt(a)
        {
            var w = new double[a, b]; double s = Math.Sqrt(2.0 / (a + b));
            for (int i = 0; i < a; i++) for (int j = 0; j < b; j++) w[i, j] = (rnd.NextDouble() * 2 - 1) * s * Math.Sqrt(3);
            return w;
        }

        static double Sigmoid(double s) => 1.0 / (1.0 + Math.Exp(-s));    // σ(S) = 1/(1+e^-S)

        // Прямой проход: возвращает активации скрытого слоя и вероятности классов (softmax)
        public (double[] h, double[] p) Forward(double[] x)
        {
            var h = new double[nHid];
            for (int j = 0; j < nHid; j++)
            {
                double s = b1[j];
                for (int i = 0; i < nIn; i++) s += x[i] * W1[i, j];
                h[j] = Sigmoid(s);
            }
            var z = new double[nOut]; double max = double.MinValue;
            for (int k = 0; k < nOut; k++)
            {
                double s = b2[k];
                for (int j = 0; j < nHid; j++) s += h[j] * W2[j, k];
                z[k] = s; if (s > max) max = s;
            }
            double sum = 0; var p = new double[nOut];
            for (int k = 0; k < nOut; k++) { p[k] = Math.Exp(z[k] - max); sum += p[k]; }
            for (int k = 0; k < nOut; k++) p[k] /= sum;
            return (h, p);
        }

        public int Predict(double[] x) { var p = Forward(x).p; int b = 0; for (int k = 1; k < nOut; k++) if (p[k] > p[b]) b = k; return b; }

        // Обучение: mini-batch; optimizer = "sgd" или "adam". Возвращает (потеря, точность на обучении, точность на тесте) по эпохам
        public List<(double loss, double trainAcc, double testAcc)> Train(double[][] X, int[] y, double[][] Xt, int[] yt,
            string optimizer, double lr, int epochs, int batch)
        {
            var history = new List<(double, double, double)>();
            var idx = Enumerable.Range(0, X.Length).ToArray();
            for (int ep = 1; ep <= epochs; ep++)
            {
                idx = idx.OrderBy(_ => rnd.Next()).ToArray();
                double lossSum = 0;
                for (int start = 0; start < idx.Length; start += batch)
                {
                    int end = Math.Min(start + batch, idx.Length), m = end - start;
                    var gW1 = new double[nIn, nHid]; var gW2 = new double[nHid, nOut]; var gb1 = new double[nHid]; var gb2 = new double[nOut];
                    for (int q = start; q < end; q++)
                    {
                        int n = idx[q]; var x = X[n]; var (h, p) = Forward(x);
                        lossSum += -Math.Log(Math.Max(p[y[n]], 1e-12));
                        // Обратное распространение. Выходной слой: δ_k = p_k - [k == метка]  (softmax + перекрёстная энтропия)
                        var d2 = new double[nOut]; for (int k = 0; k < nOut; k++) d2[k] = p[k] - (k == y[n] ? 1 : 0);
                        // Скрытый слой: δ_j = (Σ_k δ_k·w_jk) · σ'(S_j),  σ' = h·(1-h)
                        var d1 = new double[nHid];
                        for (int j = 0; j < nHid; j++)
                        {
                            double s = 0; for (int k = 0; k < nOut; k++) s += d2[k] * W2[j, k];
                            d1[j] = s * h[j] * (1 - h[j]);
                        }
                        for (int j = 0; j < nHid; j++) for (int k = 0; k < nOut; k++) gW2[j, k] += h[j] * d2[k];
                        for (int k = 0; k < nOut; k++) gb2[k] += d2[k];
                        for (int i = 0; i < nIn; i++) for (int j = 0; j < nHid; j++) gW1[i, j] += x[i] * d1[j];
                        for (int j = 0; j < nHid; j++) gb1[j] += d1[j];
                    }
                    double inv = 1.0 / m; t++;
                    Step(W1, gW1, mW1, vW1, inv, optimizer, lr); Step(W2, gW2, mW2, vW2, inv, optimizer, lr);
                    Step(b1, gb1, mb1, vb1, inv, optimizer, lr); Step(b2, gb2, mb2, vb2, inv, optimizer, lr);
                }
                history.Add((lossSum / X.Length, Accuracy(X, y), Accuracy(Xt, yt)));
            }
            return history;
        }

        const double B1 = 0.9, B2 = 0.999, Eps = 1e-8;

        // Один шаг оптимизатора для массива параметров w с градиентом g
        void Step(double[,] w, double[,] g, double[,] m, double[,] v, double inv, string opt, double lr)
        {
            for (int i = 0; i < w.GetLength(0); i++) for (int j = 0; j < w.GetLength(1); j++)
                w[i, j] -= Update(g[i, j] * inv, ref m[i, j], ref v[i, j], opt, lr);
        }
        void Step(double[] w, double[] g, double[] m, double[] v, double inv, string opt, double lr)
        {
            for (int i = 0; i < w.Length; i++) w[i] -= Update(g[i] * inv, ref m[i], ref v[i], opt, lr);
        }

        // Возвращает величину, которую нужно вычесть из веса
        double Update(double g, ref double m, ref double v, string opt, double lr)
        {
            if (opt == "sgd") return lr * g;                         // w = w - η·g
            m = B1 * m + (1 - B1) * g;                               // m = β1·m + (1-β1)·g
            v = B2 * v + (1 - B2) * g * g;                           // v = β2·v + (1-β2)·g²
            double mh = m / (1 - Math.Pow(B1, t));                   // коррекция смещения
            double vh = v / (1 - Math.Pow(B2, t));
            return lr * mh / (Math.Sqrt(vh) + Eps);                  // w = w - η·m̂/(√v̂+ε)
        }

        public double Accuracy(double[][] X, int[] y)
        {
            int ok = 0; for (int i = 0; i < X.Length; i++) if (Predict(X[i]) == y[i]) ok++;
            return (double)ok / X.Length;
        }
    }

    public static class NeuralDemo
    {
        static (double[][] X, int[] y) Load(string path)
        {
            var lines = File.ReadAllLines(path).Where(l => l.Length > 0).ToArray();
            var X = new double[lines.Length][]; var y = new int[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                var p = lines[i].Split(',').Select(s => double.Parse(s, CultureInfo.InvariantCulture)).ToArray();
                X[i] = p.Take(64).Select(v => v / 16.0).ToArray();      // нормализация пикселей в 0..1
                y[i] = (int)p[64];
            }
            return (X, y);
        }

        public static void Run(string outDir)
        {
            var (X, y) = Load("Data/optdigits-train.csv"); var (Xt, yt) = Load("Data/optdigits-test.csv");
            Console.WriteLine("Нейросеть 64-32-10 (сигмоида + softmax), перекрёстная энтропия, mini-batch = 32, 30 эпох");
            var results = new Dictionary<string, List<(double loss, double trainAcc, double testAcc)>>();
            foreach (var (name, opt, lr) in new[] { ("SGD (lr=0.1)", "sgd", 0.1), ("Adam (lr=0.005)", "adam", 0.005) })
            {
                var net = new NeuralNet(64, 32, 10, seed: 7);
                var h = net.Train(X, y, Xt, yt, opt, lr, epochs: 30, batch: 32);
                results[name] = h;
                Console.WriteLine($"\n{name}:");
                for (int e = 0; e < h.Count; e++)
                    if (e == 0 || (e + 1) % 5 == 0)
                        Console.WriteLine($"  эпоха {e + 1,2}: loss = {h[e].loss:F4}, точность train = {h[e].trainAcc:P2}, test = {h[e].testAcc:P2}");
                if (name.StartsWith("Adam"))
                {
                    Console.WriteLine("\nПредсказание нарисованных цифр (матрица 8x8):");
                    foreach (var (label, px) in new[] { ("3", DrawnDigits.Three), ("1", DrawnDigits.One) })
                    {
                        var p = net.Forward(px.Select(v => v / 16.0).ToArray()).p;
                        Console.WriteLine($"  нарисована {label}: сеть отвечает {net.Predict(px.Select(v => v / 16.0).ToArray())} (уверенность {p.Max():P1})");
                    }
                }
            }
            SaveSvg(Path.Combine(outDir, "loss_curves.svg"), results);
            Console.WriteLine($"\nГрафик потерь: {Path.Combine(outDir, "loss_curves.svg")}");
        }

        // График: потеря по эпохам для SGD и Adam
        static void SaveSvg(string path, Dictionary<string, List<(double loss, double trainAcc, double testAcc)>> res)
        {
            var ci = CultureInfo.InvariantCulture; int w = 700, h = 400, L = 60, R = 20, T = 50, B = 50;
            double max = res.Values.SelectMany(v => v).Max(v => v.loss);
            int n = res.Values.First().Count;
            string X(int i) => (L + i * (w - L - R) / (double)(n - 1)).ToString("F1", ci);
            string Y(double v) => (h - B - v / max * (h - T - B)).ToString("F1", ci);
            var sb = new StringBuilder($"<svg xmlns='http://www.w3.org/2000/svg' width='{w}' height='{h}' font-family='Arial'><rect width='{w}' height='{h}' fill='white'/>");
            sb.Append($"<text x='{w / 2}' y='26' text-anchor='middle' font-size='15' font-weight='bold'>Функция потерь по эпохам: SGD и Adam</text>");
            sb.Append($"<rect x='{L}' y='{T}' width='{w - L - R}' height='{h - T - B}' fill='#f7f7f7' stroke='black'/>");
            for (int i = 0; i <= 4; i++) { double v = max * i / 4; sb.Append($"<line x1='{L}' x2='{w - R}' y1='{Y(v)}' y2='{Y(v)}' stroke='#ddd'/><text x='{L - 5}' y='{(double.Parse(Y(v), ci) + 4).ToString("F1", ci)}' text-anchor='end' font-size='11'>{v.ToString("F2", ci)}</text>"); }
            for (int e = 0; e < n; e += 5) sb.Append($"<text x='{X(e)}' y='{h - B + 16}' text-anchor='middle' font-size='11'>{e + 1}</text>");
            sb.Append($"<text x='{w / 2}' y='{h - 12}' text-anchor='middle' font-size='12'>Эпоха</text>");
            string[] cols = { "#d33", "#27a" }; int c = 0;
            foreach (var kv in res)
            {
                sb.Append($"<polyline fill='none' stroke='{cols[c]}' stroke-width='2' points='{string.Join(" ", kv.Value.Select((v, i) => X(i) + "," + Y(v.loss)))}'/>");
                sb.Append($"<text x='{w - R - 160}' y='{T + 20 + 18 * c}' fill='{cols[c]}' font-size='13'>— {kv.Key}</text>"); c++;
            }
            sb.Append("</svg>");
            File.WriteAllText(path, sb.ToString());
        }
    }
}
