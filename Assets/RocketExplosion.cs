using UnityEngine;

public class RocketExplosion : MonoBehaviour
{
    [Header("Componentes")]
    public ParticleSystem[] explosionParticles;

    [Header("Parámetros de daño")]
    public float explosionRadius = 2.5f;
    public float lifetime = 2f;
    public LayerMask damageableMask;

    private bool exploded = false;

    [Header("Audio")]
    public AudioSource explosionSound;

    public void Explode(int damage, GameObject attacker)
    {
        explosionSound.Play();

        if (exploded) return;
        exploded = true;

        // Reproducir partículas
        foreach (var ps in explosionParticles)
        {
            if (ps != null)
                ps.Play();
        }

        // Detectar colisiones en el radio
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explosionRadius, damageableMask);
        foreach (var hit in hits)
        {
            IDamageable dmg = hit.GetComponent<IDamageable>();
            if (dmg != null)
            {
                dmg.TakeDamage(damage, attacker);
            }
        }

        Destroy(gameObject, lifetime);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1, 0.5f, 0, 0.4f);
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}
