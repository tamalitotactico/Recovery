using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    [Header("Módulos")]
    public PlayerMovement movement;
    public PlayerJump jump;
    public PlayerDash dash;
    public PlayerStomp stomp;
    public PlayerSlide slide;

    [Header("Componentes")]
    private Rigidbody2D rb;
    private Animator animator;
    private Camera mainCamera;

    private Vector3 originalScale;

    public bool freezed = false; // Para congelar el brazo

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        mainCamera = Camera.main;

        originalScale = transform.localScale;

        // Inicializar módulos
        movement.Init(rb, animator, transform);
        jump.Init(rb, animator);
        dash.Init(rb, animator, Camera.main, transform.localScale, this);
        stomp.Init(rb, animator);
        slide.Init(rb, animator);
    }

    void Update()
    {
        if (freezed)
            return;

        // Movimiento
        movement.Tick();

        // Saltar
        jump.Tick(movement.isGrounded, stomp.HasStompJump());

        // Dash
        dash.Tick();

        // Stomp & Slide
        stomp.Tick(movement.isGrounded);
        slide.Tick(movement.isGrounded);

        // Orientación hacia mouse
        UpdateLookDirection();

        // Animaciones
        UpdateAnimations();

        if (Input.GetKeyDown(KeyCode.M))
            GetComponent<PlayerStats>().Heal(1);

        if (Input.GetKeyDown(KeyCode.N))
            GetComponent<PlayerStats>().TakeDamage(1, gameObject);
        if (Input.GetKeyDown(KeyCode.B))
            GetComponent<PlayerStats>().TakeDamage(30, gameObject);
    }

    private void UpdateLookDirection()
    {
        Vector3 mousePos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        if (mousePos.x > transform.position.x)
            transform.localScale = new Vector3(
                Mathf.Abs(originalScale.x),
                originalScale.y,
                originalScale.z
            );
        else
            transform.localScale = new Vector3(
                -Mathf.Abs(originalScale.x),
                originalScale.y,
                originalScale.z
            );
    }

    private void UpdateAnimations()
    {
        animator.SetFloat("Speed", Mathf.Abs(rb.linearVelocity.x));
        animator.SetBool("isJumping", !movement.isGrounded);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        movement.OnCollisionEnter2D(collision);
        stomp.OnCollisionEnter2D(collision);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        movement.OnCollisionExit2D(collision);
    }
}
