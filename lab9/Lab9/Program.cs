using MyMLApp;

// Лабораторная работа 9. Нейронная сеть / машинное обучение на ML.NET.
// Режимы: variant (по умолчанию, ВАРИАНТ 3) | sentiment (пример 1) | sample (образец data.csv)
Console.OutputEncoding = System.Text.Encoding.UTF8;
switch (args.Length > 0 ? args[0] : "variant")
{
    case "sentiment": SentimentDemo.Run(); break;
    case "sample": StudentSample.Run(); break;
    case "variant": DiseaseVariant.Run(); break;
    default: Console.WriteLine("Режимы: variant | sentiment | sample"); break;
}
