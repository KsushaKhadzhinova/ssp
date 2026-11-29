using Lab11;

// Лабораторная работа 11. Нейросети и распознавание образов (цифры 8x8).
// Режимы: ml (пример 1 лекции, ML.NET) | bayes (наивный Байес + сглаживание) | nn (нейросеть с нуля, SGD и Adam)
Console.OutputEncoding = System.Text.Encoding.UTF8;
string outDir = args.Length > 1 ? args[1] : ".";
switch (args.Length > 0 ? args[0] : "ml")
{
    case "ml": DigitsMl.Run(); break;
    case "bayes": BayesDemo.Run(); break;
    case "nn": NeuralDemo.Run(outDir); break;
    default: Console.WriteLine("Режимы: ml | bayes | nn [папка_для_графика]"); break;
}
