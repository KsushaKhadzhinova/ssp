using UnityEngine;

// Задание 2: второй объект (круг) автоматически движется к игроку с постоянной скоростью.
// Перетащите Player в поле Target в Inspector.
public class Chaser : MonoBehaviour
{
    public Transform target;     // за кем бежим (Player)
    public float speed = 2f;     // постоянная скорость

    void Update()
    {
        if (target == null) return;
        // MoveTowards двигает точку к цели на шаг не больше speed * deltaTime (не "перелетает" цель)
        transform.position = Vector2.MoveTowards(transform.position, target.position, speed * Time.deltaTime);
    }
}
