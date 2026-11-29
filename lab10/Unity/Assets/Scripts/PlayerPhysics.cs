using UnityEngine;

// Задание 3: физика. На объекте должны быть Rigidbody2D (Gravity Scale = 0 для вида сверху) и Collider2D.
// Движение через скорость Rigidbody2D вместо transform.Translate.
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerPhysics : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float rotateSpeed = 180f;
    private Rigidbody2D rb;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();   // берём компонент один раз при создании объекта
    }

    void Update()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        float speed = Input.GetKey(KeyCode.LeftShift) ? moveSpeed * 2f : moveSpeed;   // ускорение из задания 1

        Vector2 movement = new Vector2(horizontal, vertical) * speed;
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = movement;       // в Unity 6 свойство velocity переименовано в linearVelocity
#else
        rb.velocity = movement;
#endif

        if (Input.GetKey(KeyCode.Q)) transform.Rotate(0, 0, rotateSpeed * Time.deltaTime);
        if (Input.GetKey(KeyCode.E)) transform.Rotate(0, 0, -rotateSpeed * Time.deltaTime);
    }

    // Столкновения: сработает, если у обоих объектов есть Collider2D (хотя бы у одного - Rigidbody2D)
    void OnCollisionEnter2D(Collision2D collision)
    {
        Debug.Log("Столкновение с " + collision.gameObject.name);
    }
}
