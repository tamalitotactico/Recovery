using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class WeaponPickup : MonoBehaviour
{
    [Header("Prefab del arma a entregar")]
    public GameObject weaponPrefab;

    [Header("Configuración de recolección")]
    [Tooltip("Quién puede recoger esta arma")]
    public PickupTarget pickupTarget = PickupTarget.PlayerOnly;

    [Tooltip("Etiqueta del jugador.")]
    public string playerTag = "Player";

    [Tooltip("Etiqueta de los enemigos.")]
    public string enemyTag = "Enemy";

    [Tooltip("Recoger automáticamente al entrar en contacto")]
    public bool autoPickup = true;

    [Tooltip("Tecla para recoger manualmente (si autoPickup es false)")]
    public KeyCode pickupKey = KeyCode.E;

    [Header("Efectos")]
    public ParticleSystem pickupEffect;
    public AudioClip pickupSound;
    public float floatHeight = 0.3f;
    public float floatSpeed = 2f;

    // Estado
    private IWeaponHandler weaponHandler;
    private bool characterInRange = false;
    private bool collected = false;
    private Vector3 startPosition;
    private SpriteRenderer spriteRenderer;

    // AutoSprite Detector
    public bool autoSetSprite = false;

    public enum PickupTarget
    {
        PlayerOnly,
        EnemyOnly,
        Both,
    }

    private void Start()
    {
        startPosition = transform.position;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        // Configurar sprite del arma
        if (autoSetSprite && spriteRenderer != null && weaponPrefab != null)
        {
            var weaponSprite = weaponPrefab.GetComponentInChildren<SpriteRenderer>();
            if (weaponSprite != null)
                spriteRenderer.sprite = weaponSprite.sprite;
        }
    }

    private void Update()
    {
        if (collected)
            return;

        // Animación
        FloatAnimation();

        // Input manual
        if (!autoPickup && characterInRange && Input.GetKeyDown(pickupKey))
        {
            Collect();
        }
    }

    private void FloatAnimation()
    {
        float yOffset = Mathf.Sin(Time.time * floatSpeed) * floatHeight;
        transform.position = startPosition + new Vector3(0, yOffset, 0);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collected)
            return;

        bool isPlayer = collision.CompareTag(playerTag);
        bool isEnemy = collision.CompareTag(enemyTag);

        // Verificar si este personaje puede recoger
        if (!CanBePickedBy(isPlayer, isEnemy))
            return;

        weaponHandler = collision.GetComponent<IWeaponHandler>();
        if (weaponHandler != null)
        {
            characterInRange = true;

            if (autoPickup)
            {
                Collect();
            }
            else
            {
                Debug.Log($"Presiona {pickupKey} para recoger {weaponPrefab.name}");
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collected)
            return;

        if (weaponHandler != null && weaponHandler.GetGameObject() == collision.gameObject)
        {
            characterInRange = false;
            weaponHandler = null;
        }
    }

    private bool CanBePickedBy(bool isPlayer, bool isEnemy)
    {
        return pickupTarget switch
        {
            PickupTarget.PlayerOnly => isPlayer,
            PickupTarget.EnemyOnly => isEnemy,
            PickupTarget.Both => isPlayer || isEnemy,
            _ => false,
        };
    }

    private void Collect()
    {
        if (collected || weaponHandler == null || weaponPrefab == null)
            return;

        collected = true;

        // Intentar equipar el arma
        if (weaponHandler.EquipWeapon(weaponPrefab))
        {
            PlayPickupEffects();
            HidePickup();
            Destroy(gameObject, 0.5f);
        }
        else
        {
            // Si no pudo equipar, reactivar
            collected = false;
        }
    }

    private void PlayPickupEffects()
    {
        // Sonido
        if (pickupSound != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayTemporary(pickupSound, 1f);
        }

        // Partículas
        if (pickupEffect != null)
        {
            Instantiate(pickupEffect, transform.position, Quaternion.identity);
        }
    }

    private void HidePickup()
    {
        // Ocultar visualmente
        if (spriteRenderer != null)
            spriteRenderer.enabled = false;

        // Desactivar colisionador
        var collider = GetComponent<Collider2D>();
        if (collider != null)
            collider.enabled = false;
    }
}
