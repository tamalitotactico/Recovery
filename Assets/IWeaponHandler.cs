using UnityEngine;

public interface IWeaponHandler
{
    bool EquipWeapon(GameObject weaponPrefab);
    bool HasWeapon();
    GameObject GetGameObject();
}