using UnityEngine;

public class GrenadeController : MonoBehaviour
{
    [Header("Physics Settings")]
    public float gravity = 9.81f;

    [Header("Lifetime")]
    public float maxLife = 5f;

    [Header("Impact Settings")]
    public GameObject impactPrefab;           // El sprite de explosión
    public LayerMask impactLayers;           // Capas contra las que explota
    public float detectionRadius = 0.1f;     // Precisión del impacto

    private Rigidbody2D rb;
    private Vector3 startPos;
    private Vector2 initialVelocity;

    private float t;
    private Vector3 lastPos;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        startPos = transform.position;
        initialVelocity = rb.linearVelocity;

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.linearVelocity = Vector2.zero;
        rb.gravityScale = 0;

        lastPos = transform.position;
    }

    void Update()
    {
        t += Time.deltaTime;

        // Cálculo parabólico
        float x = initialVelocity.x * t;
        float y = initialVelocity.y * t - 0.5f * gravity * t * t;

        Vector3 newPos = startPos + new Vector3(x, y, 0);

        // Detectar impacto entre lastPos → newPos
        CheckForImpact(lastPos, newPos);

        transform.position = newPos;
        lastPos = newPos;

        // Rotación según velocidad real
        Vector2 currentVel = new Vector2(
            initialVelocity.x,
            initialVelocity.y - gravity * t
        );

        float angle = Mathf.Atan2(currentVel.y, currentVel.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);

        if (t >= maxLife)
            Explode();
    }

    // --------------------------
    // DETECCIÓN DE IMPACTO
    // --------------------------
    void CheckForImpact(Vector3 oldPos, Vector3 newPos)
    {
        Vector2 direction = (newPos - oldPos).normalized;
        float distance = Vector2.Distance(oldPos, newPos);

        // Raycast
        RaycastHit2D hit = Physics2D.Raycast(oldPos, direction, distance, impactLayers);

        if (hit.collider != null)
        {
            // Ajustar la granada a la posición exacta del impacto
            transform.position = hit.point;
            Explode();
        }
        else
        {
            // Detección de emergencia por solapamiento
            Collider2D overlap = Physics2D.OverlapCircle(newPos, detectionRadius, impactLayers);
            if (overlap != null)
                Explode();
        }
    }

    // --------------------------
    // EXPLOSIÓN
    // --------------------------
    void Explode()
    {
        if (impactPrefab)
            Instantiate(impactPrefab, transform.position, Quaternion.identity);

        Destroy(gameObject);
    }

    // Gizmo para ver el radius
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}
