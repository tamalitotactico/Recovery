using UnityEngine;

public class RocketLauncherScript : WeaponBase
{
    [Header("Configuración de Cohetes")]
    public GameObject rocketPrefab;
    public float rocketSpeed = 10f;
    public float explosionRadius = 3f;
    public bool homingRockets = false;
    public float homingStrength = 2f;
    
    [Header("Disparo Secundario")]
    public bool hasSecondaryFire = true;
    public int secondaryRocketCount = 3;
    public float secondarySpreadAngle = 30f;
    public float secondarySpeedMultiplier = 0.8f;
    
    public override bool PrimaryFire(Vector2 targetPosition)
    {
        if (!CanFirePrimary() || rocketPrefab == null) 
            return false;
        
        ResetPrimaryCooldown();
        PlayFireEffects();
        
        Vector2 direction = CalculateDirection(targetPosition);
        FireSingleRocket(direction, rocketSpeed, homingRockets);
        
        return true;
    }
    
    public override bool SecondaryFire(Vector2 targetPosition)
    {
        if (!hasSecondaryFire || !CanFireSecondary()) 
            return false;
        
        ResetSecondaryCooldown();
        PlayFireEffects();
        
        Vector2 baseDirection = CalculateDirection(targetPosition);
        FireFanRockets(baseDirection);
        
        return true;
    }
    
    private void FireSingleRocket(Vector2 direction, float speed, bool useHoming)
    {
        if (firePoint == null)
        {
            Debug.LogError("FirePoint no asignado en RocketLauncher!");
            return;
        }
        
        GameObject rocketObj = Instantiate(rocketPrefab, firePoint.position, Quaternion.identity);
        RocketProjectileScript rocket = rocketObj.GetComponent<RocketProjectileScript>();
        
        if (rocket != null)
        {
            // Inicializar con todos los parámetros necesarios
            rocket.Initialize(direction, speed, owner, explosionRadius);
            
            // Configurar homing si está habilitado
            if (useHoming)
            {
                rocket.SetHoming(homingStrength);
            }
        }
        else
        {
            Debug.LogError("El prefab del cohete no tiene RocketProjectileScript!");
        }
    }
    
    private void FireFanRockets(Vector2 baseDirection)
    {
        if (firePoint == null || secondaryRocketCount <= 0) return;
        
        float angleStep = secondarySpreadAngle / (secondaryRocketCount - 1);
        float startAngle = -secondarySpreadAngle / 2f;
        
        for (int i = 0; i < secondaryRocketCount; i++)
        {
            float angle = startAngle + (angleStep * i);
            Vector2 dir = Quaternion.Euler(0, 0, angle) * baseDirection;
            
            GameObject rocketObj = Instantiate(rocketPrefab, firePoint.position, Quaternion.identity);
            RocketProjectileScript rocket = rocketObj.GetComponent<RocketProjectileScript>();
            
            if (rocket != null)
            {
                rocket.Initialize(dir, rocketSpeed * secondarySpeedMultiplier, owner, explosionRadius);
                
                // Los cohetes secundarios siempre tienen homing
                rocket.SetHoming(homingStrength * 1.5f);
            }
        }
    }
    
    /// <summary>
    /// Calcula dirección desde el firePoint hacia la posición objetivo
    /// </summary>
    private Vector2 CalculateDirection(Vector2 targetPosition)
    {
        if (firePoint == null) 
            return (targetPosition - (Vector2)transform.position).normalized;
            
        return (targetPosition - (Vector2)firePoint.position).normalized;
    }
    
    /// <summary>
    /// Para compatibilidad con el sistema antiguo
    /// </summary>
    public void Launch(Vector2 direction, float speed, GameObject attacker)
    {
        FireSingleRocket(direction, speed, false);
    }
}