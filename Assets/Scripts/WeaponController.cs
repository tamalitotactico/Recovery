using UnityEngine;

public class WeaponController : MonoBehaviour, IWeapon
{
    [Header("Configuración de Disparo")]
    [Tooltip("Prefab del proyectil")]
    public GameObject projectilePrefab;

    [Tooltip("Punto desde donde se instancia el proyectil")]
    public Transform firePoint;

    [Tooltip("Velocidad del proyectil (units/seg)")]
    public float projectileSpeed = 15f;

    [Tooltip("Disparos por segundo")]
    public float fireRate = 5f;

    [Header("Disparo Secundario")]
    public bool hasSecondaryFire = false;
    public GameObject secondaryProjectilePrefab;
    public float secondaryFireRate = 2f;
    public float secondaryProjectileSpeed = 20f;
    public int secondaryProjectileCount = 3;
    public float secondarySpreadAngle = 30f;

    [Header("Configuración para Enemigos")]
    [Tooltip("Precisión del enemigo (0 = perfecta, 1 = muy imprecisa)")]
    public float enemyAccuracy = 0.3f;

    [Header("Referencias")]
    [Tooltip("Objeto dueño del arma")]
    private GameObject owner;

    [Header("Efectos")]
    public AudioClip shootSfx;
    public AudioClip secondaryShootSfx;
    [Range(0f, 1f)] public float sfxVolume = 1f;
    public ParticleSystem muzzleFlash;

    // Control
    private float nextPrimaryFireTime = 0f;
    private float nextSecondaryFireTime = 0f;
    private float primaryFireCooldown => 1f / Mathf.Max(0.0001f, fireRate);
    private float secondaryFireCooldown => 1f / Mathf.Max(0.0001f, secondaryFireRate);
    private AudioSource audioSource;

    private void Awake()
    {
        // Configurar AudioSource
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;

        if (firePoint == null)
            firePoint = transform;
    }

    // ===== IMPLEMENTACIÓN COMPLETA DE IWeapon =====

    public bool PrimaryFire(Vector2 targetPosition)
    {
        if (!CanFirePrimary() || projectilePrefab == null || firePoint == null)
            return false;

        nextPrimaryFireTime = Time.time + primaryFireCooldown;

        // Calcular dirección hacia el objetivo
        Vector2 direction = CalculateDirection(targetPosition);

        // Disparar
        FireProjectile(direction, projectilePrefab, projectileSpeed);

        // Efectos
        PlayFireEffects(shootSfx);

        return true;
    }

    public bool SecondaryFire(Vector2 targetPosition)
    {
        if (!hasSecondaryFire || !CanFireSecondary() || secondaryProjectilePrefab == null)
            return false;

        nextSecondaryFireTime = Time.time + secondaryFireCooldown;

        // Calcular dirección base
        Vector2 baseDirection = CalculateDirection(targetPosition);

        if (secondaryProjectileCount > 1)
        {
            // Disparo múltiple en abanico
            FireFanPattern(baseDirection);
        }
        else
        {
            // Disparo único más potente
            FireProjectile(baseDirection, secondaryProjectilePrefab, secondaryProjectileSpeed);
        }

        // Efectos
        PlayFireEffects(secondaryShootSfx ?? shootSfx);

        return true;
    }

    public bool CanFirePrimary() => Time.time >= nextPrimaryFireTime;

    public bool CanFireSecondary() => Time.time >= nextSecondaryFireTime;

    public void SetOwner(GameObject newOwner)
    {
        owner = newOwner;
        
        // Configurar equipo automáticamente si el dueño tiene TeamComponent
        if (newOwner != null)
        {
            TeamComponent teamComp = newOwner.GetComponent<TeamComponent>();
            if (teamComp != null)
            {
                ConfigureForTeam(teamComp.team);
            }
        }
    }

    // MÉTODO AÑADIDO: Implementación de GetOwner()
    public GameObject GetOwner() => owner;

    public float GetPrimaryCooldownPercent()
    {
        if (primaryFireCooldown <= 0)
            return 1f;
        return Mathf.Clamp01(
            (Time.time - (nextPrimaryFireTime - primaryFireCooldown)) / primaryFireCooldown
        );
    }

    public float GetSecondaryCooldownPercent()
    {
        if (!hasSecondaryFire || secondaryFireCooldown <= 0)
            return 1f;
        return Mathf.Clamp01(
            (Time.time - (nextSecondaryFireTime - secondaryFireCooldown)) / secondaryFireCooldown
        );
    }

    // ===== MÉTODOS DE WEAPONINFO (opcional, pero útil) =====
    
    public WeaponInfo GetWeaponInfo()
    {
        return new WeaponInfo
        {
            weaponName = gameObject.name,
            icon = null, // Puedes asignar un Sprite si lo necesitas
            type = WeaponType.Projectile,
            maxAmmo = 0, // Infinito
            currentAmmo = 0
        };
    }

    // ===== MÉTODOS ESPECÍFICOS PARA ENEMIGOS =====

    /// <summary>
    /// Versión con imprecisión para enemigos
    /// </summary>
    public bool EnemyPrimaryFire(Vector2 targetPosition)
    {
        if (!CanFirePrimary()) return false;
        
        // Añadir imprecisión si es enemigo
        if (owner != null && owner.CompareTag("Enemy"))
        {
            Vector2 impreciseTarget = AddInaccuracy(targetPosition, enemyAccuracy);
            return PrimaryFire(impreciseTarget);
        }
        
        return PrimaryFire(targetPosition);
    }

    /// <summary>
    /// Versión con imprecisión para disparo secundario de enemigos
    /// </summary>
    public bool EnemySecondaryFire(Vector2 targetPosition)
    {
        if (!hasSecondaryFire || !CanFireSecondary()) return false;
        
        // Añadir imprecisión si es enemigo
        if (owner != null && owner.CompareTag("Enemy"))
        {
            Vector2 impreciseTarget = AddInaccuracy(targetPosition, enemyAccuracy * 1.5f);
            return SecondaryFire(impreciseTarget);
        }
        
        return SecondaryFire(targetPosition);
    }

    // ===== MÉTODOS INTERNOS =====

    private Vector2 CalculateDirection(Vector2 targetPosition)
    {
        if (firePoint == null)
            return (targetPosition - (Vector2)transform.position).normalized;
            
        return (targetPosition - (Vector2)firePoint.position).normalized;
    }

    private void FireProjectile(Vector2 direction, GameObject prefab, float speed)
    {
        if (prefab == null || firePoint == null)
            return;

        GameObject projectile = Instantiate(prefab, firePoint.position, Quaternion.identity);

        // Rotar hacia la dirección
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        projectile.transform.rotation = Quaternion.Euler(0, 0, angle);

        // Configurar el proyectil si tiene componente Bullet
        Bullet bullet = projectile.GetComponent<Bullet>();
        if (bullet != null)
        {
            bullet.owner = owner;
        }

        // Configurar RocketProjectileScript si es un cohete
        RocketProjectileScript rocket = projectile.GetComponent<RocketProjectileScript>();
        if (rocket != null)
        {
            rocket.Initialize(direction, speed, owner);
        }

        // Configurar Rigidbody2D para movimiento
        Rigidbody2D rb = projectile.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = direction * speed;
        }

        // Ignorar colisión con el dueño
        if (owner != null)
        {
            Collider2D ownerCollider = owner.GetComponent<Collider2D>();
            Collider2D projectileCollider = projectile.GetComponent<Collider2D>();
            if (ownerCollider != null && projectileCollider != null)
            {
                Physics2D.IgnoreCollision(ownerCollider, projectileCollider);
            }
        }
    }

    private void FireFanPattern(Vector2 baseDirection)
    {
        float angleStep = secondarySpreadAngle / (secondaryProjectileCount - 1);
        float startAngle = -secondarySpreadAngle / 2f;

        for (int i = 0; i < secondaryProjectileCount; i++)
        {
            float angle = startAngle + (angleStep * i);
            Vector2 dir = Quaternion.Euler(0, 0, angle) * baseDirection;
            FireProjectile(dir, secondaryProjectilePrefab, secondaryProjectileSpeed);
        }
    }

    private void PlayFireEffects(AudioClip sound)
    {
        // Sonido
        if (sound != null && audioSource != null)
        {
            audioSource.PlayOneShot(sound, sfxVolume);
        }

        // Efectos de partículas
        if (muzzleFlash != null)
        {
            muzzleFlash.Play();
        }
    }

    // ===== MÉTODOS AUXILIARES =====

    /// <summary>
    /// Añade imprecisión al apuntado
    /// </summary>
    private Vector2 AddInaccuracy(Vector2 target, float accuracy)
    {
        // accuracy 0 = perfecto, 1 = máximo error
        float maxError = accuracy * 2f; // Radio del error en unidades
        
        Vector2 error = Random.insideUnitCircle * maxError;
        return target + error;
    }

    /// <summary>
    /// Configura el equipo para todos los componentes del arma
    /// </summary>
    private void ConfigureForTeam(Team team)
    {
        // Buscar todos los componentes que necesiten equipo
        var bullet = GetComponentInChildren<Bullet>();
        if (bullet != null)
        {
            bullet.owner = owner;
        }

        var rocket = GetComponentInChildren<RocketProjectileScript>();
        if (rocket != null)
        {
            // El cohete ya tiene owner, pero podemos configurar equipo adicional
        }
    }

    /// <summary>
    /// Para compatibilidad con el código original
    /// </summary>
    public void ForceFire(Vector2 direction)
    {
        PrimaryFire((Vector2)firePoint.position + direction);
    }

    /// <summary>
    /// Configurar rápidamente desde código
    /// </summary>
    public void Configure(
        float newFireRate,
        float newProjectileSpeed,
        GameObject newProjectilePrefab = null
    )
    {
        fireRate = newFireRate;
        projectileSpeed = newProjectileSpeed;

        if (newProjectilePrefab != null)
        {
            projectilePrefab = newProjectilePrefab;
        }
    }

    /// <summary>
    /// Cambia el prefab del proyectil en tiempo de ejecución
    /// </summary>
    public void ChangeProjectile(GameObject newProjectile)
    {
        projectilePrefab = newProjectile;
    }

    /// <summary>
    /// Cambia la velocidad del proyectil en tiempo de ejecución
    /// </summary>
    public void ChangeProjectileSpeed(float newSpeed)
    {
        projectileSpeed = newSpeed;
    }

    /// <summary>
    /// Cambia la tasa de disparo en tiempo de ejecución
    /// </summary>
    public void ChangeFireRate(float newFireRate)
    {
        fireRate = newFireRate;
    }

    // ===== PROPERTIES PÚBLICAS =====

    public float CurrentFireRate => fireRate;
    public float CurrentProjectileSpeed => projectileSpeed;
    public bool HasSecondary => hasSecondaryFire;
    public Transform FirePoint => firePoint;

    // Para debug
    private void OnDrawGizmosSelected()
    {
        if (firePoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(firePoint.position, 0.1f);
            Gizmos.DrawRay(firePoint.position, firePoint.right * 1f);
        }
    }
}