using UnityEngine;

public class SimpleMovement : MonoBehaviour
{
    [Header("Velocidad en unidades por segundo")]
    public Vector2 velocity = new Vector2(1f, 0f); // X e Y

    void Update()
    {
        transform.position += (Vector3)(velocity * Time.deltaTime);
    }
}
