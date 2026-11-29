using Microsoft.ML;
using Microsoft.ML.Data;

namespace MyMLApp
{
    // 1. Класс, описывающий структуру данных из CSV-файла (образец программы из методички).
    // Атрибут LoadColumn указывает, из какой колонки CSV загружать данные.
    public class StudentData
    {
        [LoadColumn(0)]
        public float StudyHours { get; set; }

        [LoadColumn(1)]
        public float Score { get; set; }
    }

    // 2. Класс для результата предсказания.
    public class StudentPrediction
    {
        public float Score { get; set; }
    }

    public static class StudentSample
    {
        public static void Run()
        {
            // 3. Создаём контекст ML.NET - отправная точка для всех операций.
            var mlContext = new MLContext();

            // 4. Загружаем данные из CSV-файла (первая строка - заголовки).
            string dataPath = "data.csv";
            IDataView dataView = mlContext.Data.LoadFromTextFile<StudentData>(
                path: dataPath,
                separatorChar: ',',
                hasHeader: true
            );

            // 5. Разделяем данные на обучающую и тестовую выборки (20% - тест).
            var trainTestSplit = mlContext.Data.TrainTestSplit(dataView, testFraction: 0.2);

            // 6. Пайплайн: объединяем признаки в вектор "Features" и добавляем алгоритм регрессии Sdca.
            var pipeline = mlContext.Transforms.Concatenate("Features", new[] { "StudyHours" })
                .Append(mlContext.Regression.Trainers.Sdca(
                    labelColumnName: "Score",          // Целевая переменная для предсказания
                    maximumNumberOfIterations: 100     // Количество итераций обучения
                ));

            // 7. Обучаем модель на тренировочных данных.
            var model = pipeline.Fit(trainTestSplit.TrainSet);

            // 8. Оцениваем качество модели на тестовых данных.
            var predictions = model.Transform(trainTestSplit.TestSet);
            var metrics = mlContext.Regression.Evaluate(
                data: predictions,
                labelColumnName: "Score",
                scoreColumnName: "Score"
            );

            // 9. Выводим метрики качества.
            Console.WriteLine($"Коэффициент детерминации (R^2): {metrics.RSquared:F2}");
            Console.WriteLine($"Средняя абсолютная ошибка: {metrics.MeanAbsoluteError:F2}");
            Console.WriteLine($"Среднеквадратичная ошибка: {metrics.RootMeanSquaredError:F2}");

            // 10. Движок для предсказаний.
            var predictionEngine = mlContext.Model.CreatePredictionEngine<StudentData, StudentPrediction>(model);

            // 11. Предсказание для нового объекта.
            var newStudent = new StudentData { StudyHours = 6 };
            var predictedScore = predictionEngine.Predict(newStudent);

            // 12. Результат.
            Console.WriteLine($"\nПредсказанный балл для студента с {newStudent.StudyHours} часами занятий: {predictedScore.Score:F2}");
        }
    }
}
