using UnityEngine;   // подключаем классы движка Unity

// Задание 2: второй объект (круг) автоматически движется к игроку с постоянной скоростью.
// Перетащите Player в поле Target в Inspector.
public class Chaser : MonoBehaviour   // MonoBehaviour - базовый класс всех скриптов-компонентов
{
    public Transform target;     // за кем бежим (Transform игрока); public - видно в Inspector
    public float speed = 2f;     // скорость в юнитах за секунду; f - тип float

    void Update()                // Unity вызывает этот метод каждый кадр
    {
        if (target == null) return;   // цель не назначена - выходим, чтобы не было ошибки
        // MoveTowards двигает точку к цели на шаг не больше speed * deltaTime и не "перелетает" цель
        transform.position = Vector2.MoveTowards(transform.position, target.position, speed * Time.deltaTime);
    }
}
