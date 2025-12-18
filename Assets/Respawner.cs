using UnityEngine;

public class Respawner : MonoBehaviour
{
    [Header("Prefab a instanciar")]
    [SerializeField] private GameObject prefab;

    [Header("Tiempo en segundos antes de respawn")]
    [SerializeField] private float respawnDelay = 3f;

    public GameObject currentInstance;
    private float timer;
    private bool waitingRespawn;

    private void Start()
    {
        // SpawnNew();
    }

    private void Update()
    {
        bool missingInstance = currentInstance == null;
        bool inactiveInstance = currentInstance != null && !currentInstance.activeInHierarchy;

        bool shouldRespawn = (missingInstance || inactiveInstance) && !waitingRespawn;

        if (shouldRespawn)
        {
            waitingRespawn = true;
            timer = respawnDelay;
        }

        if (waitingRespawn)
        {
            timer -= Time.deltaTime;

            if (timer <= 0f)
            {
                waitingRespawn = false;
                ReviveOrRespawn();
            }
        }
    }

    private void ReviveOrRespawn()
    {
        // Caso 1: Fue destruido → instanciar uno nuevo
        if (currentInstance == null)
        {
            SpawnNew();
            return;
        }

        // Caso 2: Solo está desactivado → reactivar
        currentInstance.SetActive(true);

        // Restaurar estado, si aplica
        IDamageable dmg = currentInstance.GetComponent<IDamageable>();
        if (dmg != null)
            dmg.Revive();
    }

    private void SpawnNew()
    {
        currentInstance = Instantiate(prefab, transform.position, transform.rotation);
        currentInstance.SetActive(true);
    }
}
