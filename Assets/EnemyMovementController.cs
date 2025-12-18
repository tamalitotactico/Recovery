using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyMovementController : MonoBehaviour
{
    [Header("References")]
    public EnemyAI enemyAI;
    public Rigidbody2D rb;
    public NavigationGraph2D navigationGraph;
    public Animator animator; // <--- NUEVO: Referencia al Animator

    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float jumpForce = 10f;
    public float airControl = 0.5f;
    public float groundAcceleration = 50f;
    public float groundDeceleration = 60f;
    public float maxFallSpeed = -15f;

    [Header("Ground Detection")]
    public LayerMask groundMask;
    public float groundCheckDistance = 0.1f;
    public float groundCheckWidth = 0.2f;

    [Header("Jump Settings")]
    public float jumpCooldown = 0.3f;
    public float minJumpHeight = 0.5f;
    public float jumpPeakDetection = 0.1f;

    [Header("Fall Settings")]
    public float fallCheckDistance = 1f;
    public float edgeStopDistance = 0.1f;
    public float fallCommitDelay = 0.1f;

    [Header("Animation Settings")]
    public float animationSpeedThreshold = 0.1f; // Velocidad mínima para animación de correr
    public float landingAnimationDelay = 0.1f; // Delay para animación de aterrizaje

    // State
    private bool isGrounded;
    private bool isJumping;
    private bool isFalling;
    private float lastJumpTime;
    private Vector2 jumpDirection;
    private Coroutine jumpCoroutine;
    private Coroutine fallCoroutine;
    private bool atEdge;

    // Animation tracking
    private float currentMoveDirection = 1f; // 1 = derecha, -1 = izquierda
    private bool wasMoving = false;
    private float landingTimer = 0f;
    private bool isLanding = false;

    private void Start()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();
        if (enemyAI == null)
            enemyAI = GetComponent<EnemyAI>();

        if (navigationGraph == null)
        {
            navigationGraph = FindObjectOfType<NavigationGraph2D>();
        }
    }

    private void Update()
    {
        UpdateGroundDetection();
        CheckIfAtEdge();
        UpdateAnimations(); // <--- NUEVO: Actualizar animaciones cada frame
    }

    private void FixedUpdate()
    {
        if (enemyAI == null || !enemyAI.HasPath())
            return;

        MoveTowardsTarget();
        LimitFallSpeed();
    }

    // =====================================================================
    // ANIMATION SYSTEM - INSPIRADO EN EL SCRIPT ANTIGUO
    // =====================================================================
    private void UpdateAnimations()
    {
        if (animator == null)
            return;

        // 1. Velocidad horizontal (para animaciones de correr)
        float horizontalSpeed = Mathf.Abs(rb.linearVelocity.x);
        float verticalSpeed = rb.linearVelocity.y;

        // 2. Actualizar parámetros del Animator (como el script antiguo)
        animator.SetFloat("Speed", horizontalSpeed);
        animator.SetBool("isGrounded", isGrounded);
        animator.SetBool("isJumping", isJumping);
        animator.SetBool("isFalling", isFalling && !isGrounded);

        // 3. Animación de aterrizaje (como el script antiguo)
        if (isGrounded && landingTimer <= 0f && verticalSpeed < -2f)
        {
            isLanding = true;
            landingTimer = landingAnimationDelay;
        }
        animator.SetBool("isLanding", isLanding);

        if (landingTimer > 0f)
        {
            landingTimer -= Time.deltaTime;
            if (landingTimer <= 0f)
            {
                isLanding = false;
            }
        }

        // 4. Dirección del movimiento y facing (como el script antiguo)
        bool isMoving = horizontalSpeed > animationSpeedThreshold;

        if (isMoving)
        {
            // Actualizar dirección actual del movimiento
            currentMoveDirection = Mathf.Sign(rb.linearVelocity.x);

            // Determinar si está corriendo hacia adelante o hacia atrás
            // (basado en la escala/localScale - similar al script antiguo)
            bool movingRight = currentMoveDirection > 0;
            bool facingRight = transform.localScale.x > 0;
            bool isBackwards = (movingRight != facingRight);

            animator.SetBool("isRunning", !isBackwards);
            animator.SetBool("isBackRunning", isBackwards);

            wasMoving = true;
        }
        else
        {
            // Si dejó de moverse, resetear animaciones de correr
            if (wasMoving)
            {
                animator.SetBool("isRunning", false);
                animator.SetBool("isBackRunning", false);
                wasMoving = false;
            }
        }

        // 5. Velocidad vertical para animaciones de caída (opcional)
        animator.SetFloat("VerticalSpeed", verticalSpeed);

        // 6. Estado general (para blend trees complejos)
        int movementState = GetMovementState();
        animator.SetInteger("MovementState", movementState);
    }

    private int GetMovementState()
    {
        if (isJumping)
            return 2; // Saltando
        if (isFalling && !isGrounded)
            return 3; // Cayendo
        if (!isGrounded)
            return 4; // En el aire
        if (Mathf.Abs(rb.linearVelocity.x) > animationSpeedThreshold)
            return 1; // Corriendo
        return 0; // Idle
    }

    // =====================================================================
    // MOVEMENT METHODS (modificados para animaciones)
    // =====================================================================
    private void UpdateGroundDetection()
    {
        bool wasGrounded = isGrounded;
        isGrounded = CheckGrounded();

        // Landing detection (activar animación de aterrizaje)
        if (isGrounded && !wasGrounded)
        {
            OnLanding();

            // Trigger de animación de aterrizaje
            if (animator != null && rb.linearVelocity.y < -3f)
            {
                animator.SetTrigger("Land");
                isLanding = true;
                landingTimer = landingAnimationDelay;
            }
        }

        // Cayendo detection
        if (!isGrounded && !isJumping && rb.linearVelocity.y < -0.5f)
        {
            isFalling = true;
        }
    }

    private void JumpToTarget(Vector2 targetPoint, Vector2 direction)
    {
        isJumping = true;
        lastJumpTime = Time.time;
        jumpDirection = direction.normalized;

        // Calcular fuerza del salto
        float horizontalDistance = Mathf.Abs(direction.x);
        float verticalDistance = Mathf.Max(0, direction.y);

        float horizontalForce = Mathf.Clamp(horizontalDistance * 0.5f, 2f, moveSpeed);
        float verticalForce = Mathf.Clamp(
            verticalDistance * 0.8f,
            jumpForce * 0.7f,
            jumpForce * 1.2f
        );

        Vector2 jumpVelocity = new Vector2(
            Mathf.Sign(direction.x) * horizontalForce,
            verticalForce
        );

        rb.linearVelocity = jumpVelocity;

        // Trigger de animación de salto
        if (animator != null)
        {
            animator.SetTrigger("Jump");
            animator.SetBool("isJumping", true);
        }

        // Iniciar coroutine para control de salto
        if (jumpCoroutine != null)
            StopCoroutine(jumpCoroutine);
        jumpCoroutine = StartCoroutine(JumpControlRoutine(targetPoint));
    }

    private IEnumerator JumpControlRoutine(Vector2 targetPoint)
    {
        float jumpStartTime = Time.time;
        float maxJumpDuration = 2f;

        while (Time.time - jumpStartTime < maxJumpDuration)
        {
            if (isGrounded)
            {
                isJumping = false;
                if (animator != null)
                {
                    animator.SetBool("isJumping", false);
                }
                break;
            }

            // Control horizontal durante el salto
            Vector2 toTarget = targetPoint - rb.position;
            float horizontalInput = Mathf.Sign(toTarget.x);

            if (rb.linearVelocity.y > jumpPeakDetection)
            {
                float airSpeed = moveSpeed * airControl;
                rb.linearVelocity = new Vector2(
                    Mathf.MoveTowards(
                        rb.linearVelocity.x,
                        horizontalInput * airSpeed,
                        10f * Time.deltaTime
                    ),
                    rb.linearVelocity.y
                );
            }

            yield return null;
        }

        if (isJumping)
        {
            isJumping = false;
            if (animator != null)
            {
                animator.SetBool("isJumping", false);
            }
        }
        jumpCoroutine = null;
    }

    private void StartFall(Vector2 direction)
    {
        if (isFalling || isJumping)
            return;

        Debug.Log("Starting fall from edge");
        isFalling = true;

        // Trigger de animación de caída
        if (animator != null)
        {
            animator.SetBool("isFalling", true);
        }

        if (fallCoroutine != null)
            StopCoroutine(fallCoroutine);
        fallCoroutine = StartCoroutine(FallRoutine(direction));
    }

    private IEnumerator FallRoutine(Vector2 direction)
    {
        yield return new WaitForSeconds(fallCommitDelay);

        float fallForwardForce = 2f;
        rb.linearVelocity = new Vector2(
            Mathf.Sign(direction.x) * fallForwardForce,
            rb.linearVelocity.y
        );

        yield return new WaitUntil(() => !isGrounded);

        float fallDuration = 0f;
        float maxFallDuration = 3f;

        while (!isGrounded && fallDuration < maxFallDuration)
        {
            if (enemyAI.HasPath())
            {
                Vector2 targetPoint = enemyAI.GetNextPathPoint();
                Vector2 toTarget = targetPoint - rb.position;
                float horizontalInput = Mathf.Sign(toTarget.x);

                rb.linearVelocity = new Vector2(
                    horizontalInput * moveSpeed * airControl * 0.3f,
                    rb.linearVelocity.y
                );
            }

            fallDuration += Time.deltaTime;
            yield return null;
        }

        isFalling = false;
        if (animator != null)
        {
            animator.SetBool("isFalling", false);
        }
        fallCoroutine = null;
    }

    private void OnLanding()
    {
        if (isJumping)
        {
            isJumping = false;
            if (animator != null)
            {
                animator.SetBool("isJumping", false);
                animator.SetTrigger("Land");
            }
            if (jumpCoroutine != null)
            {
                StopCoroutine(jumpCoroutine);
                jumpCoroutine = null;
            }
        }

        if (isFalling)
        {
            isFalling = false;
            if (animator != null)
            {
                animator.SetBool("isFalling", false);
                animator.SetTrigger("Land");
            }
            if (fallCoroutine != null)
            {
                StopCoroutine(fallCoroutine);
                fallCoroutine = null;
            }
        }
    }

    private void MoveHorizontally(Vector2 direction)
    {
        float targetXVelocity = Mathf.Sign(direction.x) * moveSpeed;
        float acceleration = isGrounded ? groundAcceleration : groundAcceleration * airControl;

        float newXVelocity = rb.linearVelocity.x;

        if (Mathf.Abs(direction.x) > 0.1f)
        {
            newXVelocity = Mathf.MoveTowards(
                newXVelocity,
                targetXVelocity,
                acceleration * Time.fixedDeltaTime
            );
        }
        else if (isGrounded)
        {
            newXVelocity = Mathf.MoveTowards(
                newXVelocity,
                0f,
                groundDeceleration * Time.fixedDeltaTime
            );
        }

        rb.linearVelocity = new Vector2(newXVelocity, rb.linearVelocity.y);

        // Actualizar escala/facing (como el script antiguo)
        if (Mathf.Abs(direction.x) > 0.1f)
        {
            UpdateFacing(direction.x);
        }
    }

    // =====================================================================
    // FACING SYSTEM (tomado del script antiguo)
    // =====================================================================
    private void UpdateFacing(float directionX)
    {
        if (directionX > 0)
        {
            // Mirar a la derecha
            transform.localScale = new Vector3(
                Mathf.Abs(transform.localScale.x),
                transform.localScale.y,
                transform.localScale.z
            );
        }
        else if (directionX < 0)
        {
            // Mirar a la izquierda
            transform.localScale = new Vector3(
                -Mathf.Abs(transform.localScale.x),
                transform.localScale.y,
                transform.localScale.z
            );
        }
    }

    // =====================================================================
    // REST OF THE METHODS (sin cambios importantes)
    // =====================================================================
    private bool CheckGrounded()
    {
        Vector2[] checkPoints =
        {
            rb.position,
            rb.position + Vector2.left * groundCheckWidth,
            rb.position + Vector2.right * groundCheckWidth,
        };

        foreach (Vector2 point in checkPoints)
        {
            RaycastHit2D hit = Physics2D.Raycast(
                point,
                Vector2.down,
                groundCheckDistance,
                groundMask
            );
            if (hit.collider != null)
                return true;
        }
        return false;
    }

    private void CheckIfAtEdge()
    {
        if (!isGrounded)
        {
            atEdge = false;
            return;
        }

        Vector2 targetPoint = enemyAI.GetNextPathPoint();
        Vector2 direction = targetPoint - rb.position;

        if (Mathf.Abs(direction.x) < 0.1f)
        {
            atEdge = false;
            return;
        }

        Vector2 checkDirection = direction.x > 0 ? Vector2.right : Vector2.left;

        RaycastHit2D groundAhead = Physics2D.Raycast(
            rb.position + Vector2.down * 0.1f,
            checkDirection,
            fallCheckDistance,
            groundMask
        );

        RaycastHit2D groundBelow = Physics2D.Raycast(
            rb.position + checkDirection * edgeStopDistance + Vector2.down * 0.1f,
            Vector2.down,
            fallCheckDistance * 2f,
            groundMask
        );

        atEdge = !groundAhead.collider && !groundBelow.collider;

        if (atEdge && isGrounded && !isJumping && !isFalling)
        {
            if (ShouldFall(targetPoint, direction))
            {
                StartFall(checkDirection);
            }
        }
    }

    private bool ShouldFall(Vector2 targetPoint, Vector2 direction)
    {
        bool targetIsBelow = targetPoint.y < rb.position.y - 0.5f;

        if (navigationGraph != null && enemyAI.HasPath())
        {
            Node currentNode = navigationGraph.GetClosestNode(rb.position);
            Node targetNode = navigationGraph.GetClosestNode(targetPoint);

            if (currentNode != null && targetNode != null)
            {
                foreach (var edge in currentNode.edges)
                {
                    if (edge.to == targetNode && edge.type == EdgeType.Fall)
                    {
                        return true;
                    }
                }
            }
        }

        return targetIsBelow;
    }

    private void MoveTowardsTarget()
    {
        if (isFalling)
            return;

        Vector2 targetPoint = enemyAI.GetNextPathPoint();
        Vector2 direction = targetPoint - rb.position;

        if (atEdge && !ShouldFall(targetPoint, direction))
        {
            StopAtEdge();
            return;
        }

        if (!atEdge && ShouldJump(targetPoint, direction))
        {
            JumpToTarget(targetPoint, direction);
        }
        else
        {
            MoveHorizontally(direction);
        }
    }

    private void StopAtEdge()
    {
        rb.linearVelocity = new Vector2(
            Mathf.MoveTowards(rb.linearVelocity.x, 0f, groundDeceleration * Time.fixedDeltaTime),
            rb.linearVelocity.y
        );
    }

    private bool ShouldJump(Vector2 targetPoint, Vector2 direction)
    {
        if (!isGrounded)
            return false;
        if (isJumping)
            return false;
        if (Time.time - lastJumpTime < jumpCooldown)
            return false;
        if (atEdge)
            return false;

        bool targetIsAbove = targetPoint.y > rb.position.y + minJumpHeight;

        bool hasObstacle =
            Physics2D
                .Raycast(
                    rb.position,
                    direction.normalized,
                    Mathf.Min(direction.magnitude, 1f),
                    groundMask
                )
                .collider != null;

        return targetIsAbove || hasObstacle;
    }

    private void LimitFallSpeed()
    {
        if (rb.linearVelocity.y < maxFallSpeed)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, maxFallSpeed);
        }
    }

    public bool IsGrounded()
    {
        return isGrounded;
    }

    public bool IsJumping()
    {
        return isJumping;
    }

    public bool IsFalling()
    {
        return isFalling;
    }

    private void OnDrawGizmos()
    {
        if (!Application.isPlaying)
            return;

        // Draw ground check
        Gizmos.color = isGrounded ? Color.green : Color.red;
        Vector3[] checkPoints =
        {
            transform.position,
            transform.position + Vector3.left * groundCheckWidth,
            transform.position + Vector3.right * groundCheckWidth,
        };

        foreach (Vector3 point in checkPoints)
        {
            Gizmos.DrawLine(point, point + Vector3.down * groundCheckDistance);
        }

        // Draw jump state
        if (isJumping)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, 0.4f);
        }

        // Draw velocity
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, transform.position + (Vector3)rb.linearVelocity * 0.1f);
    }
}
