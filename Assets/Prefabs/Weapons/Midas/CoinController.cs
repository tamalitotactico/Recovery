using System.Collections.Generic;
using UnityEngine;

public class CoinController : MonoBehaviour
{
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private bool homingActive = false;
    private Transform target;

    [Header("Coin Settings")]
    [SerializeField] private float homingSpeed = 50f;
    [SerializeField] public float lifetime = 3f;
    [SerializeField] public float perfectTimingWindow = 0.1f;

    [Header("Split Prefabs (solo para la moneda principal)")]
    [SerializeField] private GameObject coinShardPrefabA;
    [SerializeField] private GameObject coinShardPrefabB;

    private float timeSinceSpawn;
    private Color originalColor;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        if (sr != null)
            originalColor = sr.color;
    }

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        timeSinceSpawn += Time.deltaTime;

        if (sr != null)
        {
            float perfectTime = lifetime / 2f;

            // Efecto visual del timing perfecto
            if (Mathf.Abs(timeSinceSpawn - perfectTime) <= perfectTimingWindow)
                sr.color = Color.red;
            else
                sr.color = originalColor;
        }
    }

    void FixedUpdate()
    {
        if (homingActive && target != null)
        {
            Vector2 direction = (target.position - transform.position).normalized;
            rb.linearVelocity = direction * homingSpeed;
        }
    }

    public void ActivateHoming(Transform newTarget)
    {
        target = newTarget;
        homingActive = true;
        rb.gravityScale = 0f;
        GetComponent<Collider2D>().isTrigger = true;
    }

    public void SplitShot(Vector3 origin)
    {
        // Verificación esencial: si no hay prefabs de shards, salimos sin romper nada
        if (coinShardPrefabA == null || coinShardPrefabB == null)
        {
            Debug.LogWarning($"[{name}] SplitShot cancelado: faltan prefabs de shards.");
            return;
        }

        Destroy(gameObject);

        List<GameObject> enemies = FindAllEnemies();
        if (enemies.Count == 0) return;

        int numTargets = Mathf.Min(2, enemies.Count);
        GameObject[] shardPrefabs = { coinShardPrefabA, coinShardPrefabB };

        for (int i = 0; i < numTargets; i++)
        {
            GameObject prefab = shardPrefabs[i % shardPrefabs.Length];
            GameObject e = enemies[i];

            // Validamos que el prefab sea correcto
            if (prefab == null)
            {
                Debug.LogError("Uno de los prefabs de shard no está asignado correctamente.");
                continue;
            }

            GameObject shard = Instantiate(prefab, transform.position, Quaternion.identity);

            // Verificamos que tenga CoinController
            var shardCtrl = shard.GetComponent<CoinController>();
            if (shardCtrl != null)
            {
                shardCtrl.ActivateHoming(e.transform);
            }
            else
            {
                Debug.LogWarning($"{prefab.name} no tiene CoinController adjunto.");
            }

            // Impulso inicial para evitar que se queden estáticos
            Rigidbody2D rbShard = shard.GetComponent<Rigidbody2D>();
            if (rbShard)
            {
                Vector2 dir = (e.transform.position - transform.position).normalized;
                rbShard.linearVelocity = dir * 5f;
            }
        }
    }

    private List<GameObject> FindAllEnemies()
    {
        GameObject[] found = GameObject.FindGameObjectsWithTag("Enemy");
        return new List<GameObject>(found);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (homingActive)
        {
            if (collision.CompareTag("Enemy"))
                Destroy(gameObject);
        }
        else
        {
            if (!collision.CompareTag("Bullet"))
                Destroy(gameObject);
        }
    }

    public float TimeSinceSpawn => timeSinceSpawn;
}
