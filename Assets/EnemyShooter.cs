using UnityEngine;

public enum ShootState
{
    Disparar,
    NoDisparar,
}

public class EnemyShooter : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Prefab del proyectil (debe tener Rigidbody2D y Bullet.cs)")]
    public GameObject bulletPrefab;

    [Tooltip("Punto desde donde se instancia el proyectil")]
    public Transform shootPoint;

    [Tooltip("Referencia al jugador o su transform")]
    public Transform player;

    [Tooltip("Objeto dueño del disparo (el enemigo principal)")]
    public GameObject owner;

    [Tooltip("Componente de equipo del dueño (opcional, si aplica)")]
    public TeamComponent teamComponent;

    [Header("Parámetros de disparo")]
    public float shootRate = 1f;
    public float bulletForce = 10f;
    public float shootRange = 10f; // Distancia máxima para disparar

    [Header("Raycast y Visión")]
    public bool usarRaycast = false;
    public LayerMask obstacleLayer; // Capas que bloquean la visión
    public float visionDelay = 0.5f; // Tiempo que debe ver al jugador antes de disparar

    private float shootTimer;
    private float visionTimer;
    private ShootState currentState;

    [HideInInspector]
    public bool freezed;

    private void Awake()
    {
        if (shootPoint == null)
            shootPoint = transform; // fallback

        // Si no se asigna manualmente, se intenta obtener desde el owner
        if (teamComponent == null && owner != null)
            teamComponent = owner.GetComponent<TeamComponent>();
    }

    public void SetState(ShootState state)
    {
        currentState = state;
    }

    private void Update()
    {
        if (freezed || currentState != ShootState.Disparar || player == null)
            return;

        float distanceToPlayer = Vector2.Distance(shootPoint.position, player.position);

        // No dispara si el jugador está fuera del rango
        if (distanceToPlayer > shootRange)
        {
            visionTimer = 0f;
            return;
        }

        shootTimer -= Time.deltaTime;

        if (usarRaycast)
        {
            if (TieneLineaDeVision(distanceToPlayer))
            {
                visionTimer += Time.deltaTime;

                if (visionTimer >= visionDelay && shootTimer <= 0f)
                {
                    Shoot();
                    shootTimer = 1f / shootRate;
                    visionTimer = 0f;
                }
            }
            else
            {
                visionTimer = 0f;
            }
        }
        else
        {
            if (shootTimer <= 0f)
            {
                Shoot();
                shootTimer = 1f / shootRate;
            }
        }
    }

    private bool TieneLineaDeVision(float distance)
    {
        Vector2 direction = (player.position - shootPoint.position).normalized;
        RaycastHit2D hit = Physics2D.Raycast(
            shootPoint.position,
            direction,
            distance,
            obstacleLayer
        );

        if (hit.collider != null)
        {
            Debug.DrawLine(shootPoint.position, hit.point, Color.red, 0.1f);
            return false;
        }

        Debug.DrawLine(shootPoint.position, player.position, Color.green, 0.1f);
        return true;
    }

    private void Shoot()
    {
        if (bulletPrefab == null)
            return;

        GameObject bulletObj = Instantiate(bulletPrefab, shootPoint.position, Quaternion.identity);
        Bullet bullet = bulletObj.GetComponent<Bullet>();

        if (bullet != null)
        {
            bullet.owner = owner != null ? owner : gameObject;
            bullet.team = teamComponent != null ? teamComponent.team : Team.Neutral;
        }

        // Evita colisión con el dueño
        if (owner != null)
        {
            Collider2D bulletCol = bulletObj.GetComponent<Collider2D>();
            Collider2D ownerCol = owner.GetComponent<Collider2D>();
            if (bulletCol && ownerCol)
                Physics2D.IgnoreCollision(bulletCol, ownerCol);
        }

        // Dirección y movimiento
        Vector2 dir = (player.position - shootPoint.position).normalized;
        Rigidbody2D rb = bulletObj.GetComponent<Rigidbody2D>();
        if (rb)
        {
            rb.AddForce(dir * bulletForce, ForceMode2D.Impulse);
        }

        bulletObj.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, shootRange);
    }
}
