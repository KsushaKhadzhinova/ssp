using System.Globalization;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace MyMLApp
{
    // ВАРИАНТ 3. Многоклассовая классификация: определение типа заболевания по симптомам.
    // Предметная область: медицинская диагностика (учебная, данные придуманы).
    // Признаки: Temperature (°C, число), Cough (0 нет / 1 сухой / 2 влажный), Fatigue (0 нет / 1 слабая / 2 сильная),
    //           Headache (0 нет / 1 есть). Метка Diagnosis (текст): Грипп, Простуда, Аллергия, Другое.
    public class PatientData
    {
        [LoadColumn(0)] public float Temperature { get; set; }
        [LoadColumn(1)] public float Cough { get; set; }
        [LoadColumn(2)] public float Fatigue { get; set; }
        [LoadColumn(3)] public float Headache { get; set; }
        [LoadColumn(4)] public string Diagnosis { get; set; } = string.Empty;
    }

    // Результат предсказания: PredictedLabel - ключ класса (после MapKeyToValue - текст), Score - вероятности классов
    public class PatientPrediction
    {
        [ColumnName("PredictedLabel")] public string PredictedDiagnosis { get; set; } = string.Empty;
        public float[] Score { get; set; } = Array.Empty<float>();
    }

    public static class DiseaseVariant
    {
        public static void Run()
        {
            var mlContext = new MLContext(seed: 1);   // seed - воспроизводимое разбиение и обучение

            // 2. Загрузка данных (первая строка - заголовки)
            IDataView data = mlContext.Data.LoadFromTextFile<PatientData>("disease.csv", separatorChar: ',', hasHeader: true);
            Console.WriteLine($"Загружено записей: {mlContext.Data.CreateEnumerable<PatientData>(data, false).Count()}");

            // Разделение на обучающую (80%) и тестовую (20%) выборки - для оценки качества
            var split = mlContext.Data.TrainTestSplit(data, testFraction: 0.2, seed: 1);

            // 3-4. Пайплайн: текстовая метка -> числовой ключ (MapValueToKey), признаки -> вектор (Concatenate),
            //       многоклассовый классификатор SdcaMaximumEntropy, ключ обратно -> текст (MapKeyToValue)
            var pipeline = mlContext.Transforms.Conversion.MapValueToKey("Label", nameof(PatientData.Diagnosis))
                .Append(mlContext.Transforms.Concatenate("Features",
                    nameof(PatientData.Temperature), nameof(PatientData.Cough), nameof(PatientData.Fatigue), nameof(PatientData.Headache)))
                .Append(mlContext.Transforms.NormalizeMinMax("Features"))   // приводим признаки к диапазону 0..1
                .Append(mlContext.MulticlassClassification.Trainers.SdcaMaximumEntropy("Label", "Features"))
                .Append(mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

            // 5. Обучение модели
            Console.WriteLine("Обучение модели (SdcaMaximumEntropy)...");
            var model = pipeline.Fit(split.TrainSet);

            // 7. Дополнительно: оценка качества и матрица ошибок на тестовой выборке
            var testPredictions = model.Transform(split.TestSet);
            var metrics = mlContext.MulticlassClassification.Evaluate(testPredictions, labelColumnName: "Label", predictedLabelColumnName: "PredictedLabel");
            Console.WriteLine($"\nТочность (MicroAccuracy): {metrics.MicroAccuracy:P2}");
            Console.WriteLine($"Макро-точность (MacroAccuracy): {metrics.MacroAccuracy:P2}");
            Console.WriteLine($"LogLoss: {metrics.LogLoss:F4}");
            Console.WriteLine("\nМатрица ошибок (строки - истинный класс, столбцы - предсказанный):");
            Console.WriteLine(metrics.ConfusionMatrix.GetFormattedConfusionTable());

            // 6. Предсказания для новых пациентов (их нет в обучающей выборке)
            var engine = mlContext.Model.CreatePredictionEngine<PatientData, PatientPrediction>(model);
            var patients = new[]
            {
                new PatientData { Temperature = 39.2f, Cough = 1, Fatigue = 2, Headache = 1 },   // похоже на грипп
                new PatientData { Temperature = 37.4f, Cough = 2, Fatigue = 1, Headache = 0 },   // простуда
                new PatientData { Temperature = 36.6f, Cough = 1, Fatigue = 0, Headache = 0 },   // аллергия
                new PatientData { Temperature = 36.7f, Cough = 0, Fatigue = 1, Headache = 1 }    // другое
            };
            // Порядок классов в векторе Score (имена слотов)
            VBuffer<ReadOnlyMemory<char>> slotNames = default;
            model.GetOutputSchema(data.Schema)["Score"].GetSlotNames(ref slotNames);
            Console.WriteLine("\nПорядок классов в векторе вероятностей: " + string.Join(", ", slotNames.DenseValues().Select(x => x.ToString())));
            Console.WriteLine("Предсказание для новых пациентов:");
            foreach (var p in patients)
            {
                var r = engine.Predict(p);
                string probs = string.Join(", ", r.Score.Select(s => s.ToString("P0", CultureInfo.InvariantCulture)));
                Console.WriteLine($"T={p.Temperature:F1}, кашель={p.Cough}, усталость={p.Fatigue}, головная боль={p.Headache} -> {r.PredictedDiagnosis}   (вероятности по классам: {probs})");
            }
        }
    }
}
