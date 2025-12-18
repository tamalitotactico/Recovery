using UnityEngine;

public class ParallaxSimple : MonoBehaviour
{
    [Header("Factor de Parallax")]
    [Tooltip("0 = el fondo no se mueve, 1 = se mueve igual que la cámara")]
    [Range(0f, 1f)] public float parallaxX = 0.5f;
    [Range(0f, 1f)] public float parallaxY = 0.5f;

    private Transform cam;
    private Vector3 lastCamPos;

    void Start()
    {
        cam = Camera.main.transform;
        lastCamPos = cam.position;
    }

    void LateUpdate()
    {
        Vector3 delta = cam.position - lastCamPos;

        // movimiento proporcional
        float moveX = delta.x * parallaxX;
        float moveY = delta.y * parallaxY;

        transform.position += new Vector3(moveX, moveY, 0f);

        lastCamPos = cam.position;
    }
}
