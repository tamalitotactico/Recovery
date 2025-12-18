using UnityEngine;

public class FreezeExplosion : MonoBehaviour
{
    [Header("Freeze Settings")]
    public float freezeDuration = 2f;   // segundos que dura el congelamiento
    public float radius = 3f;           // radio de la explosión
    public LayerMask enemyMask;         // capa de enemigos

    // Esta función la llama la granada al explotar
    public void TriggerFreeze()
    {
        // Buscar todos los colliders en el radio de explosión
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, radius, enemyMask);

        foreach (var hit in hits)
        {
            EnemyStateController enemy = hit.GetComponent<EnemyStateController>();
            PlayerStateController player = hit.GetComponent<PlayerStateController>();

            if (enemy != null)
            {
                enemy.FreezeForSeconds(freezeDuration);
            }
            else if (player != null)
            {
                player.FreezeForSeconds(freezeDuration);
            }
        }
    }

    // Dibuja el radio en la vista de escena
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
