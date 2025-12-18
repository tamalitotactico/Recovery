using UnityEngine;

public class MidasWeaponController : MonoBehaviour
{
    [Header("Prefabs")]
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private GameObject coinPrefab;

    [Header("Spawn Points")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private Transform coinThrowOrigin;

    [Header("Weapon Settings")]
    [SerializeField] private float bulletSpeed = 50f;
    [SerializeField] private float coinThrowForce = 5f;

    [Header("Fire Control")]
    [SerializeField] private float fireRate = 0.25f;
    [SerializeField] private float specialCooldown = 1.5f;

    [Header("Coin Throw Angle Range")]
    [Range(35f, 90f)]
    [SerializeField] private float minThrowAngle = 35f;
    [Range(35f, 90f)]
    [SerializeField] private float maxThrowAngle = 90f;

    private float nextFireTime;
    private float nextSpecialTime;

    void Update()
    {
        // El facingDir ya se usa solo para rotación, no para mover el firePoint
        float facingDir = Mathf.Sign(transform.root.localScale.x);

        Vector3 fpLocal = firePoint.localPosition;
        firePoint.localPosition = new Vector3(Mathf.Abs(fpLocal.x), fpLocal.y, fpLocal.z); 
        firePoint.localRotation = Quaternion.identity; // no invertir, el sprite del arma ya se voltea con el personaje

        if (Input.GetButtonDown("Fire1")||Input.GetMouseButtonDown(0))
            PrimaryFire();

        if (Input.GetButtonDown("Fire2")||Input.GetMouseButtonDown(1))
            SpecialFire();
    }


    public void PrimaryFire()
{
    if (Time.time < nextFireTime) return;
    nextFireTime = Time.time + fireRate;

    if (!bulletPrefab || !firePoint) return;

    GameObject bullet = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
    Rigidbody2D rb = bullet.GetComponent<Rigidbody2D>();
    if (rb)
    {
        // Usamos la dirección global para que respete el flip del personaje y la rotación del arma
        Vector2 shootDir = firePoint.TransformDirection(Vector3.right).normalized;
        rb.linearVelocity = shootDir * bulletSpeed;

        // Rotar la bala para que el sprite mire hacia la dirección
        float angle = Mathf.Atan2(shootDir.y, shootDir.x) * Mathf.Rad2Deg;
        bullet.transform.rotation = Quaternion.Euler(0, 0, angle);
    }
}



    public void SpecialFire()
    {
        if (Time.time < nextSpecialTime) return;
        nextSpecialTime = Time.time + specialCooldown;

        if (!coinPrefab || !coinThrowOrigin) return;

        GameObject coin = Instantiate(coinPrefab, coinThrowOrigin.position, coinThrowOrigin.rotation);
        Rigidbody2D rb = coin.GetComponent<Rigidbody2D>();
        if (rb)
        {
            float facingDir = Mathf.Sign(transform.root.localScale.x);
            Vector2 baseDir = new Vector2(facingDir, 0);

            float randomAngle = Random.Range(minThrowAngle, maxThrowAngle);
            if (facingDir < 0) randomAngle = -randomAngle;

            Vector2 launchDir = Quaternion.Euler(0, 0, randomAngle) * baseDir;
            rb.AddForce(launchDir * coinThrowForce, ForceMode2D.Impulse);
        }
    }
}
