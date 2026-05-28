using UnityEngine;

public class ShatterburstWeaponController : MonoBehaviour
{
    [Header("Prefabs")]
    [SerializeField] private GameObject grenadePrefab;

    [Header("Spawn Points")]
    [SerializeField] private Transform firePoint;

    [Header("Weapon Settings")]
    [SerializeField] private float launchSpeed = 10f;

    [Header("Special Shot")]
    [SerializeField] private int secondaryPellets = 5;      // ← Fácil de cambiar
    [SerializeField] private float secondarySpread = 20f;     // ← Ángulo entre perdigones

    [Header("Fire Control")]
    [SerializeField] private float fireRate = 0.75f;
    [SerializeField] private float secondaryCooldown = 2f;

    private float nextFireTime;
    private float nextSecondaryTime;

    void Update()
    {
        // Mantener fix del flip horizontal
        float facingDir = Mathf.Sign(transform.root.localScale.x);

        Vector3 fpLocal = firePoint.localPosition;
        firePoint.localPosition = new Vector3(Mathf.Abs(fpLocal.x), fpLocal.y, fpLocal.z);
        firePoint.localRotation = Quaternion.identity;

        if (Input.GetButtonDown("Fire1"))
            PrimaryFire();

        if (Input.GetButtonDown("Fire2"))
            SecondaryFire();
    }

    // ----------------------------------------
    // PRIMARIO
    // ----------------------------------------

    public void PrimaryFire()
    {
        if (Time.time < nextFireTime) return;
        nextFireTime = Time.time + fireRate;

        if (!grenadePrefab || !firePoint) return;

        GameObject grenade = Instantiate(grenadePrefab, firePoint.position, firePoint.rotation);
        Rigidbody2D rb = grenade.GetComponent<Rigidbody2D>();

        if (rb)
        {
            Vector2 shootDir = firePoint.TransformDirection(Vector3.right).normalized;
            rb.linearVelocity = shootDir * launchSpeed;

            float angle = Mathf.Atan2(shootDir.y, shootDir.x) * Mathf.Rad2Deg;
            grenade.transform.rotation = Quaternion.Euler(0, 0, angle);
        }
    }

    // ----------------------------------------
    // SECUNDARIO (MULTIGRANADAS)
    // ----------------------------------------

    public void SecondaryFire()
    {
        if (Time.time < nextSecondaryTime) return;
        nextSecondaryTime = Time.time + secondaryCooldown;

        if (!grenadePrefab || !firePoint) return;

        float half = (secondaryPellets - 1) / 2f;

        for (int i = 0; i < secondaryPellets; i++)
        {
            float angleOffset = (i - half) * secondarySpread;

            Vector2 shootDir =
                Quaternion.Euler(0, 0, angleOffset) *
                firePoint.TransformDirection(Vector3.right);

            GameObject grenade =
                Instantiate(grenadePrefab, firePoint.position, Quaternion.identity);

            Rigidbody2D rb = grenade.GetComponent<Rigidbody2D>();

            if (rb)
            {
                rb.linearVelocity = shootDir.normalized * launchSpeed;

                float angle =
                    Mathf.Atan2(shootDir.y, shootDir.x) * Mathf.Rad2Deg;

                grenade.transform.rotation =
                    Quaternion.Euler(0, 0, angle);
            }
        }
    }
}
