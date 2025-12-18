using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class RocketProjectileScript : MonoBehaviour
{
    [Header("Configuración")]
    public GameObject explosionPrefab; // Tu RocketExplosion prefab
    public int damage = 50;
    public float maxLifetime = 5f;
    public float explosionRadius = 3f;

    [Header("Homing")]
    public bool isHoming = false;
    public float homingStrength = 2f;
    public float homingStartDistance = 10f;

    [Header("Efectos")]
    public TrailRenderer trailRenderer;
    public ParticleSystem engineParticles;

    // Referencias
    private Rigidbody2D rb;
    private GameObject attacker;
    private Transform target;
    private Vector2 initialDirection;
    private float speed;
    private bool hasExploded = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        // Destruir automáticamente después de un tiempo
        Destroy(gameObject, maxLifetime);

        // Iniciar efectos
        if (engineParticles != null && !engineParticles.isPlaying)
        {
            engineParticles.Play();
        }
    }

    /// <summary>
    /// Método de inicialización compatible con RocketLauncherScript
    /// </summary>
    public void Initialize(
        Vector2 direction,
        float speed,
        GameObject attacker,
        float explosionRadius = 3f
    )
    {
        this.initialDirection = direction.normalized;
        this.speed = speed;
        this.attacker = attacker;
        this.explosionRadius = explosionRadius;

        // Establecer velocidad inicial
        rb.linearVelocity = direction * speed;

        // Orientar el cohete hacia la dirección
        if (direction != Vector2.zero)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }

        // Buscar objetivo para homing
        if (isHoming)
        {
            FindTarget();
        }
    }

    /// <summary>
    /// Método alternativo para compatibilidad con código antiguo
    /// </summary>
    public void Launch(Vector2 direction, float speed, GameObject attacker)
    {
        Initialize(direction, speed, attacker, explosionRadius);
    }

    /// <summary>
    /// Configurar homing (para RocketLauncherScript)
    /// </summary>
    public void SetHoming(float strength, GameObject specificTarget = null)
    {
        isHoming = true;
        homingStrength = strength;

        if (specificTarget != null)
        {
            target = specificTarget.transform;
        }
        else
        {
            FindTarget();
        }
    }

    /// <summary>
    /// Buscar objetivo más cercano
    /// </summary>
    private void FindTarget()
    {
        // Buscar jugador si el atacante es enemigo
        if (attacker != null && attacker.CompareTag("Enemy"))
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                target = player.transform;
                return;
            }
        }

        // Buscar enemigo si el atacante es jugador
        if (attacker != null && attacker.CompareTag("Player"))
        {
            GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
            if (enemies.Length > 0)
            {
                // Encontrar el más cercano
                Transform closest = null;
                float closestDistance = Mathf.Infinity;

                foreach (GameObject enemy in enemies)
                {
                    float distance = Vector2.Distance(transform.position, enemy.transform.position);
                    if (distance < closestDistance && distance <= homingStartDistance)
                    {
                        closestDistance = distance;
                        closest = enemy.transform;
                    }
                }

                target = closest;
            }
        }
    }

    void FixedUpdate()
    {
        if (isHoming && target != null)
        {
            ApplyHoming();
        }

        // Mantener velocidad constante
        if (rb.linearVelocity.magnitude < speed * 0.9f)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * speed;
        }
    }

    /// <summary>
    /// Aplicar homing hacia el objetivo
    /// </summary>
    private void ApplyHoming()
    {
        Vector2 directionToTarget = (target.position - transform.position).normalized;
        Vector2 currentVelocity = rb.linearVelocity.normalized;

        // Calcular nueva dirección con fuerza de homing
        Vector2 newDirection = Vector2
            .Lerp(currentVelocity, directionToTarget, homingStrength * Time.fixedDeltaTime)
            .normalized;

        // Aplicar nueva velocidad
        rb.linearVelocity = newDirection * speed;

        // Rotar hacia la dirección
        if (newDirection != Vector2.zero)
        {
            float angle = Mathf.Atan2(newDirection.y, newDirection.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == gameObject.tag && gameObject.tag != "Pickup")
            return;

        if (hasExploded)
            return;

        // No explotar si colisiona con el atacante (evitar auto-daño inmediato)
        if (other.gameObject == attacker)
            return;

        Explode();
    }

    /// <summary>
    /// Explotar usando tu RocketExplosion original
    /// </summary>
    void Explode()
    {
        if (hasExploded)
            return;
        hasExploded = true;

        // Crear explosión visual usando tu prefab
        if (explosionPrefab != null)
        {
            GameObject exp = Instantiate(explosionPrefab, transform.position, Quaternion.identity);

            // Obtener y configurar tu RocketExplosion script
            RocketExplosion explosionScript = exp.GetComponent<RocketExplosion>();
            if (explosionScript != null)
            {
                // Usar el método original de tu RocketExplosion
                explosionScript.Explode(damage, attacker);
            }
            else
            {
                Debug.LogWarning("El prefab de explosión no tiene RocketExplosion script");
            }
        }
        else
        {
            Debug.LogWarning("No hay prefab de explosión asignado");
        }

        // Aplicar daño en área adicional (opcional, por si acaso)
        ApplyAreaDamage();

        // Detener efectos
        if (trailRenderer != null)
        {
            trailRenderer.transform.SetParent(null); // Separar el trail
            Destroy(trailRenderer.gameObject, trailRenderer.time);
        }

        if (engineParticles != null)
        {
            engineParticles.Stop();
        }

        // Destruir este proyectil
        Destroy(gameObject);
    }

    /// <summary>
    /// Daño en área de respaldo (por si RocketExplosion no funciona)
    /// </summary>
    private void ApplyAreaDamage()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explosionRadius);

        foreach (Collider2D hit in hits)
        {
            // No dañar al atacante
            if (hit.gameObject == attacker)
                continue;

            // Verificar si el objeto puede recibir daño
            IDamageable damageable = hit.GetComponent<IDamageable>();
            if (damageable != null)
            {
                // Calcular daño basado en distancia
                float distance = Vector2.Distance(transform.position, hit.transform.position);
                float damageMultiplier = 1f - Mathf.Clamp01(distance / explosionRadius);
                int finalDamage = Mathf.RoundToInt(damage * damageMultiplier);

                damageable.TakeDamage(finalDamage, attacker);
            }
        }
    }

    // Para debug
    void OnDrawGizmosSelected()
    {
        if (Application.isPlaying)
        {
            // Radio de explosión
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, explosionRadius);

            // Dirección de homing
            if (isHoming && target != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(transform.position, target.position);
            }

            // Radio de inicio de homing
            if (isHoming)
            {
                Gizmos.color = new Color(1, 1, 0, 0.2f);
                Gizmos.DrawWireSphere(transform.position, homingStartDistance);
            }
        }
    }

    /// <summary>
    /// Método para configurar desde inspector o código
    /// </summary>
    public void Configure(int newDamage, float newExplosionRadius, float newSpeed)
    {
        damage = newDamage;
        explosionRadius = newExplosionRadius;
        speed = newSpeed;
    }
}
