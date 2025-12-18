using System.Collections.Generic;
using UnityEngine;

public class PickupSpawner : MonoBehaviour
{
    [Header("Graph Reference")]
    public NavigationGraph2D navigationGraph;

    [Header("Spawn Settings")]
    public float spawnInterval = 5f;       // Frecuencia de intento de spawn
    public float delaySpawn = 1.5f;        // Tiempo entre partículas y aparición del ítem
    public int maxItems = 10;              // Máximo de ítems simultáneos

    [Header("Prefabs")]
    public GameObject[] itemPrefabs;       // Prefabs seleccionables desde inspector
    public ParticleSystem[] spawnVFX;      // Partículas que se activan en el segundo 0

    private readonly List<GameObject> activeItems = new List<GameObject>();
    private List<Node> validNodes = new List<Node>();

    [Header("SFX")]
    public AudioClip prepareSpawnSound;
    public AudioClip spawnSound;
    

    private void Start()
    {
        if (navigationGraph == null)
        {
            Debug.LogError("[PickupSpawner] NavigationGraph2D no asignado.");
            enabled = false;
            return;
        }

        // Extrae nodos válidos
        CacheValidNodes();

        // Inicia loop
        InvokeRepeating(nameof(TrySpawn), spawnInterval, spawnInterval);
    }

    private void CacheValidNodes()
    {
        validNodes.Clear();

        foreach (var node in navigationGraph.GetAllWalkableNodes())
        {
            // Condición estricta: nodo realmente útil y libre
            if (node.walkable &&
                node.nodeType != NodeType.FallEdge &&
                node.nodeType != NodeType.FallLanding &&
                node.nodeType != NodeType.JumpStart)
            {
                validNodes.Add(node);
            }
        }
    }

    private void TrySpawn()
    {
        // Límite de ítems activos
        if (activeItems.Count >= maxItems)
            return;

        // No hay nodos válidos
        if (validNodes.Count == 0)
            return;

        // Selecciona nodo y genera proceso
        Node node = validNodes[Random.Range(0, validNodes.Count)];

        Vector3 spawnPosition = node.position;

        StartCoroutine(SpawnRoutine(spawnPosition));
    }

    private System.Collections.IEnumerator SpawnRoutine(Vector3 spawnPosition)
    {
        // Reproduce efectos al instante
        foreach (var fx in spawnVFX)
        {
            ParticleSystem instance = Instantiate(fx, spawnPosition, Quaternion.identity);
            instance.Play();
        }

        // Reproduce sonido
        if (prepareSpawnSound != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayTemporary(prepareSpawnSound, 1f);
        }

        // Espera el delay para aparecer el ítem
        yield return new WaitForSeconds(delaySpawn);

        // Selecciona un prefab random
        GameObject prefab = itemPrefabs[Random.Range(0, itemPrefabs.Length)];

        GameObject item = Instantiate(prefab, spawnPosition, Quaternion.identity);

        // Guarda el ítem para control de límite
        activeItems.Add(item);

        // Reproduce sonido de spawn
        if (spawnSound != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayTemporary(spawnSound, 1f);
        }
    
        // Registra callback opcional si el ítem se destruye
        ItemAutoUnregister unregister = item.AddComponent<ItemAutoUnregister>();
        unregister.onDestroyed = () => activeItems.Remove(item);
    }
}


// --- Clase auxiliar para limpiar lista de ítems al destruirse ---
public class ItemAutoUnregister : MonoBehaviour
{
    public System.Action onDestroyed;

    private void OnDestroy()
    {
        onDestroyed?.Invoke();
    }
}
