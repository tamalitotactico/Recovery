using UnityEngine;

public class RailgunWeaponController : MonoBehaviour
{
    [Header("Prefabs")]
    [SerializeField] private GameObject rayPrefab;

    [Header("Spawn Points")]
    [SerializeField] private Transform firePoint;

    [Header("Weapon Settings")]
    [SerializeField] private float rayDuration = 0.05f;       // duración para Fire1
    [SerializeField] private float fireRate = 0.3f;           // cadencia Fire1
    [SerializeField] private float continuousDuration = 0f;   // 0 = infinito
    [SerializeField] private float chargeTime = 2f;           // tiempo para cargar rayo continuo

    private float nextFireTime;
    private GameObject activeRay;

    private float currentCharge = 0f;
    private bool isCharging = false;

    void Update()
    {
        // Mantener firePoint alineado
        Vector3 fpLocal = firePoint.localPosition;
        firePoint.localPosition = new Vector3(Mathf.Abs(fpLocal.x), fpLocal.y, fpLocal.z);
        firePoint.localRotation = Quaternion.identity;

        // Fire1: disparo instantáneo bloqueado si Fire2 está cargando o activo
        if (Input.GetButtonDown("Fire1"))
            PrimaryFire();

        // Fire2: carga y disparo continuo
        if (Input.GetButton("Fire2"))
        {
            isCharging = true;
            currentCharge += Time.deltaTime;

            // Solo dispara rayo continuo cuando la carga llega al máximo
            if (currentCharge >= chargeTime && activeRay == null)
            {
                StartContinuousFire();
            }
        }
        else
        {
            isCharging = false;
            currentCharge = 0f;
            StopContinuousFire();
        }
    }

    void PrimaryFire()
    {
        // Bloquea disparo primario si Fire2 está cargando o rayo continuo activo
        if (isCharging || activeRay != null) return;

        if (Time.time < nextFireTime) return;
        nextFireTime = Time.time + fireRate;

        if (!rayPrefab || !firePoint) return;

        GameObject ray = Instantiate(rayPrefab, firePoint.position, firePoint.rotation);
        RayController rc = ray.GetComponent<RayController>();
        if (rc)
        {
            rc.firePoint = firePoint;
            rc.duration = rayDuration;
        }
    }

    void StartContinuousFire()
    {
        if (!rayPrefab || !firePoint) return;

        activeRay = Instantiate(rayPrefab, firePoint.position, firePoint.rotation);
        RayController rc = activeRay.GetComponent<RayController>();
        if (rc)
        {
            rc.firePoint = firePoint;
            rc.duration = continuousDuration; // 0 = infinito
        }
    }

    void StopContinuousFire()
    {
        if (activeRay)
        {
            Destroy(activeRay);
            activeRay = null;
        }
    }

    // Para UI: porcentaje de carga de Fire2
    public float GetChargePercentage()
    {
        return Mathf.Clamp01(currentCharge / chargeTime);
    }
}
