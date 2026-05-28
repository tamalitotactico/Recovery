using UnityEngine;

public class GrenadeImpactAOE : MonoBehaviour
{
    [Header("Lifetime")]
    public float duration = 0.35f;   // tiempo que dura el sprite de explosión

    private float timer;

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= duration)
            Destroy(gameObject);
    }
}
