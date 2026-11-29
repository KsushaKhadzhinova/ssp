using Microsoft.ML;
using Microsoft.ML.Data;

namespace Lab11
{
    // Пример 1 лекции: распознавание рукописных цифр на ML.NET (датасет optdigits, картинки 8x8).
    // 1. Структура строки CSV: 64 пикселя (0..16) + метка (цифра 0..9)
    public class InputData
    {
        [LoadColumn(0, 63)]   // столбцы 0..63 - пиксели 8x8
        [VectorType(64)]
        public float[] PixelValues;

        [LoadColumn(64)]      // последний столбец - правильный ответ (метка)
        public float Number;
    }

    public class Prediction
    {
        [ColumnName("PredictedLabel")]
        public float PredictedNumber;
    }

    public static class DigitsMl
    {
        public static void Run()
        {
            // 2. Контекст ML (seed - воспроизводимость)
            var mlContext = new MLContext(seed: 1);

            // 3. Загрузка обучающей и тестовой выборок
            IDataView trainData = mlContext.Data.LoadFromTextFile<InputData>(
                path: "Data/optdigits-train.csv", hasHeader: false, separatorChar: ',');
            IDataView testData = mlContext.Data.LoadFromTextFile<InputData>(
                path: "Data/optdigits-test.csv", hasHeader: false, separatorChar: ',');

            // 4. Пайплайн: пиксели -> один вектор Features -> метка в ключ -> SDCA (многоклассовая логистическая регрессия) -> ключ обратно в число
            var pipeline = mlContext.Transforms.Concatenate("Features", nameof(InputData.PixelValues))
                .Append(mlContext.Transforms.Conversion.MapValueToKey("Label", nameof(InputData.Number)))
                .Append(mlContext.MulticlassClassification.Trainers.SdcaMaximumEntropy(
                    labelColumnName: "Label", featureColumnName: "Features"))
                .Append(mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

            // 5. Обучение
            Console.WriteLine("Обучение SdcaMaximumEntropy на optdigits-train.csv (3823 примера)...");
            var model = pipeline.Fit(trainData);

            // Качество на тесте (данных, которых модель не видела)
            var scored = model.Transform(testData);
            var metrics = mlContext.MulticlassClassification.Evaluate(scored, labelColumnName: "Label", predictedLabelColumnName: "PredictedLabel");
            Console.WriteLine($"Точность на тесте (1797 примеров): MicroAccuracy = {metrics.MicroAccuracy:P2}, MacroAccuracy = {metrics.MacroAccuracy:P2}, LogLoss = {metrics.LogLoss:F4}");
            Console.WriteLine(metrics.ConfusionMatrix.GetFormattedConfusionTable());

            // 6. Предсказание для новой картинки: "нарисованная" вручную цифра 3 (сетка 8x8, значения 0..16)
            var engine = mlContext.Model.CreatePredictionEngine<InputData, Prediction>(model);
            var drawn = new InputData { PixelValues = DrawnDigits.Three };
            Console.WriteLine("\nНарисованная цифра (матрица 8x8):");
            DrawnDigits.Print(drawn.PixelValues);
            var result = engine.Predict(drawn);
            Console.WriteLine($"Модель думает, что это цифра: {result.PredictedNumber}");

            // Ещё несколько примеров из тестовой выборки
            var some = mlContext.Data.CreateEnumerable<InputData>(testData, false).Take(8).ToList();
            Console.WriteLine("\nПримеры из теста (ответ / предсказание):");
            Console.WriteLine(string.Join("  ", some.Select(s => $"{s.Number}/{engine.Predict(s).PredictedNumber}")));
        }
    }

    // Рисунки цифр для проверки "каракулей" (домашнее задание лекции)
    public static class DrawnDigits
    {
        public static readonly float[] Three = Parse(
            "..####..",
            ".#....#.",
            "......#.",
            "...###..",
            "......#.",
            "......#.",
            ".#....#.",
            "..####..");

        public static readonly float[] One = Parse(
            "...##...",
            "..###...",
            "...##...",
            "...##...",
            "...##...",
            "...##...",
            "...##...",
            "..####..");

        static float[] Parse(params string[] rows) =>
            rows.SelectMany(r => r.Select(c => c == '#' ? 16f : 0f)).ToArray();

        public static void Print(float[] px)
        {
            for (int y = 0; y < 8; y++)
                Console.WriteLine("  " + string.Concat(Enumerable.Range(0, 8).Select(x => px[y * 8 + x] > 8 ? "██" : "· ")));
        }
    }
}
