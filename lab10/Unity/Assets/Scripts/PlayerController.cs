using UnityEngine;

// Задание из методички: управление квадратом с клавиатуры + вращение.
// + Задание 1: ускорение x2 при зажатом Shift.
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5f;      // скорость движения
    public float rotateSpeed = 180f;  // скорость вращения (градусов в секунду)

    void Update()
    {
        // Получаем нажатия клавиш WASD или стрелок: значения от -1 до 1
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        // Задание 1: при зажатом левом Shift скорость умножается на 2
        float speed = moveSpeed;
        if (Input.GetKey(KeyCode.LeftShift))
        {
            speed *= 2f;
        }

        // Движение в 2D (по осям X и Y)
        Vector2 movement = new Vector2(horizontal, vertical);
        transform.Translate(movement * speed * Time.deltaTime);

        // Вращение вокруг оси Z: Q - влево, E - вправо
        if (Input.GetKey(KeyCode.Q))
        {
            transform.Rotate(0, 0, rotateSpeed * Time.deltaTime);
        }
        if (Input.GetKey(KeyCode.E))
        {
            transform.Rotate(0, 0, -rotateSpeed * Time.deltaTime);
        }
    }
}
