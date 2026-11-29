using UnityEngine;

// ДОП. задание преподавателя: три объекта (квадрат, круг, треугольник) бегают друг за другом по кругу:
// квадрат -> догоняет круг, круг -> догоняет треугольник, треугольник -> догоняет квадрат.
// Объекты стартуют в углах и движутся по диагоналям (по прямой к цели).
// Использование: создайте пустой GameObject, повесьте на него этот скрипт и нажмите Play - всё создаётся само.
public class ChaseTrio : MonoBehaviour
{
    public float speed = 2.5f;          // скорость всех объектов
    public float catchDistance = 0.4f;  // расстояние "поймал"
    public Vector2 bounds = new Vector2(7f, 4f);   // половина размеров поля

    private Transform[] shapes = new Transform[3];
    private int[] catches = new int[3];

    void Start()
    {
        Color[] colors = { Color.red, Color.green, Color.cyan };
        string[] names = { "Square", "Circle", "Triangle" };
        // Стартовые позиции в трёх углах - движение к цели идёт по диагонали
        Vector2[] starts = { new Vector2(-bounds.x, -bounds.y), new Vector2(bounds.x, -bounds.y), new Vector2(-bounds.x, bounds.y) };

        for (int i = 0; i < 3; i++)
        {
            var go = new GameObject(names[i]);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = MakeSprite(i);
            sr.color = colors[i];
            go.transform.position = starts[i];
            shapes[i] = go.transform;
        }
    }

    void Update()
    {
        for (int i = 0; i < 3; i++)
        {
            Transform me = shapes[i];
            Transform target = shapes[(i + 1) % 3];   // кого догоняем
            me.position = Vector2.MoveTowards(me.position, target.position, speed * Time.deltaTime);

            if (Vector2.Distance(me.position, target.position) < catchDistance)
            {
                catches[i]++;
                Debug.Log(me.name + " догнал " + target.name + " (всего " + catches[i] + ")");
                // "пойманный" перепрыгивает в случайную точку поля, и погоня продолжается
                target.position = new Vector2(Random.Range(-bounds.x, bounds.x), Random.Range(-bounds.y, bounds.y));
            }
        }
    }

    // Рисуем спрайты кодом: 0 - квадрат, 1 - круг, 2 - треугольник (чтобы не импортировать картинки)
    static Sprite MakeSprite(int kind)
    {
        int size = 64;
        var tex = new Texture2D(size, size);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool inside = true;
                float fx = x / (size - 1f), fy = y / (size - 1f);
                if (kind == 1) inside = (fx - 0.5f) * (fx - 0.5f) + (fy - 0.5f) * (fy - 0.5f) <= 0.25f;
                if (kind == 2) inside = Mathf.Abs(fx - 0.5f) <= (1f - fy) * 0.5f;   // вершина сверху
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);   // 1 юнит = 64 пикселя
    }
}
