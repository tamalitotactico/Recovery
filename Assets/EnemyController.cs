using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Animator))]
public class EnemyController : MonoBehaviour
{
    [Header("Movimiento")]
    public float moveSpeed = 2f;
    public Transform[] patrolPoints;
    public float patrolStopDistance = 0.1f;
    private int currentPoint = 0;

    [Header("Disparo")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public Vector3 firePointOffset = new Vector3(0.5f, 0.15f, 0f);
    public float bulletSpeed = 10f;
    public float fireRate = 1.5f;
    private float fireCooldown = 0f;
    public float shootingRange = 10f;

    [Header("Jugador")]
    public Transform player;

    Rigidbody2D rb;
    Animator animator;
    Vector3 originalScale;
    bool isGrounded = true;

    [Header("States")]
    public bool freezed = false;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        originalScale = transform.localScale;
        fireCooldown = 0f;
    }

    void Update()
    {
        if (freezed) return; // Si está congelado, no hacer nada
        if (player == null)
            return;

        // --- Movimiento patrulla ---
        if (patrolPoints != null && patrolPoints.Length > 0)
        {
            Transform target = patrolPoints[currentPoint];
            Vector2 newPos = Vector2.MoveTowards(
                rb.position,
                target.position,
                moveSpeed * Time.deltaTime
            );
            rb.MovePosition(newPos);

            // Si llegamos al punto, pasar al siguiente
            if (Vector2.Distance(rb.position, target.position) <= patrolStopDistance)
            {
                currentPoint = (currentPoint + 1) % patrolPoints.Length;
            }
        }

        // --- Animator ---
        float speedParam = Mathf.Clamp01(
            Mathf.Abs(rb.linearVelocity.x) / (moveSpeed == 0 ? 1f : moveSpeed)
        );
        animator.SetFloat("Speed", speedParam);
        animator.SetBool("isJumping", !isGrounded);

        // --- Flip orientación ---
        int facingSign = player.position.x > transform.position.x ? 1 : -1;
        transform.localScale = new Vector3(
            Mathf.Abs(originalScale.x) * facingSign,
            originalScale.y,
            originalScale.z
        );

        // --- FirePoint posición ---
        if (firePoint != null)
        {
            Vector3 localOffset = new Vector3(
                Mathf.Abs(firePointOffset.x) * facingSign,
                firePointOffset.y,
                firePointOffset.z
            );
            firePoint.localPosition = localOffset;
        }

        // --- Raycast en dirección al jugador ---
        fireCooldown -= Time.deltaTime;
        if (firePoint != null)
        {
            Vector2 dir = ((Vector2)player.position - (Vector2)firePoint.position).normalized;

            // Dibujo para debug
            Debug.DrawRay(firePoint.position, dir * shootingRange, Color.red);

            // Lanzar raycast
            RaycastHit2D hit = Physics2D.Raycast(firePoint.position, dir, shootingRange);

            if (hit.collider != null && hit.collider.CompareTag("Player"))
            {
                if (fireCooldown <= 0f)
                {
                    Shoot(dir);
                    fireCooldown = fireRate;
                }
            }
        }
    }

    void Shoot(Vector2 dir)
    {
        GameObject b = Instantiate(bulletPrefab, firePoint.position, Quaternion.identity);
        Rigidbody2D bRb = b.GetComponent<Rigidbody2D>();
        if (bRb != null)
        {
            bRb.linearVelocity = dir * bulletSpeed;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
            isGrounded = true;
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
            isGrounded = false;
    }
}
