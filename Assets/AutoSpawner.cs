using UnityEngine;

public class AutoSpawner : MonoBehaviour
{
    [Header("Prefab a spawnear")]
    public GameObject prefab;

    [Header("Configuración de spawn")]
    public float spawnInterval = 2f;
    public int spawnAmount = 1;

    [Header("Control de inicio")]
    public bool spawnOnStart = true;

    [Header("Límite opcional de instancias")]
    public bool limitInstances = false;
    public int maxInstances = 10;

    [Header("Lifetime de cada objeto spawneado")]
    public float objectLifetime = 5f;

    private float timer = 0f;
    private int currentInstances = 0;

    void Start()
    {
        if (spawnOnStart)
        {
            Spawn();     // Spawnea inmediatamente
        }

        // En ambos casos, el contador empieza en 0 para mantener consistencia:
        // - Si spawneó al inicio, el siguiente spawn será tras spawnInterval.
        // - Si no, simplemente esperará spawnInterval antes del primer spawn.
        timer = 0f;
    }

    void Update()
    {
        timer += Time.deltaTime;

        if (timer >= spawnInterval)
        {
            timer = 0f;
            Spawn();
        }
    }

    private void Spawn()
    {
        if (limitInstances && currentInstances >= maxInstances)
            return;

        for (int i = 0; i < spawnAmount; i++)
        {
            if (limitInstances && currentInstances >= maxInstances)
                break;

            GameObject obj = Instantiate(prefab, transform.position, Quaternion.identity);
            currentInstances++;

            Destroy(obj, objectLifetime);
        }
    }
}
