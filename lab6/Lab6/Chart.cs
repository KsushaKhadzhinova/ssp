using System.Globalization;
using System.Text;
namespace IoTDeviceSimulator;

// Рисует график температуры (линия + точки + подписи) в SVG-файл - аналог графика WinForms из методички
public static class Chart
{
    static string F(double v, string f = "F1") => v.ToString(f, CultureInfo.InvariantCulture);

    public static void SaveSvg(string path, IList<double> values, IList<string> labels, string title,
                               double? yMin = null, double? yMax = null, double? markLine = null)
    {
        int w = 760, h = 420, L = 70, R = 30, T = 60, B = 70;
        double min = yMin ?? values.Min() - 1, max = yMax ?? values.Max() + 1;
        if (max - min < 1e-6) max = min + 1;
        double X(int i) => L + (values.Count <= 1 ? 0 : i * (w - L - R) / (double)(values.Count - 1));
        double Y(double v) => h - B - (v - min) / (max - min) * (h - T - B);
        var sb = new StringBuilder();
        sb.AppendLine($"<svg xmlns='http://www.w3.org/2000/svg' width='{w}' height='{h}' font-family='Arial'>");
        sb.AppendLine($"<rect width='{w}' height='{h}' fill='white'/>");
        sb.AppendLine($"<text x='{w / 2}' y='28' text-anchor='middle' font-size='16' font-weight='bold'>{title}</text>");
        sb.AppendLine($"<rect x='{L}' y='{T}' width='{w - L - R}' height='{h - T - B}' fill='#f5f5f5' stroke='black'/>");
        for (int i = 0; i <= 5; i++)   // ось Y
        {
            double v = min + (max - min) * i / 5; double y = Y(v);
            sb.AppendLine($"<line x1='{L}' y1='{F(y)}' x2='{w - R}' y2='{F(y)}' stroke='#ccc'/>");
            sb.AppendLine($"<text x='{L - 6}' y='{F(y + 4)}' text-anchor='end' font-size='11'>{F(v)}°C</text>");
        }
        if (markLine is double m && m >= min && m <= max)  // пороговая линия (например 10 °C)
            sb.AppendLine($"<line x1='{L}' y1='{F(Y(m))}' x2='{w - R}' y2='{F(Y(m))}' stroke='blue' stroke-dasharray='6'/>");
        var pts = string.Join(" ", values.Select((v, i) => $"{F(X(i))},{F(Y(v))}"));
        sb.AppendLine($"<polyline points='{pts}' fill='none' stroke='red' stroke-width='2'/>");
        for (int i = 0; i < values.Count; i++)
        {
            sb.AppendLine($"<circle cx='{F(X(i))}' cy='{F(Y(values[i]))}' r='4' fill='red' stroke='black'/>");
            sb.AppendLine($"<text x='{F(X(i))}' y='{F(Y(values[i]) - 8)}' text-anchor='middle' font-size='8'>{F(values[i])}</text>");
            if (i % 2 == 0 || i == values.Count - 1)   // ось X
                sb.AppendLine($"<text x='{F(X(i))}' y='{h - B + 16}' text-anchor='middle' font-size='9'>{labels[i]}</text>");
        }
        sb.AppendLine($"<text x='{w / 2}' y='{h - 15}' text-anchor='middle' font-size='12' font-weight='bold'>Время / номер измерения</text>");
        sb.AppendLine($"<text x='20' y='{T - 12}' font-size='12' font-weight='bold'>Температура (°C)</text></svg>");
        File.WriteAllText(path, sb.ToString());
    }
}
