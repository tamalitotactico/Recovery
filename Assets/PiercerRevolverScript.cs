using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PiercerRevolverScript : MonoBehaviour
{
    [Header("Configuración del Disparo")]
    public Transform firePoint;
    public float range = 50f;
    public float normalDamage = 10f;
    public float chargedDamage = 25f;
    public float chargeTime = 1f;
    public float lineDuration = 0.1f;

    [Header("Line Renderers")]
    public LineRenderer normalLine;
    public LineRenderer chargedLine;

    [Header("Audio")]
    public AudioClip normalShotSfx;

    [Range(0f, 1f)]
    public float normalShotVolume = 1f;

    public AudioClip chargedShotSfx;

    [Range(0f, 1f)]
    public float chargedShotVolume = 1f;

    public AudioClip chargingLoopSfx;

    [Range(0f, 1f)]
    public float chargingLoopVolume = 1f;

    public UnityEngine.Audio.AudioMixerGroup sfxMixerGroup;

    [Header("Sprites de Disparo")]
    public GameObject hitEffectPrefab;
    public float hitEffectDuration = 0.3f;

    [Header("Sprite de Carga")]
    public Transform chargeSprite;
    public float maxChargeScale = 1.5f;
    public float chargeGrowSpeed = 2f;
    public float chargeShrinkSpeed = 3f;

    [Header("Propietario / Equipos")]
    public GameObject owner;
    public TeamComponent teamComponent;

    private AudioSource audioSourceLoop; // Fuente para el sonido en loop (carga)
    private AudioSource audioSourceOnce; // Fuente para los sonidos únicos (disparos)
    private Camera mainCamera;
    private bool isCharging = false;
    private float chargeStartTime;
    private Coroutine chargeScaleRoutine;

    [Header("Raycast Mask")]
    public LayerMask raycastMask;

    private void Awake()
    {
        mainCamera = Camera.main;

        // Configuración del audio para el loop de carga
        audioSourceLoop = gameObject.AddComponent<AudioSource>();
        audioSourceLoop.playOnAwake = false;
        audioSourceLoop.loop = true;
        if (sfxMixerGroup != null)
            audioSourceLoop.outputAudioMixerGroup = sfxMixerGroup;

        // Configuración del audio para los disparos
        audioSourceOnce = GetComponent<AudioSource>();
        audioSourceOnce.playOnAwake = false;
        audioSourceOnce.loop = false;
        if (sfxMixerGroup != null)
            audioSourceOnce.outputAudioMixerGroup = sfxMixerGroup;

        if (normalLine != null)
            normalLine.enabled = false;
        if (chargedLine != null)
            chargedLine.enabled = false;

        if (chargeSprite != null)
            chargeSprite.localScale = Vector3.zero;
    }

    private void Update() => HandleInput();

    private void HandleInput()
    {
        // Disparo normal
        if (Input.GetMouseButtonDown(0))
            FireRay(false);

        // Inicia carga
        if (Input.GetMouseButtonDown(1))
        {
            isCharging = true;
            chargeStartTime = Time.time;

            // Inicia el sonido en loop de carga
            if (chargingLoopSfx != null)
            {
                audioSourceLoop.clip = chargingLoopSfx;
                audioSourceLoop.volume = chargingLoopVolume;
                audioSourceLoop.Play();
            }

            // Inicia el crecimiento del sprite de carga
            if (chargeSprite != null)
            {
                if (chargeScaleRoutine != null)
                    StopCoroutine(chargeScaleRoutine);
                chargeScaleRoutine = StartCoroutine(
                    ScaleChargeSprite(maxChargeScale, chargeGrowSpeed)
                );
            }
        }

        // Suelta el botón derecho
        if (Input.GetMouseButtonUp(1))
        {
            if (isCharging)
            {
                float heldTime = Time.time - chargeStartTime;
                if (heldTime >= chargeTime)
                    FireRay(true); // Disparo potenciado
            }

            isCharging = false;

            // Detiene el sonido de carga
            if (audioSourceLoop.isPlaying)
                audioSourceLoop.Stop();

            // Reduce el sprite de carga
            if (chargeSprite != null)
            {
                if (chargeScaleRoutine != null)
                    StopCoroutine(chargeScaleRoutine);
                chargeScaleRoutine = StartCoroutine(ScaleChargeSprite(0f, chargeShrinkSpeed));
            }
        }
    }

    private void FireRay(bool charged)
    {
        if (firePoint == null)
            firePoint = transform;

        Vector3 mouseWorld = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mouseWorld.z = 0f;
        Vector2 dir = ((Vector2)mouseWorld - (Vector2)firePoint.position).normalized;

        if (charged)
            FireChargedRay(dir);
        else
            FireNormalRay(dir);

        // Reinicia el sprite de carga tras disparar
        if (chargeSprite != null)
        {
            if (chargeScaleRoutine != null)
                StopCoroutine(chargeScaleRoutine);
            chargeScaleRoutine = StartCoroutine(ScaleChargeSprite(0f, chargeShrinkSpeed));
        }
    }

    private void FireNormalRay(Vector2 dir)
    {
        Vector2 origin = (Vector2)firePoint.position + dir * 0.1f;
        RaycastHit2D hit = Physics2D.Raycast(origin, dir, range, raycastMask);

        if (hit.collider != null && hit.collider.gameObject == owner)
        {
            origin = (Vector2)firePoint.position + dir * 0.3f;
            hit = Physics2D.Raycast(origin, dir, range, raycastMask);
        }

        Vector3 endPoint = hit.collider
            ? (Vector3)hit.point
            : (Vector3)((Vector2)firePoint.position + dir * range);

        if (hit.collider && hit.collider.gameObject != owner)
            ApplyDamage(hit.collider, normalDamage);

        if (normalLine != null)
            StartCoroutine(ShowLine(normalLine, firePoint.position, endPoint));

        if (normalShotSfx)
            audioSourceOnce.PlayOneShot(normalShotSfx, normalShotVolume);

        SpawnHitEffects(firePoint.position, endPoint);
    }

    private void FireChargedRay(Vector2 dir)
    {
        Vector2 origin = (Vector2)firePoint.position + dir * 0.1f;

        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, dir, range, raycastMask);

        Vector3 endPoint = firePoint.position + (Vector3)(dir * range);

        foreach (var hit in hits)
        {
            if (hit.collider == null)
                continue;
            if (hit.collider.gameObject == owner)
                continue;

            if (hit.collider.CompareTag("Ground") || hit.collider.CompareTag("Wall"))
            {
                endPoint = hit.point;
                break;
            }

            ApplyDamage(hit.collider, chargedDamage);
        }

        if (chargedLine != null)
            StartCoroutine(ShowLine(chargedLine, firePoint.position, endPoint));

        if (chargedShotSfx)
            audioSourceOnce.PlayOneShot(chargedShotSfx, chargedShotVolume);

        SpawnHitEffects(firePoint.position, endPoint);
    }

    private void ApplyDamage(Collider2D target, float dmg)
    {
        if (target.gameObject == owner)
            return;

        TeamComponent targetTeam = target.GetComponent<TeamComponent>();
        if (targetTeam != null && teamComponent != null)
        {
            if (!GameRules.friendlyFire && targetTeam.team == teamComponent.team)
                return;
        }

        IDamageable damageable = target.GetComponent<IDamageable>();
        if (damageable != null)
            damageable.TakeDamage((int)dmg, owner);
    }

    private IEnumerator ShowLine(LineRenderer line, Vector3 start, Vector3 end)
    {
        line.SetPosition(0, start);
        line.SetPosition(1, end);
        line.enabled = true;
        yield return new WaitForSeconds(lineDuration);
        line.enabled = false;
    }

    private IEnumerator ScaleChargeSprite(float targetScale, float speed)
    {
        while (chargeSprite != null && Mathf.Abs(chargeSprite.localScale.x - targetScale) > 0.01f)
        {
            float newScale = Mathf.MoveTowards(
                chargeSprite.localScale.x,
                targetScale,
                speed * Time.deltaTime
            );
            chargeSprite.localScale = Vector3.one * newScale;
            yield return null;
        }

        if (chargeSprite != null)
            chargeSprite.localScale = Vector3.one * targetScale;
    }

    private void SpawnHitEffects(Vector3 start, Vector3 end)
    {
        if (hitEffectPrefab == null)
            return;

        hitEffectPrefab.SetActive(true);

        GameObject startFx = Instantiate(hitEffectPrefab, start, Quaternion.identity);
        GameObject endFx = Instantiate(hitEffectPrefab, end, Quaternion.identity);

        Destroy(startFx, hitEffectDuration);
        Destroy(endFx, hitEffectDuration);

        hitEffectPrefab.SetActive(false);
    }
}
