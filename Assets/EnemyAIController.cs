using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyAIPlatformerController : MonoBehaviour
{
    public enum EnemyState
    {
        Wander,
        Chase,
        Flee,
    }

    [Header("Referencias")]
    public Transform player;
    public LayerMask groundLayer;
    public LayerMask platformLayer;

    [Header("Distancias")]
    public float chaseRange = 6f;
    public float fleeRange = 2.5f;
    public float loseChaseRange = 8f;

    [Header("Movimiento")]
    public float wanderSpeed = 1.5f;
    public float chaseSpeed = 3f;
    public float fleeSpeed = 3.5f;

    [Header("Salto")]
    public float jumpForce = 6f;
    public float jumpCheckDistance = 2f;

    [Range(0f, 1f)]
    public float jumpChance = 0.3f;
    public float jumpCheckInterval = 1.5f;

    [Header("Patrullaje")]
    public float wanderChangeInterval = 3f;

    [Header("Animaciones")]
    public Animator animator;

    private EnemyState currentState = EnemyState.Wander;
    private Rigidbody2D rb;
    private Vector2 wanderDirection = Vector2.right;
    private float wanderTimer;
    private float jumpTimer;

    private bool isGrounded;
    private float currentMoveDir; // dirección actual (-1 izquierda, 1 derecha)

    public float groundDetectionDistance = 0.2f;
    [HideInInspector] public bool freezed;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        PickRandomWanderDirection();
        jumpTimer = jumpCheckInterval;
    }

    private void Update()
    {
        if (freezed)
            return;
            
        if (player == null)
            return;

        float distanceToPlayer = Vector2.Distance(transform.position, player.position);
        UpdateState(distanceToPlayer);
        UpdateAnimations();

        UpdateFacingToPlayer();
    }

    private void FixedUpdate()
    {
        if (freezed)
            return;

        UpdateGroundedStatus();

        switch (currentState)
        {
            case EnemyState.Wander:
                Wander();
                break;
            case EnemyState.Chase:
                Chase();
                break;
            case EnemyState.Flee:
                Flee();
                break;
        }

        jumpTimer -= Time.fixedDeltaTime;
        if (jumpTimer <= 0f)
        {
            TryJumpIfPlatformAbove();
            jumpTimer = jumpCheckInterval;
        }
    }

    private void UpdateState(float distance)
    {
        switch (currentState)
        {
            case EnemyState.Wander:
                if (distance < chaseRange)
                    ChangeState(EnemyState.Chase);
                break;

            case EnemyState.Chase:
                if (distance < fleeRange)
                    ChangeState(EnemyState.Flee);
                else if (distance > loseChaseRange)
                    ChangeState(EnemyState.Wander);
                break;

            case EnemyState.Flee:
                if (distance > fleeRange * 1.5f)
                    ChangeState(EnemyState.Wander);
                break;
        }
    }

    private void ChangeState(EnemyState newState)
    {
        if (currentState == newState)
            return;

        currentState = newState;
        if (newState == EnemyState.Wander)
            PickRandomWanderDirection();
    }

    private void Wander()
    {
        wanderTimer += Time.fixedDeltaTime;
        if (wanderTimer >= wanderChangeInterval)
        {
            PickRandomWanderDirection();
            wanderTimer = 0f;
        }

        MoveHorizontal(wanderDirection.x, wanderSpeed);
    }

    private void Chase()
    {
        if (player == null)
            return;
        float dir = Mathf.Sign(player.position.x - transform.position.x);
        MoveHorizontal(dir, chaseSpeed);
    }

    private void Flee()
    {
        if (player == null)
            return;
        float dir = -Mathf.Sign(player.position.x - transform.position.x);
        MoveHorizontal(dir, fleeSpeed);
    }

    private void MoveHorizontal(float direction, float speed)
    {
        Vector2 velocity = rb.linearVelocity;
        velocity.x = direction * speed;
        rb.linearVelocity = velocity;

        currentMoveDir = direction; // Ya no se cambia la escala aquí
    }

    private void UpdateFacing()
    {
        // invierte la escala X para mirar hacia el movimiento
        if (currentMoveDir > 0)
            transform.localScale = new Vector3(
                Mathf.Abs(transform.localScale.x),
                transform.localScale.y,
                transform.localScale.z
            );
        else if (currentMoveDir < 0)
            transform.localScale = new Vector3(
                -Mathf.Abs(transform.localScale.x),
                transform.localScale.y,
                transform.localScale.z
            );
    }

    private void PickRandomWanderDirection()
    {
        wanderDirection = (Random.value < 0.5f) ? Vector2.left : Vector2.right;
    }

    private void TryJumpIfPlatformAbove()
    {
        if (!isGrounded)
            return;

        Vector2 origin = (Vector2)transform.position + Vector2.up * 0.5f;
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.up, jumpCheckDistance, platformLayer);

        if (hit.collider != null && hit.collider != GetComponent<Collider2D>())
        {
            Debug.DrawLine(origin, hit.point, Color.green, 0.1f);

            if (Random.value < jumpChance)
            {
                rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
                // Debug.Log("[EnemyAI] ¡Salto ejecutado!");
            }
        }
        else
        {
            Debug.DrawLine(origin, origin + Vector2.up * jumpCheckDistance, Color.red, 0.1f);
        }
    }

    private void UpdateGroundedStatus()
    {
        isGrounded = Physics2D.Raycast(
            transform.position,
            Vector2.down,
            groundDetectionDistance,
            groundLayer
        );
        Debug.DrawLine(
            transform.position,
            transform.position + Vector3.down * groundDetectionDistance,
            isGrounded ? Color.green : Color.red
        );
    }

    private void UpdateAnimations()
    {
        if (animator == null)
            return;

        float speed = Mathf.Abs(rb.linearVelocity.x);
        animator.SetFloat("Speed", speed);
        animator.SetBool("isJumping", !isGrounded);

        // si se mueve, elegir animación de correr o retroceder
        bool movingRight = currentMoveDir > 0;
        bool facingRight = transform.localScale.x > 0;

        if (speed > 0.1f)
        {
            bool isBackwards = (movingRight != facingRight);
            animator.SetBool("isBackRunning", isBackwards);
            animator.SetBool("isRunning", !isBackwards);
        }
        else
        {
            animator.SetBool("isRunning", false);
            animator.SetBool("isBackRunning", false);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, chaseRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, fleeRange);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, loseChaseRange);
        Gizmos.color = Color.green;
        Gizmos.DrawLine(transform.position, transform.position + Vector3.up * jumpCheckDistance);
    }

    private void UpdateFacingToPlayer()
    {
        if (player == null)
            return;

        float dir = player.position.x - transform.position.x;
        if (dir > 0)
            transform.localScale = new Vector3(
                Mathf.Abs(transform.localScale.x),
                transform.localScale.y,
                transform.localScale.z
            );
        else if (dir < 0)
            transform.localScale = new Vector3(
                -Mathf.Abs(transform.localScale.x),
                transform.localScale.y,
                transform.localScale.z
            );
    }
}
