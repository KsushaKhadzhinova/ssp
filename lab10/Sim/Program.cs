using System.Globalization;
using System.Numerics;
using System.Text;

// Консольная проверка ЛОГИКИ скриптов Unity (Unity Editor здесь недоступен).
// Алгоритм тот же, что в ChaseTrio.cs / Chaser.cs: MoveTowards к цели на шаг speed*dt, "поймал" при расстоянии < catchDistance.
// Режимы: chaser (Задание 2) | trio (ДОП.) ; результат - журнал и SVG-траектории.
Console.OutputEncoding = Encoding.UTF8;
var ci = CultureInfo.InvariantCulture;
string outDir = args.Length > 1 ? args[1] : ".";

static Vector2 MoveTowards(Vector2 cur, Vector2 target, float maxDelta)   // как Vector2.MoveTowards в Unity
{
    var d = target - cur; float len = d.Length();
    if (len <= maxDelta || len == 0) return target;
    return cur + d / len * maxDelta;
}

string mode = args.Length > 0 ? args[0] : "trio";
float dt = 1f / 60f;
if (mode == "chaser")
{
    // Задание 2: Chaser (speed=2) гонится за Player, который стоит/двигается; показываем сближение
    var player = new Vector2(0, 0); var chaser = new Vector2(-6, -4);
    Console.WriteLine("Задание 2: объект-преследователь, speed=2, старт (-6;-4), игрок в (0;0)");
    for (int f = 0; f <= 600; f++)
    {
        if (f % 60 == 0) Console.WriteLine($"t={f / 60,2} c  позиция=({chaser.X:F2}; {chaser.Y:F2})  расстояние до игрока={(player - chaser).Length():F2}");
        chaser = MoveTowards(chaser, player, 2f * dt);
    }
    return;
}

// ДОП.: три объекта по кругу A->B->C->A
float speed = 2.5f, catchDist = 0.4f; var bounds = new Vector2(7, 4);
string[] names = { "Square", "Circle", "Triangle" };
string[] colors = { "red", "green", "#08a" };
var pos = new[] { new Vector2(-7, -4), new Vector2(7, -4), new Vector2(-7, 4) };
var catches = new int[3]; var rnd = new Random(3);
var trails = new List<Vector2>[] { new(), new(), new() };
Console.WriteLine("ДОП: три объекта гоняются по кругу (Square->Circle->Triangle->Square), speed=2.5, 60 с");
for (int f = 0; f < 60 * 60; f++)
{
    for (int i = 0; i < 3; i++)
    {
        int t = (i + 1) % 3;
        pos[i] = MoveTowards(pos[i], pos[t], speed * dt);
        if ((pos[i] - pos[t]).Length() < catchDist)
        {
            catches[i]++;
            Console.WriteLine($"t={f * dt,5:F1} c  {names[i]} догнал {names[t]} (всего {catches[i]})");
            trails[t].Add(new Vector2(float.NaN, float.NaN));   // разрыв линии при "прыжке"
            pos[t] = new Vector2((float)(rnd.NextDouble() * 2 - 1) * bounds.X, (float)(rnd.NextDouble() * 2 - 1) * bounds.Y);
        }
        if (f % 3 == 0 && f < 60 * 12) trails[i].Add(pos[i]);   // для рисунка - первые 12 секунд
    }
}
Console.WriteLine($"Итого поймано: {names[0]}={catches[0]}, {names[1]}={catches[1]}, {names[2]}={catches[2]}");

// SVG: поле 14x8 юнитов, масштаб 60 px
int w = 840, h = 480; float sc = 60;
string X(float x) => (w / 2 + x * sc).ToString("F1", ci);
string Y(float y) => (h / 2 - y * sc).ToString("F1", ci);
var sb = new StringBuilder($"<svg xmlns='http://www.w3.org/2000/svg' width='{w}' height='{h}' font-family='Arial'><rect width='{w}' height='{h}' fill='#111'/>");
sb.Append($"<text x='10' y='20' fill='white' font-size='14'>Траектории трёх объектов (квадрат - красный, круг - зелёный, треугольник - синий), первые 12 с</text>");
for (int i = 0; i < 3; i++)
{
    var seg = new StringBuilder(); bool first = true;
    foreach (var p in trails[i])
    {
        if (float.IsNaN(p.X)) { if (seg.Length > 0) sb.Append($"<polyline points='{seg}' fill='none' stroke='{colors[i]}' stroke-width='1.5' opacity='.8'/>"); seg.Clear(); first = true; continue; }
        seg.Append((first ? "" : " ") + X(p.X) + "," + Y(p.Y)); first = false;
    }
    if (seg.Length > 0) sb.Append($"<polyline points='{seg}' fill='none' stroke='{colors[i]}' stroke-width='1.5' opacity='.8'/>");
}
sb.Append("</svg>");
File.WriteAllText(Path.Combine(outDir, "trio_trajectories.svg"), sb.ToString());
