// IWeapon.cs
using UnityEngine;

public interface IWeapon
{
    // Métodos que TODAS las armas deben tener
    bool PrimaryFire(Vector2 targetPosition);
    bool SecondaryFire(Vector2 targetPosition);
    bool CanFirePrimary();
    bool CanFireSecondary();
    void SetOwner(GameObject owner);
    GameObject GetOwner(); // Nuevo
    
    // Información para UI/sistema
    // WeaponInfo GetWeaponInfo();
    float GetPrimaryCooldownPercent();
    float GetSecondaryCooldownPercent();
}

[System.Serializable]
public struct WeaponInfo
{
    public string weaponName;
    public Sprite icon;
    public WeaponType type;
    public int maxAmmo;
    public int currentAmmo;
}

public enum WeaponType
{
    Projectile,     // Lanza proyectiles (rocket, bala)
    Hitscan,        // Impacto instantáneo (rayo)
    Melee,          // Cuerpo a cuerpo
    AreaOfEffect    // Área (granada)
}