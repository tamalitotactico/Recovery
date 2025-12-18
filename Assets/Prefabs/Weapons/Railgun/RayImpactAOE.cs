using UnityEngine;

public class RayImpactAOE : MonoBehaviour
{
    public float radius = 2f;
    public LayerMask enemyLayers;
    public float damage = 10f;

    void Update()
    {
        // Aplicar daño continuamente mientras exista
        Collider2D[] enemies = Physics2D.OverlapCircleAll(transform.position, radius, enemyLayers);
        foreach (var enemy in enemies)
        {
            // Aquí aplicas el daño
            // enemy.GetComponent<EnemyHealth>()?.TakeDamage(damage);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
