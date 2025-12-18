using UnityEngine;

public class GrenadeLauncher : MonoBehaviour
{
    [Header("Grenade Settings")]
    public GameObject grenadePrefab;   // Prefab de la granada
    public Transform firePoint;        // Punto desde donde se lanzará
    public float launchForce = 10f;    // Fuerza de lanzamiento
    public KeyCode launchKey = KeyCode.G; // Tecla para disparar

    void Update()
    {
        if (Input.GetKeyDown(launchKey))
        {
            LaunchGrenade();
        }
    }

    void LaunchGrenade()
    {
        if (grenadePrefab == null || firePoint == null) return;

        // Instanciar la granada en la posición y rotación del firePoint
        GameObject grenadeObj = Instantiate(grenadePrefab, firePoint.position, firePoint.rotation);

        // Aplicar fuerza si tiene Rigidbody2D
        Rigidbody2D rb = grenadeObj.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.AddForce(firePoint.right * launchForce, ForceMode2D.Impulse);
        }
    }
}
