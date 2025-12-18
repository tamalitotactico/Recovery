using UnityEngine;

public class BerserkPowerUp : MonoBehaviour
{
    [Header("Opciones del PowerUp")]
    public float rotationSpeed = 90f;  // Rotación para dar efecto visual
    public AudioClip pickUpSound;      // Sonido opcional

    private void Update()
    {
        // Rotar el objeto para hacerlo más llamativo
        transform.Rotate(Vector3.forward * rotationSpeed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Verificamos si el objeto que entró es el jugador
        PlayerStateController playerState = other.GetComponent<PlayerStateController>();

        if (playerState != null)
        {
            // Activamos el modo berserk
            playerState.TriggerBerserk();

            // Reproducir sonido si hay uno
            if (pickUpSound != null)
                AudioSource.PlayClipAtPoint(pickUpSound, transform.position);

            // Destruir el power-up tras recogerlo
            Destroy(gameObject);
        }
    }
}
