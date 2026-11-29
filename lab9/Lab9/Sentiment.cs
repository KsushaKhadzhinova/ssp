using Microsoft.ML;
using Microsoft.ML.Data;

namespace MyMLApp
{
    // Пример 1 из методички: анализ тональности (бинарная классификация текста)
    public class SentimentData
    {
        public string SentimentText { get; set; } = string.Empty;
        public bool Label { get; set; }
    }

    public class SentimentPrediction
    {
        [ColumnName("PredictedLabel")]
        public bool Prediction { get; set; }
        public float Probability { get; set; }
        public float Score { get; set; }
    }

    public static class SentimentDemo
    {
        public static void Run()
        {
            var mlContext = new MLContext();

            var samples = new[]
            {
                new SentimentData { SentimentText = "This is great!", Label = true },
                new SentimentData { SentimentText = "This is terrible.", Label = false },
                new SentimentData { SentimentText = "I love it!", Label = true },
                new SentimentData { SentimentText = "I hate it.", Label = false }
            };

            var data = mlContext.Data.LoadFromEnumerable(samples);

            // Текст -> числовой вектор признаков, затем логистическая регрессия
            var pipeline = mlContext.Transforms.Text.FeaturizeText("Features", nameof(SentimentData.SentimentText))
                .Append(mlContext.BinaryClassification.Trainers.SdcaLogisticRegression());

            var model = pipeline.Fit(data);

            var predictor = mlContext.Model.CreatePredictionEngine<SentimentData, SentimentPrediction>(model);
            var newSample = new SentimentData { SentimentText = "This is wonderful!" };
            var prediction = predictor.Predict(newSample);

            Console.WriteLine($"Текст: {newSample.SentimentText}");
            Console.WriteLine($"Предсказание: {(prediction.Prediction ? "Позитивный" : "Негативный")}");
            Console.WriteLine($"Вероятность: {prediction.Probability:P2}");
        }
    }
}
