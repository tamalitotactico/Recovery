using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal; // necesario para Light2D

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Grenade : MonoBehaviour
{
    [Header("References")]
    public GameObject grenadeModel; // Objeto visual de la granada
    public GameObject explosion; // Objeto que contiene los particle systems (inactivo al inicio)
    public FreezeExplosion freezeExplosion; // Referencia al script que congela enemigos
    public Light2D explosionLight; // Luz 2D para el destello de la explosión

    [Header("Timing")]
    public float fuseTime = 3f; // Tiempo antes de la explosión
    public float cleanupDelay = 2f; // Tiempo antes de destruir todo el objeto
    public float lightFadeDuration = 1.5f; // Tiempo que tarda en desvanecerse la luz

    private bool hasExploded = false;
    private Rigidbody2D rb;
    private Collider2D col;

    [Header("SFX")]
    public AudioClip explosionSound;
    public AudioSource audioSource;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        if (explosion != null)
            explosion.SetActive(false);

        if (explosionLight != null)
            explosionLight.enabled = false; // empieza apagada

        StartCoroutine(DetonateAfterTime(fuseTime));
    }

    private IEnumerator DetonateAfterTime(float time)
    {
        yield return new WaitForSeconds(time);
        Explode();
    }

    private void Explode()
    {
        if (audioSource != null && explosionSound != null)
        {
            audioSource.PlayOneShot(explosionSound);
        }

        if (hasExploded)
            return;
        hasExploded = true;

        // Congelar granada en el punto de explosión
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        if (col != null)
            col.enabled = false;

        if (grenadeModel != null)
            Destroy(grenadeModel);

        // Activar y reproducir la explosión
        if (explosion != null)
        {
            explosion.SetActive(true);
            ParticleSystem[] psArray = explosion.GetComponentsInChildren<ParticleSystem>();
            foreach (var ps in psArray)
            {
                ps.Play();
            }
        }

        // Luz de explosión
        if (explosionLight != null)
        {
            explosionLight.enabled = true;
            StartCoroutine(FadeLight(explosionLight, lightFadeDuration));
        }

        // Congelar enemigos cercanos
        if (freezeExplosion != null)
        {
            freezeExplosion.TriggerFreeze();
        }

        Destroy(gameObject, cleanupDelay);
    }

    private IEnumerator FadeLight(Light2D light, float duration)
    {
        float startIntensity = light.intensity;
        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;
            float t = time / duration;
            light.intensity = Mathf.Lerp(startIntensity, 0f, t);
            yield return null;
        }

        light.intensity = 0f;
        light.enabled = false; // apagar después de desvanecer
    }
}
