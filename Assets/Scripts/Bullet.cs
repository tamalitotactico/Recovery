using UnityEngine;

public class Bullet : MonoBehaviour
{
    [Header("References")]
    public GameObject owner;
    public Team team;

    [Header("Settings")]
    public float damage = 10f;
    public float lifetime = 3f;

    [Header("Components")]
    public SpriteRenderer renderer;
    public ParticleSystem particleSystem;

    private void Start()
    {
        if (particleSystem == null)
            particleSystem = GetComponentInChildren<ParticleSystem>();

        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == gameObject.tag && gameObject.tag != "Pickup")
            return;

        // Evita dañar al emisor
        if (other.gameObject == owner)
            return;

        // Verifica equipo del objetivo
        TeamComponent targetTeam = other.GetComponent<TeamComponent>();
        if (targetTeam != null)
        {
            // Si el fuego amigo está desactivado y son del mismo equipo, no aplica daño
            if (!GameRules.friendlyFire && targetTeam.team == team)
                return;
        }

        // Aplica daño si el objetivo es dañable
        IDamageable damageable = other.GetComponent<IDamageable>();
        if (damageable != null)
        {
            damageable.TakeDamage((int)damage, owner);
        }

        // Reproduce partículas y destruye el proyectil
        if (particleSystem != null)
        {
            particleSystem.transform.SetParent(null);
            particleSystem.Play();
            Destroy(particleSystem.gameObject, particleSystem.main.duration);
        }

        if (renderer != null)
            renderer.enabled = false;

        Destroy(gameObject);
    }
}
