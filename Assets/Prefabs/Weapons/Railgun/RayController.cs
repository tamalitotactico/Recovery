using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class RayController : MonoBehaviour
{
    public Transform firePoint;
    public float maxDistance = 20f;
    public LayerMask hitLayers;
    public float duration = 0f;           
    public GameObject impactPrefab;       

    private LineRenderer line;
    private float lifeTimer;

    private GameObject activeImpact;      
    private RayImpactAOE aoeScript;       

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        if (line.positionCount < 2)
            line.positionCount = 2;
    }

    void Update()
    {
        if (firePoint == null)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 start = firePoint.position;
        Vector3 direction = firePoint.TransformDirection(Vector3.right);

        RaycastHit2D hit = Physics2D.Raycast(start, direction, maxDistance, hitLayers);
        Vector3 end = hit.collider ? (Vector3)hit.point : start + direction * maxDistance;

        line.SetPosition(0, start);
        line.SetPosition(1, end);
        Debug.DrawLine(start, end, hit.collider ? Color.red : Color.cyan);

        // Impacto
        if (hit.collider != null && hit.collider.CompareTag("Enemy") && impactPrefab)
        {
            if (!activeImpact)
            {
                activeImpact = Instantiate(impactPrefab, end, Quaternion.identity);
                aoeScript = activeImpact.GetComponent<RayImpactAOE>();
                if (aoeScript != null)
                    aoeScript.enemyLayers = hitLayers;
            }
            else
            {
                activeImpact.transform.position = end;
            }
        }
        else
        {
            if (activeImpact)
            {
                Destroy(activeImpact);
                activeImpact = null;
                aoeScript = null;
            }
        }

        if (duration > 0)
        {
            lifeTimer += Time.deltaTime;
            if (lifeTimer >= duration)
                Destroy(gameObject);
        }
    }

    // Este método asegura que el AOE se destruya si el rayo se destruye
    void OnDestroy()
    {
        if (activeImpact)
            Destroy(activeImpact);
    }
}
