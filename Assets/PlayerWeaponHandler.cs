using UnityEngine;
using System.Linq;

public class PlayerWeaponHandler : MonoBehaviour, IWeaponHandler
{
    [Header("Referencias")]
    [Tooltip("Lugar donde aparecerá el arma equipada.")]
    public Transform weaponHolder;
    
    [Tooltip("Cámara para calcular la posición del mouse en el mundo.")]
    public Camera playerCamera;
    
    [Tooltip("Capas para detectar dónde apunta el mouse.")]
    public LayerMask aimLayerMask = ~0;
    public float maxAimDistance = 100f;

    [Header("Arma inicial (opcional)")]
    [Tooltip("Prefab del arma que el jugador tendrá al empezar el juego.")]
    public GameObject startingWeaponPrefab;

    [Header("Referencia actual (solo lectura en ejecución)")]
    public GameObject currentWeaponInstance;
    public GameObject currentWeaponPrefab;
    public IWeapon currentWeapon;

    [Header("Configuración de Input")]
    public KeyCode primaryFireKey = KeyCode.Mouse0;
    public KeyCode secondaryFireKey = KeyCode.Mouse1;
    public KeyCode dropWeaponKey = KeyCode.G;
    public bool autoFire = false;

    // Punto de aim actual
    private Vector2 currentAimPoint;
    private bool hasValidAimTarget = false;
    private float lastPrimaryFireTime;
    private float fireInputBuffer = 0.1f;

    private void Start()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        if (weaponHolder == null)
        {
            Debug.LogError("PlayerWeaponHandler: No se asignó weaponHolder!");
            enabled = false;
            return;
        }

        if (startingWeaponPrefab == null && weaponHolder.childCount == 0)
        {
            startingWeaponPrefab = FindInitialWeapon();
        }

        if (startingWeaponPrefab != null)
        {
            SetWeapon(startingWeaponPrefab);
        }
    }

    private void Update()
    {
        UpdateAimPoint();
        HandleWeaponInput();
        DebugDrawAim();
    }

    private GameObject FindInitialWeapon()
    {
        GameObject[] weapons = Resources.LoadAll<GameObject>("Weapons");
        if (weapons.Length > 0) return weapons[0];
        
        var foundWeapons = Resources.FindObjectsOfTypeAll<GameObject>()
            .Where(go => go.GetComponent<IWeapon>() != null && go.scene.name == null)
            .ToArray();
            
        return foundWeapons.Length > 0 ? foundWeapons[0] : null;
    }

    /// <summary>
    /// Calcula la posición EXACTA del mouse en el mundo 2D
    /// </summary>
    private void UpdateAimPoint()
    {
        if (playerCamera == null) return;

        Vector3 mousePos = Input.mousePosition;
        
        // Establecer la profundidad Z basada en la posición del jugador
        Vector3 playerPos = playerCamera.WorldToScreenPoint(transform.position);
        mousePos.z = playerPos.z;
        
        // Convertir a posición mundial
        Vector3 worldPos = playerCamera.ScreenToWorldPoint(mousePos);
        worldPos.z = 0f; // Asegurar que esté en plano 2D
        
        currentAimPoint = worldPos;
        hasValidAimTarget = true;
    }

    private void HandleWeaponInput()
    {
        if (currentWeapon == null) return;

        bool primaryFireInput = autoFire ? 
            Input.GetKey(primaryFireKey) : 
            Input.GetKeyDown(primaryFireKey);
        
        if (primaryFireInput && CanFirePrimaryWithBuffer())
        {
            if (currentWeapon.PrimaryFire(currentAimPoint))
            {
                lastPrimaryFireTime = Time.time;
            }
        }

        if (Input.GetKeyDown(secondaryFireKey))
        {
            currentWeapon.SecondaryFire(currentAimPoint);
        }

        if (Input.GetKeyDown(dropWeaponKey))
        {
            DropCurrentWeapon();
        }
    }

    private bool CanFirePrimaryWithBuffer()
    {
        if (currentWeapon == null) return false;
        
        if (currentWeapon.CanFirePrimary())
            return true;
            
        if (Time.time - lastPrimaryFireTime <= fireInputBuffer)
            return false;
            
        return false;
    }

    public void SetWeapon(GameObject newWeaponPrefab)
    {
        if (newWeaponPrefab == null)
        {
            Debug.LogWarning("Intentando equipar un arma nula.");
            return;
        }

        var testWeapon = newWeaponPrefab.GetComponent<IWeapon>();
        if (testWeapon == null)
        {
            Debug.LogError($"El prefab {newWeaponPrefab.name} no implementa IWeapon!");
            return;
        }

        RemoveCurrentWeapon();

        currentWeaponInstance = Instantiate(newWeaponPrefab, weaponHolder);
        currentWeaponPrefab = newWeaponPrefab;
        currentWeapon = currentWeaponInstance.GetComponent<IWeapon>();

        if (currentWeapon == null)
        {
            Debug.LogError($"La instancia de {newWeaponPrefab.name} no tiene IWeapon!");
            Destroy(currentWeaponInstance);
            return;
        }

        // Configurar el arma completamente aquí
        currentWeapon.SetOwner(gameObject);
        AdjustWeaponPosition();
        
        // Si el arma necesita configuración adicional, ya está en SetOwner()
    }

    private void AdjustWeaponPosition()
    {
        if (currentWeaponInstance == null) return;

        Transform gripPoint = currentWeaponInstance.transform.Find("GripPoint");
        
        if (gripPoint != null)
        {
            Vector3 offsetPos = -gripPoint.localPosition;
            Quaternion offsetRot = Quaternion.Inverse(gripPoint.localRotation);
            
            currentWeaponInstance.transform.localPosition = offsetPos;
            currentWeaponInstance.transform.localRotation = offsetRot;
            
            // Ocultar el punto de agarre si no es necesario
            gripPoint.gameObject.SetActive(false);
        }
        else
        {
            currentWeaponInstance.transform.localPosition = Vector3.zero;
            currentWeaponInstance.transform.localRotation = Quaternion.identity;
        }
    }

    private void RemoveCurrentWeapon()
    {
        if (currentWeaponInstance == null) return;

        Destroy(currentWeaponInstance);
        currentWeaponInstance = null;
        currentWeaponPrefab = null;
        currentWeapon = null;
    }

    private void DropCurrentWeapon()
    {
        if (currentWeaponInstance == null) return;

        GameObject pickup = CreateWeaponPickup(currentWeaponPrefab);
        pickup.transform.position = transform.position + (Vector3)Random.insideUnitCircle * 1.5f;
        RemoveCurrentWeapon();
    }

    private GameObject CreateWeaponPickup(GameObject weaponPrefab)
    {
        GameObject pickup = new GameObject($"Pickup_{weaponPrefab.name}");
        
        // Añadir colisionador
        var collider = pickup.AddComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = 0.5f;
        
        // Añadir componente pickup
        var pickupComp = pickup.AddComponent<WeaponPickup>();
        pickupComp.weaponPrefab = weaponPrefab;
        pickupComp.autoPickup = true;
        pickupComp.pickupTarget = WeaponPickup.PickupTarget.PlayerOnly;
        
        // Añadir sprite visual
        var spriteRenderer = pickup.AddComponent<SpriteRenderer>();
        var weaponSprite = weaponPrefab.GetComponentInChildren<SpriteRenderer>();
        if (weaponSprite != null)
        {
            spriteRenderer.sprite = weaponSprite.sprite;
            spriteRenderer.sortingOrder = 10;
        }
        
        return pickup;
    }

    // ===== IMPLEMENTACIÓN DE IWeaponHandler =====
    
    bool IWeaponHandler.EquipWeapon(GameObject weaponPrefab)
    {
        SetWeapon(weaponPrefab);
        return currentWeapon != null;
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

    public (float primaryCooldown, float secondaryCooldown) GetCooldownInfo()
    {
        if (currentWeapon == null) return (1f, 1f);
        return (currentWeapon.GetPrimaryCooldownPercent(), currentWeapon.GetSecondaryCooldownPercent());
    }

    public bool CanFirePrimary() => currentWeapon?.CanFirePrimary() ?? false;
    public bool CanFireSecondary() => currentWeapon?.CanFireSecondary() ?? false;
    public Vector2 GetCurrentAimPoint() => currentAimPoint;
    public bool HasValidAim() => hasValidAimTarget;

    /// <summary>
    /// Método rápido para cambiar de arma
    /// </summary>
    public bool SwapWeapon(GameObject newWeaponPrefab)
    {
        if (currentWeapon == null)
        {
            SetWeapon(newWeaponPrefab);
            return true;
        }
        
        DropCurrentWeapon();
        SetWeapon(newWeaponPrefab);
        return true;
    }
    
    /// <summary>
    /// Verifica si puede recoger un arma (siempre true para una sola arma)
    /// </summary>
    public bool CanPickupWeapon()
    {
        // Siempre puede recoger (sistema de una sola arma)
        // Cambia esto si implementas inventario
        return true;
    }

    // ===== DEBUG =====

    private void DebugDrawAim()
    {
        if (!Application.isPlaying || !hasValidAimTarget) return;
        
        Debug.DrawLine(transform.position, currentAimPoint, Color.green, 0.1f);
        DebugDrawCircle(currentAimPoint, 0.1f, Color.red);
    }

    private void DebugDrawCircle(Vector2 center, float radius, Color color)
    {
        int segments = 12;
        float angleStep = 360f / segments;
        Vector2 prevPoint = center + new Vector2(Mathf.Cos(0), Mathf.Sin(0)) * radius;
        
        for (int i = 0; i <= segments; i++)
        {
            float angle = i * angleStep * Mathf.Deg2Rad;
            Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            Debug.DrawLine(prevPoint, point, color);
            prevPoint = point;
        }
    }
}