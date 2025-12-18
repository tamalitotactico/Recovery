using UnityEngine;
using System.Collections;

public class EnemyWeaponHandler : MonoBehaviour, IWeaponHandler
{
    [Header("Configuración del Arma")]
    [Tooltip("Prefab del arma equipada")]
    public GameObject weaponPrefab;
    
    [Tooltip("Punto donde se ancla el arma")]
    public Transform weaponHolder;
    
    [Header("Detección del Objetivo")]
    [Tooltip("Objetivo a atacar (normalmente el jugador)")]
    public Transform target;
    
    [Tooltip("Detección automática del jugador")]
    public bool autoDetectPlayer = true;
    public string playerTag = "Player";
    
    [Tooltip("Rango de detección del objetivo")]
    public float detectionRange = 15f;
    public float attackRange = 10f;
    
    [Header("Comportamiento de Disparo")]
    [Tooltip("Patrón de disparo (contínuo, por ráfagas, etc)")]
    public EnemyFirePattern firePattern = EnemyFirePattern.Continuous;
    
    [Tooltip("Tiempo entre ráfagas (si aplica)")]
    public float burstCooldown = 2f;
    
    [Tooltip("Disparos por ráfaga")]
    public int shotsPerBurst = 3;
    
    [Tooltip("Tiempo entre disparos en ráfaga")]
    public float burstFireRate = 0.2f;
    
    [Header("Visión")]
    public bool requireLineOfSight = true;
    public LayerMask obstacleLayers;
    
    // Estado actual
    private GameObject currentWeaponInstance;
    private IWeapon currentWeapon;
    private bool hasValidTarget = false;
    private bool isInAttackRange = false;
    private Vector2 lastKnownTargetPosition;
    private float visionTimer = 0f;
    private float visionDelay = 0.2f; // Tiempo que debe ver al objetivo
    
    // Para ráfagas
    private int currentBurstShots = 0;
    private float burstTimer = 0f;
    private float cooldownTimer = 0f;
    
    public enum EnemyFirePattern
    {
        Continuous,     // Dispara constantemente
        Burst,          // Ráfagas controladas
        Single,         // Un solo disparo preciso
        Predictive      // Predice movimiento del objetivo
    }
    
    private void Start()
    {
        if (weaponHolder == null)
            weaponHolder = transform;
            
        if (autoDetectPlayer)
            FindPlayerTarget();
            
        if (weaponPrefab != null)
            EquipWeapon(weaponPrefab);
    }
    
    private void Update()
    {
        // 1. Actualizar detección del objetivo
        UpdateTargetDetection();
        
        // 2. Si no hay objetivo válido o no tiene arma, salir
        if (!hasValidTarget || currentWeapon == null)
            return;
            
        // 3. Actualizar rango y visión
        UpdateRangeAndVision();
        
        // 4. Si está en rango y tiene visión, disparar
        if (isInAttackRange && HasLineOfSight())
        {
            switch (firePattern)
            {
                case EnemyFirePattern.Continuous:
                    HandleContinuousFire();
                    break;
                case EnemyFirePattern.Burst:
                    HandleBurstFire();
                    break;
                case EnemyFirePattern.Single:
                    HandleSingleFire();
                    break;
                case EnemyFirePattern.Predictive:
                    HandlePredictiveFire();
                    break;
            }
        }
    }
    
    private void UpdateTargetDetection()
    {
        if (target == null && autoDetectPlayer)
        {
            FindPlayerTarget();
            return;
        }
        
        if (target != null)
        {
            float distance = Vector2.Distance(transform.position, target.position);
            hasValidTarget = (distance <= detectionRange);
            
            if (hasValidTarget)
                lastKnownTargetPosition = target.position;
        }
        else
        {
            hasValidTarget = false;
        }
    }
    
    private void FindPlayerTarget()
    {
        GameObject player = GameObject.FindGameObjectWithTag(playerTag);
        if (player != null)
        {
            target = player.transform;
            hasValidTarget = true;
        }
    }
    
    private void UpdateRangeAndVision()
    {
        if (target == null) return;
        
        float distance = Vector2.Distance(transform.position, target.position);
        isInAttackRange = (distance <= attackRange);
    }
    
    private bool HasLineOfSight()
    {
        if (!requireLineOfSight) return true;
        if (target == null) return false;
        
        Vector2 direction = (target.position - transform.position).normalized;
        float distance = Vector2.Distance(transform.position, target.position);
        
        RaycastHit2D hit = Physics2D.Raycast(
            transform.position,
            direction,
            distance,
            obstacleLayers
        );
        
        bool hasLOS = (hit.collider == null);
        
        // Temporizador de visión (evita disparos instantáneos)
        if (hasLOS)
            visionTimer += Time.deltaTime;
        else
            visionTimer = 0f;
            
        return visionTimer >= visionDelay;
    }
    
    // ===== PATRONES DE DISPARO =====
    
    private void HandleContinuousFire()
    {
        // Dispara constantemente mientras tenga línea de visión
        if (currentWeapon.CanFirePrimary())
        {
            currentWeapon.PrimaryFire(lastKnownTargetPosition);
        }
    }
    
    private void HandleBurstFire()
    {
        if (cooldownTimer > 0)
        {
            cooldownTimer -= Time.deltaTime;
            return;
        }
        
        if (currentBurstShots < shotsPerBurst)
        {
            burstTimer -= Time.deltaTime;
            if (burstTimer <= 0 && currentWeapon.CanFirePrimary())
            {
                currentWeapon.PrimaryFire(lastKnownTargetPosition);
                currentBurstShots++;
                burstTimer = burstFireRate;
            }
        }
        else
        {
            // Terminó la ráfaga, iniciar cooldown
            currentBurstShots = 0;
            cooldownTimer = burstCooldown;
        }
    }
    
    private void HandleSingleFire()
    {
        // Dispara un solo disparo preciso
        if (currentWeapon.CanFirePrimary())
        {
            currentWeapon.PrimaryFire(lastKnownTargetPosition);
            // Pequeña pausa entre disparos
            StartCoroutine(SingleFireCooldown());
        }
    }
    
    private IEnumerator SingleFireCooldown()
    {
        yield return new WaitForSeconds(0.5f);
    }
    
    private void HandlePredictiveFire()
    {
        // Predice la posición futura del objetivo
        if (target != null && currentWeapon.CanFirePrimary())
        {
            Vector2 predictedPosition = PredictTargetPosition();
            currentWeapon.PrimaryFire(predictedPosition);
        }
    }
    
    private Vector2 PredictTargetPosition()
    {
        if (target == null) return lastKnownTargetPosition;
        
        // Predicción simple basada en velocidad
        Rigidbody2D targetRb = target.GetComponent<Rigidbody2D>();
        if (targetRb != null && targetRb.linearVelocity.magnitude > 0.1f)
        {
            float distance = Vector2.Distance(transform.position, target.position);
            float timeToTarget = distance / 10f; // Velocidad aproximada del proyectil
            return (Vector2)target.position + targetRb.linearVelocity * timeToTarget;
        }
        
        return target.position;
    }
    
    // ===== GESTIÓN DEL ARMA =====
    
    public void EquipWeapon(GameObject newWeaponPrefab)
    {
        if (newWeaponPrefab == null) return;
        
        // Remover arma actual
        if (currentWeaponInstance != null)
            Destroy(currentWeaponInstance);
            
        // Instanciar nueva arma
        currentWeaponInstance = Instantiate(newWeaponPrefab, weaponHolder);
        currentWeapon = currentWeaponInstance.GetComponent<IWeapon>();
        
        if (currentWeapon != null)
            currentWeapon.SetOwner(gameObject);
            
        AdjustWeaponPosition();
    }
    
    private void AdjustWeaponPosition()
    {
        if (currentWeaponInstance == null) return;
        
        // Ajustar posición como en el jugador
        Transform gripPoint = currentWeaponInstance.transform.Find("GripPoint");
        if (gripPoint != null)
        {
            currentWeaponInstance.transform.localPosition = -gripPoint.localPosition;
            gripPoint.gameObject.SetActive(false);
        }
    }
    
    // ===== IMPLEMENTACIÓN DE IWeaponHandler =====
    
    // Implementación EXPLÍCITA para evitar conflictos con métodos públicos
    bool IWeaponHandler.EquipWeapon(GameObject weaponPrefab)
    {
        // Llama al método público existente
        EquipWeapon(weaponPrefab);
        return currentWeapon != null; // Devuelve true si se equipó correctamente
    }
    
    bool IWeaponHandler.HasWeapon()
    {
        return currentWeapon != null;
    }
    
    GameObject IWeaponHandler.GetGameObject()
    {
        return gameObject;
    }
    
    // ===== MÉTODOS PÚBLICOS =====
    
    public void ChangeFirePattern(EnemyFirePattern newPattern)
    {
        firePattern = newPattern;
        currentBurstShots = 0;
        cooldownTimer = 0f;
    }
    
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        hasValidTarget = (newTarget != null);
    }
    
    // Propiedad pública para compatibilidad
    public bool HasWeapon() => currentWeapon != null;
    public IWeapon GetCurrentWeapon() => currentWeapon;
    
    // ===== MÉTODOS PARA ENEMIGOS ESPECÍFICOS =====
    
    /// <summary>
    /// Método para que los enemigos disparen con imprecisión
    /// </summary>
    public void EnemyFireWithInaccuracy(Vector2 targetPosition, float inaccuracy = 0.3f)
    {
        if (currentWeapon == null || !currentWeapon.CanFirePrimary()) return;
        
        // Añadir imprecisión al objetivo
        Vector2 impreciseTarget = targetPosition + Random.insideUnitCircle * inaccuracy;
        
        // Usar el método específico para enemigos si está disponible
        if (currentWeapon is WeaponBase weaponBase)
        {
            // Buscar método específico para enemigos
            var method = weaponBase.GetType().GetMethod("EnemyPrimaryFire");
            if (method != null)
            {
                method.Invoke(weaponBase, new object[] { impreciseTarget });
            }
            else
            {
                currentWeapon.PrimaryFire(impreciseTarget);
            }
        }
        else
        {
            currentWeapon.PrimaryFire(impreciseTarget);
        }
    }
    
    /// <summary>
    /// Método rápido para equipar arma y configurar comportamiento
    /// </summary>
    public void QuickEquip(GameObject weapon, EnemyFirePattern pattern = EnemyFirePattern.Continuous)
    {
        EquipWeapon(weapon);
        ChangeFirePattern(pattern);
    }
    
    // ===== DEBUG Y VISUALIZACIÓN =====
    
    private void OnDrawGizmosSelected()
    {
        // Rango de detección
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        
        // Rango de ataque
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        
        // Línea hacia el objetivo (si existe)
        if (Application.isPlaying && target != null && hasValidTarget)
        {
            Gizmos.color = isInAttackRange ? Color.green : Color.yellow;
            Gizmos.DrawLine(transform.position, target.position);
        }
    }
}