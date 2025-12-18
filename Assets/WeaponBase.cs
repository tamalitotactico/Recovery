using UnityEngine;

public abstract class WeaponBase : MonoBehaviour, IWeapon
{
    [Header("Información del Arma")]
    public string weaponName = "Arma";
    public Sprite weaponIcon;
    public WeaponType weaponType = WeaponType.Projectile;
    
    [Header("Munición (si aplica)")]
    public int maxAmmo = 0; // 0 = munición infinita
    public int currentAmmo = 0;
    
    [Header("Cooldowns")]
    public float primaryCooldown = 0.5f;
    public float secondaryCooldown = 2f;
    
    [Header("Efectos Comunes")]
    public AudioSource fireSound;
    public AudioSource reloadSound;
    public ParticleSystem muzzleFlash;
    public Transform firePoint;
    
    // Estado protegido
    protected float nextPrimaryFireTime;
    protected float nextSecondaryFireTime;
    protected GameObject owner;
    
    // ===== IMPLEMENTACIÓN DE IWeapon =====
    
    public abstract bool PrimaryFire(Vector2 targetPosition);
    public abstract bool SecondaryFire(Vector2 targetPosition);
    
    public virtual bool CanFirePrimary() => Time.time >= nextPrimaryFireTime;
    public virtual bool CanFireSecondary() => Time.time >= nextSecondaryFireTime;
    
    public virtual void SetOwner(GameObject newOwner) => owner = newOwner;
    
    // MÉTODO AÑADIDO: Implementación de GetOwner()
    public virtual GameObject GetOwner() => owner;
    
    public virtual WeaponInfo GetWeaponInfo()
    {
        return new WeaponInfo
        {
            weaponName = weaponName,
            icon = weaponIcon,
            type = weaponType,
            maxAmmo = maxAmmo,
            currentAmmo = currentAmmo
        };
    }
    
    public virtual float GetPrimaryCooldownPercent()
    {
        if (primaryCooldown <= 0) return 1f;
        return Mathf.Clamp01((Time.time - (nextPrimaryFireTime - primaryCooldown)) / primaryCooldown);
    }
    
    public virtual float GetSecondaryCooldownPercent()
    {
        if (secondaryCooldown <= 0) return 1f;
        return Mathf.Clamp01((Time.time - (nextSecondaryFireTime - secondaryCooldown)) / secondaryCooldown);
    }
    
    // ===== MÉTODOS PROTEGIDOS =====
    
    protected void PlayFireEffects()
    {
        if (fireSound != null) fireSound.Play();
        if (muzzleFlash != null) muzzleFlash.Play();
    }
    
    protected void ResetPrimaryCooldown() => nextPrimaryFireTime = Time.time + primaryCooldown;
    protected void ResetSecondaryCooldown() => nextSecondaryFireTime = Time.time + secondaryCooldown;
    
    protected Vector2 CalculateDirection(Vector2 targetPosition)
    {
        if (firePoint == null) 
            return (targetPosition - (Vector2)transform.position).normalized;
            
        return (targetPosition - (Vector2)firePoint.position).normalized;
    }
    
    // Método para consumir munición (si aplica)
    protected bool ConsumeAmmo(int amount = 1)
    {
        if (maxAmmo == 0) return true; // Munición infinita
        
        if (currentAmmo >= amount)
        {
            currentAmmo -= amount;
            return true;
        }
        
        return false; // Sin munición
    }
    
    public virtual void Reload(int amount = -1)
    {
        if (maxAmmo == 0) return; // No necesita recarga
        
        if (amount == -1) // Recarga completa
        {
            currentAmmo = maxAmmo;
        }
        else // Recarga parcial
        {
            currentAmmo = Mathf.Min(currentAmmo + amount, maxAmmo);
        }
        
        if (reloadSound != null) reloadSound.Play();
    }
}