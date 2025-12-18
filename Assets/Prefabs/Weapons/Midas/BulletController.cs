using UnityEngine;

public class BulletController : MonoBehaviour
{
    [SerializeField] private float lifetime = 4f; // duración máxima de la bala
    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    private void Start()
    {
        Destroy(gameObject, lifetime); // autodestrucción si no impacta
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Coin"))
        {
            CoinController coin = collision.GetComponent<CoinController>();
            if (coin == null) return;

            float elapsed = coin.TimeSinceSpawn;
            float midLife = coin.lifetime / 2f;

            bool isPerfect = Mathf.Abs(elapsed - midLife) <= coin.perfectTimingWindow;

            if (isPerfect)
                coin.SplitShot(transform.position);
            else
            {
                // Buscar el enemigo más cercano para homing
                GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
                if (enemies.Length == 0) return;

                Transform closest = enemies[0].transform;
                float minDist = Vector2.Distance(transform.position, closest.position);

                foreach (GameObject e in enemies)
                {
                    float dist = Vector2.Distance(transform.position, e.transform.position);
                    if (dist < minDist)
                    {
                        minDist = dist;
                        closest = e.transform;
                    }
                }

                coin.ActivateHoming(closest);
            }

            Destroy(gameObject); // destruye la bala después del impacto
        }
        else
        {
            // destruye la bala al impactar con cualquier otra superficie
            Destroy(gameObject);
        }
    }
}
