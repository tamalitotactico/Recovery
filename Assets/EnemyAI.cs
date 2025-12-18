using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(EnemyStats))]
public class EnemyAI : MonoBehaviour
{
    public enum AIState
    {
        Idle,
        Patrolling,
        Chasing,
        Fleeing,
        Investigating,
        Kiting,
        AggressiveRanged,
        Repositioning,
        Evading,
        Cautious,
        Flanking, // Nuevo estado para flanquear
    }

    [Header("References")]
    public Pathfinder2D pathfinder;
    public Transform player;
    public Rigidbody2D rb;

    [Header("Difficulty Settings")]
    [Range(1, 5)]
    public int difficultyLevel = 3;
    private float difficultyMultiplier = 1f;

    [Header("AI Settings")]
    public AIState currentState = AIState.Patrolling;
    public float sightRange = 10f;
    public float fleeThreshold = 0.3f;
    public float cautionThreshold = 0.6f;
    public float investigateTime = 3f;
    public float pathUpdateInterval = 0.5f;
    public float nodeReachedDistance = 0.2f;
    public float safeDistanceToStopFleeing = 15f;

    [Header("Aggression System - CORREGIDO")]
    [Range(0f, 1f)]
    public float baseAggression = 0.7f;

    [Range(0f, 2f)]
    public float damageImpactMultiplier = 0.5f;

    [Range(0f, 1f)]
    public float minAggression = 0.2f;

    [Range(0f, 1f)]
    public float maxAggression = 1f;

    [Range(0f, 1f)]
    public float healthAggressionWeight = 0.5f;

    [Range(0f, 1f)]
    public float healthAggressionLimit = 0.8f; // NUEVO: % máximo que limita salud
    public float currentAggression = 1f;

    [Header("Dynamic Reaction Settings")]
    public float damageReactionDuration = 1.5f;
    public float maxEvadeDistance = 8f;
    public float minEvadeDistance = 3f;
    public float aggressionDecayRate = 0.3f; // Aumentado para recuperación más rápida
    public float damageMemoryDuration = 5f;
    public float threatAssessRadius = 15f;

    [Header("Ranged Combat Settings")]
    public float preferredRange = 5f;
    public float minSafeDistance = 2f;
    public float maxAggroRange = 15f;
    public float repositionCooldown = 3f;
    public float recoverHealthThreshold = 0.5f;
    public float flankingChance = 0.3f; // Probabilidad de intentar flanquear

    [Header("Wall Detection Settings")]
    public LayerMask wallLayer;
    public float wallCheckDistance = 1.5f;
    public float wallAvoidanceForce = 2f;
    public int maxWallChecks = 8;
    public float wallEscapeAngle = 45f;

    [Header("State Transition Settings")]
    public float minStateDuration = 1.5f;
    public float maxStateDuration = 8f;
    public float aggressionChangeThreshold = 0.15f;

    [Header("Patrol Settings")]
    public List<Vector2> patrolPoints = new();
    public float patrolWaitTime = 1f;
    private int currentPatrolIndex = 0;
    private float patrolTimer = 0f;

    [Header("Debug")]
    public bool showDebug = true;
    public bool showDecisionTreeDebug = true;
    public bool showWallDetection = true;

    // Private references
    private EnemyStats enemyStats;

    // Path navigation
    private List<Vector2> currentPath;
    private int currentPathIndex = 0;
    private float lastPathUpdateTime;
    private Vector2 lastTargetPosition;
    private Vector2 wallAvoidanceDirection = Vector2.zero;

    // State management
    private Vector2 lastKnownPlayerPosition;
    private float investigationEndTime;
    private bool playerInSight;
    private float lastDamageTime;
    private float lastHealthValue;
    private bool justTookDamage = false;
    private bool isRecoveringFromFlee = false;
    private GameObject lastDamageSource;
    private bool isMultipleThreats = false;
    private float fleeStartTime;
    private float highThreatDamage = 0f;
    private float lastFlankTime = 0f;
    private float flankCooldown = 4f;

    // Damage tracking
    private class DamageMemory
    {
        public float time;
        public float amount;
        public GameObject source;
        public Vector2 sourcePosition;
        public float threatLevel;
    }

    private List<DamageMemory> damageMemory = new List<DamageMemory>();
    private float damageReceivedRecently = 0f;

    // Decision Tree
    private DecisionNode decisionTreeRoot;
    private float lastRepositionTime;
    private float lastStateChangeTime;
    private float evadeEndTime;
    private Vector2 evadeDirection;

    // Decision context
    private class DecisionContext
    {
        public float healthPercent;
        public float distanceToPlayer;
        public bool playerVisible;
        public Vector2 playerPosition;
        public Vector2 enemyPosition;
        public float timeSinceLastReposition;
        public float timeInCurrentState;
        public float timeSinceLastDamage;
        public float recentDamageReceived;
        public float highThreatDamageReceived;
        public float currentAggression;
        public bool isEvading;
        public float evadeTimeRemaining;
        public bool justTookDamage;
        public GameObject lastDamageSource;
        public bool multipleThreats;
        public float averageDamagePerSecond;
        public float immediateThreatLevel;
        public float timeSinceFleeStart;
        public bool isRecoveringFromFlee;
        public bool isNearWall;
        public float timeSinceLastFlank;
    }

    private DecisionContext decisionContext = new DecisionContext();

    // Clases del árbol de decisiones
    private abstract class DecisionNode
    {
        public abstract void Evaluate(EnemyAI ai, DecisionContext context);
    }

    private class ConditionNode : DecisionNode
    {
        private Func<DecisionContext, bool> condition;
        private DecisionNode trueNode;
        private DecisionNode falseNode;
        private Action<EnemyAI, DecisionContext> trueAction;
        private Action<EnemyAI, DecisionContext> falseAction;

        public ConditionNode(
            Func<DecisionContext, bool> condition,
            Action<EnemyAI, DecisionContext> trueAction = null,
            Action<EnemyAI, DecisionContext> falseAction = null
        )
        {
            this.condition = condition;
            this.trueAction = trueAction;
            this.falseAction = falseAction;
        }

        public void SetTrueNode(DecisionNode node) => trueNode = node;

        public void SetFalseNode(DecisionNode node) => falseNode = node;

        public override void Evaluate(EnemyAI ai, DecisionContext context)
        {
            if (condition(context))
            {
                trueAction?.Invoke(ai, context);
                trueNode?.Evaluate(ai, context);
            }
            else
            {
                falseAction?.Invoke(ai, context);
                falseNode?.Evaluate(ai, context);
            }
        }
    }

    private class ActionNode : DecisionNode
    {
        private Action<EnemyAI, DecisionContext> action;

        public ActionNode(Action<EnemyAI, DecisionContext> action)
        {
            this.action = action;
        }

        public override void Evaluate(EnemyAI ai, DecisionContext context)
        {
            action?.Invoke(ai, context);
        }
    }

    private void Start()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        enemyStats = GetComponent<EnemyStats>();
        if (enemyStats == null)
        {
            Debug.LogError("EnemyAI requiere EnemyStats en el mismo GameObject!");
            enabled = false;
            return;
        }

        // Aplicar dificultad
        ApplyDifficultySettings();

        // Suscribirse al evento de daño
        enemyStats.OnDamageTaken += HandleDamageTaken;

        if (patrolPoints.Count == 0)
        {
            patrolPoints.Add(transform.position);
        }

        lastHealthValue = enemyStats.CurrentHealth;
        currentAggression = baseAggression; // Iniciar con agresión base
        BuildDecisionTree();
        lastStateChangeTime = Time.time;
        lastDamageTime = -100f;
        fleeStartTime = -100f;
        lastFlankTime = -flankCooldown;
    }

    private void ApplyDifficultySettings()
    {
        switch (difficultyLevel)
        {
            case 1: // Fácil
                difficultyMultiplier = 0.7f;
                baseAggression *= 0.6f;
                aggressionDecayRate *= 0.8f;
                damageImpactMultiplier *= 1.2f;
                flankingChance *= 0.3f;
                break;

            case 2: // Normal
                difficultyMultiplier = 0.85f;
                baseAggression *= 0.8f;
                aggressionDecayRate *= 0.9f;
                damageImpactMultiplier *= 1f;
                flankingChance *= 0.6f;
                break;

            case 3: // Difícil
                difficultyMultiplier = 1f;
                // Valores base
                break;

            case 4: // Muy difícil
                difficultyMultiplier = 1.3f;
                baseAggression *= 1.2f;
                aggressionDecayRate *= 1.2f;
                damageImpactMultiplier *= 0.8f;
                flankingChance *= 1.2f;
                sightRange *= 1.2f;
                break;

            case 5: // Injusto/Imposible
                difficultyMultiplier = 1.8f;
                baseAggression = 0.9f;
                aggressionDecayRate *= 1.5f;
                damageImpactMultiplier *= 0.5f;
                flankingChance = 0.5f;
                sightRange *= 1.5f;
                currentAggression = 0.8f; // Empieza agresivo
                break;
        }

        // Aplicar multiplicador global
        sightRange *= difficultyMultiplier;
        aggressionDecayRate *= difficultyMultiplier;
        repositionCooldown /= difficultyMultiplier;
    }

    private void OnDestroy()
    {
        if (enemyStats != null)
        {
            enemyStats.OnDamageTaken -= HandleDamageTaken;
        }
    }

    private void HandleDamageTaken(int damageAmount)
    {
        lastDamageTime = Time.time;
        justTookDamage = true;

        // Detectar fuente del daño
        if (
            player != null
            && Vector2.Distance(transform.position, player.position) < sightRange * 1.5f
        )
        {
            lastDamageSource = player.gameObject;
        }

        // Registrar en memoria de daño
        damageMemory.Add(
            new DamageMemory
            {
                time = Time.time,
                amount = damageAmount,
                source = lastDamageSource,
                sourcePosition =
                    lastDamageSource != null
                        ? (Vector2)lastDamageSource.transform.position
                        : Vector2.zero,
                threatLevel = CalculateThreatLevel(damageAmount, lastDamageSource),
            }
        );

        // Reducción de agresión PROPORCIONAL a la dificultad
        float damagePercent = (float)damageAmount / enemyStats.maxHealth;
        float aggressionReduction =
            damagePercent * damageImpactMultiplier * (1f / difficultyMultiplier);
        currentAggression = Mathf.Max(minAggression, currentAggression - aggressionReduction);

        if (showDebug && showDecisionTreeDebug)
            Debug.Log(
                $"Daño: {damageAmount} ({damagePercent:P0}), "
                    + $"Reducción: {aggressionReduction:F2}, "
                    + $"Agresión: {currentAggression:F2}, Dificultad: {difficultyLevel}"
            );
    }

    private float CalculateThreatLevel(float damageAmount, GameObject source)
    {
        float threat = 0f;

        float relativeDamage = Mathf.Clamp01(damageAmount / (enemyStats.maxHealth * 0.3f));
        threat += relativeDamage * 0.3f;

        if (source != null)
        {
            float distance = Vector2.Distance(transform.position, source.transform.position);
            float distanceThreat = 1f - Mathf.Clamp01(distance / threatAssessRadius);
            threat += distanceThreat * 0.3f;
        }

        if (source == player?.gameObject)
            threat += 0.2f;

        float recentHits = 0f;
        foreach (var memory in damageMemory)
        {
            if (Time.time - memory.time < 2f && memory.source == source)
                recentHits++;
        }
        threat += Mathf.Clamp01(recentHits / 3f) * 0.2f;

        return Mathf.Clamp01(threat);
    }

    private void Update()
    {
        if (!ValidateReferences())
            return;

        CheckForcedStateTransition();
        UpdateThreatAssessment();
        UpdateDamageTracking();
        UpdatePlayerDetection();
        UpdateWallDetection();
        UpdateDecisionContext();
        UpdateAggression();
        EvaluateDecisionTree();
        ExecuteState();
        CheckNodeReached();
    }

    private bool ValidateReferences()
    {
        if (pathfinder == null || player == null || enemyStats == null)
        {
            Debug.LogWarning("EnemyAI missing references!");
            return false;
        }
        return true;
    }

    private void UpdateThreatAssessment()
    {
        int threatCount = 0;

        Collider2D[] nearbyEntities = Physics2D.OverlapCircleAll(
            transform.position,
            threatAssessRadius,
            LayerMask.GetMask("Player")
        );

        foreach (var entity in nearbyEntities)
        {
            if (entity.gameObject != gameObject && entity.gameObject != player?.gameObject)
            {
                threatCount++;
            }
        }

        isMultipleThreats = threatCount > 0;

        decisionContext.immediateThreatLevel = 0f;
        if (playerInSight)
        {
            float distanceFactor =
                1f - Mathf.Clamp01(decisionContext.distanceToPlayer / minSafeDistance);
            decisionContext.immediateThreatLevel = Mathf.Max(
                decisionContext.immediateThreatLevel,
                distanceFactor
            );
        }

        decisionContext.immediateThreatLevel = Mathf.Min(
            1f,
            decisionContext.immediateThreatLevel
                + Mathf.Clamp01(damageReceivedRecently / (enemyStats.maxHealth * 0.5f))
        );
    }

    private void UpdateWallDetection()
    {
        bool nearWall = false;
        wallAvoidanceDirection = Vector2.zero;

        // Verificar en múltiples direcciones
        for (int i = 0; i < maxWallChecks; i++)
        {
            float angle = (360f / maxWallChecks) * i * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            RaycastHit2D hit = Physics2D.Raycast(
                transform.position,
                direction,
                wallCheckDistance,
                wallLayer
            );

            if (hit.collider != null)
            {
                nearWall = true;
                // Calcular dirección para evitar el muro
                wallAvoidanceDirection -=
                    direction.normalized * (1f - hit.distance / wallCheckDistance);
            }
        }

        decisionContext.isNearWall = nearWall;

        // Normalizar dirección de evitación
        if (wallAvoidanceDirection.magnitude > 0.1f)
        {
            wallAvoidanceDirection.Normalize();
        }
    }

    private Vector2 FindEscapeFromWall(Vector2 desiredDirection)
    {
        if (wallAvoidanceDirection.magnitude > 0.1f)
        {
            // Combinar dirección deseada con evitación de muros
            Vector2 escapeDirection = (
                desiredDirection + wallAvoidanceDirection * wallAvoidanceForce
            ).normalized;

            // Verificar que la dirección de escape esté libre
            RaycastHit2D hit = Physics2D.Raycast(
                transform.position,
                escapeDirection,
                wallCheckDistance * 2f,
                wallLayer
            );

            if (hit.collider == null)
            {
                return escapeDirection;
            }

            // Si no está libre, probar ángulos alternativos
            for (int i = 1; i <= 3; i++)
            {
                float angle = wallEscapeAngle * i * Mathf.Deg2Rad;

                // Probar ambos lados
                Vector2[] testDirections =
                {
                    new Vector2(
                        escapeDirection.x * Mathf.Cos(angle) - escapeDirection.y * Mathf.Sin(angle),
                        escapeDirection.x * Mathf.Sin(angle) + escapeDirection.y * Mathf.Cos(angle)
                    ),
                    new Vector2(
                        escapeDirection.x * Mathf.Cos(-angle)
                            - escapeDirection.y * Mathf.Sin(-angle),
                        escapeDirection.x * Mathf.Sin(-angle)
                            + escapeDirection.y * Mathf.Cos(-angle)
                    ),
                };

                foreach (Vector2 testDir in testDirections)
                {
                    hit = Physics2D.Raycast(
                        transform.position,
                        testDir,
                        wallCheckDistance * 2f,
                        wallLayer
                    );

                    if (hit.collider == null)
                    {
                        return testDir.normalized;
                    }
                }
            }
        }

        return desiredDirection;
    }

    private void UpdateDamageTracking()
    {
        float currentHealth = enemyStats.CurrentHealth;
        if (currentHealth < lastHealthValue && !justTookDamage)
        {
            HandleDamageTaken((int)(lastHealthValue - currentHealth));
        }
        lastHealthValue = currentHealth;

        damageMemory.RemoveAll(d => Time.time - d.time > damageMemoryDuration);

        damageReceivedRecently = 0f;
        highThreatDamage = 0f;

        foreach (var damage in damageMemory)
        {
            if (Time.time - damage.time < 3f)
            {
                damageReceivedRecently += damage.amount;
                if (damage.threatLevel > 0.7f)
                {
                    highThreatDamage += damage.amount;
                }
            }
        }
    }

    private void UpdatePlayerDetection()
    {
        playerInSight = CanSeePlayer();
        if (playerInSight)
        {
            lastKnownPlayerPosition = player.position;
        }
    }

    private bool CanSeePlayer()
    {
        if (player == null)
            return false;

        Vector2 direction = (Vector2)player.position - (Vector2)transform.position;
        float distance = direction.magnitude;

        if (distance > sightRange)
            return false;

        RaycastHit2D hit = Physics2D.Raycast(
            transform.position,
            direction.normalized,
            distance,
            LayerMask.GetMask("Ground", "Player", "Wall")
        );

        return hit.collider != null && hit.collider.transform == player;
    }

    private void UpdateAggression()
    {
        float timeSinceDamage = Time.time - lastDamageTime;
        float healthPercent = enemyStats.CurrentHealth / (float)enemyStats.maxHealth;

        // 1. Calcular agresión basada en salud (sin límite estricto)
        float healthBasedAggression = CalculateHealthBasedAggression(healthPercent);

        // 2. Factor de recuperación con el tiempo
        float recoveryFactor = CalculateRecoveryFactor(timeSinceDamage, healthPercent);

        // 3. Combinar factores - ¡SIN LIMITAR POR SALUD!
        float targetAggression = healthBasedAggression * recoveryFactor;

        // 4. Aplicar suavemente hacia el objetivo
        float recoverySpeed =
            aggressionDecayRate
            * Mathf.Lerp(0.3f, 1.5f, healthPercent)
            * difficultyMultiplier
            * Time.deltaTime;

        currentAggression = Mathf.Lerp(currentAggression, targetAggression, recoverySpeed);

        // 5. Asegurar límites GENERALES, no solo por salud
        currentAggression = Mathf.Clamp(currentAggression, minAggression, maxAggression);

        // 6. NUEVO: La salud influye, pero no limita estrictamente
        // Solo reducir si salud es MUY baja
        if (healthPercent < 0.3f)
        {
            float healthPenalty = 1f - (healthPercent / 0.3f);
            currentAggression *= (1f - healthPenalty * 0.5f); // Máx 50% reducción
        }
    }

    private float CalculateHealthBasedAggression(float healthPercent)
    {
        // Fórmula más generosa que permite agresión alta incluso con salud media
        float healthFactor = Mathf.Pow(healthPercent, 0.5f); // Exponente más bajo = menos penalización

        // La salud influye, pero no determina completamente
        float aggressionFromHealth = Mathf.Lerp(
            baseAggression * 0.4f, // Con salud 0%
            baseAggression * 1.2f, // Con salud 100% (puede superar baseAggression)
            healthFactor
        );

        // Aplicar peso de salud (configurable)
        float finalAggression = Mathf.Lerp(
            baseAggression, // Sin influencia de salud
            aggressionFromHealth, // Con influencia de salud
            healthAggressionWeight
        );

        // Límite máximo basado en salud (configurable)
        float maxAllowed = Mathf.Lerp(
            minAggression,
            maxAggression,
            Mathf.Clamp01(healthPercent / healthAggressionLimit)
        );

        return Mathf.Min(finalAggression, maxAllowed);
    }

    private float CalculateRecoveryFactor(float timeSinceDamage, float healthPercent)
    {
        if (timeSinceDamage < 0.5f)
        {
            // Inmediatamente después del daño: máxima penalización
            return Mathf.Lerp(0.3f, 0.5f, healthPercent);
        }
        else if (timeSinceDamage < 2f)
        {
            // Recuperación rápida (0.5-2 segundos)
            return Mathf.Lerp(0.5f, 0.8f, (timeSinceDamage - 0.5f) / 1.5f);
        }
        else if (timeSinceDamage < 5f)
        {
            // Recuperación completa (2-5 segundos)
            return Mathf.Lerp(0.8f, 1f, (timeSinceDamage - 2f) / 3f);
        }
        else
        {
            // Totalmente recuperado
            return 1f;
        }
    }

    private void UpdateDecisionContext()
    {
        decisionContext.healthPercent = enemyStats.CurrentHealth / (float)enemyStats.maxHealth;
        decisionContext.distanceToPlayer =
            player != null ? Vector2.Distance(transform.position, player.position) : float.MaxValue;
        decisionContext.playerVisible = playerInSight && CanSeePlayer();
        decisionContext.playerPosition = player != null ? (Vector2)player.position : Vector2.zero;
        decisionContext.enemyPosition = transform.position;
        decisionContext.timeSinceLastReposition = Time.time - lastRepositionTime;
        decisionContext.timeInCurrentState = Time.time - lastStateChangeTime;
        decisionContext.timeSinceLastDamage = Time.time - lastDamageTime;
        decisionContext.recentDamageReceived = damageReceivedRecently;
        decisionContext.highThreatDamageReceived = highThreatDamage;
        decisionContext.currentAggression = currentAggression;
        decisionContext.isEvading = currentState == AIState.Evading;
        decisionContext.evadeTimeRemaining = evadeEndTime - Time.time;
        decisionContext.justTookDamage = justTookDamage;
        decisionContext.lastDamageSource = lastDamageSource;
        decisionContext.multipleThreats = isMultipleThreats;
        decisionContext.timeSinceFleeStart = Time.time - fleeStartTime;
        decisionContext.isRecoveringFromFlee = isRecoveringFromFlee;
        decisionContext.isNearWall = wallAvoidanceDirection.magnitude > 0.1f;
        decisionContext.timeSinceLastFlank = Time.time - lastFlankTime;

        decisionContext.averageDamagePerSecond = 0f;
        if (damageMemory.Count > 0)
        {
            float totalRecentDamage = 0f;
            float recentTimeWindow = Mathf.Min(3f, Time.time - damageMemory[0].time);
            foreach (var dmg in damageMemory)
            {
                if (Time.time - dmg.time <= 3f)
                    totalRecentDamage += dmg.amount;
            }
            decisionContext.averageDamagePerSecond =
                recentTimeWindow > 0 ? totalRecentDamage / recentTimeWindow : 0f;
        }
    }

    private void CheckForcedStateTransition()
    {
        float timeInState = Time.time - lastStateChangeTime;

        if (timeInState > maxStateDuration)
        {
            ForceStateTransition();
            return; // ¡IMPORTANTE! Retornar después de forzar
        }

        if (timeInState > minStateDuration * 2f)
        {
            // Solo reconsiderar si la agresión cambió significativamente
            ConsiderStateChange();
        }
    }

    private void ConsiderStateChange()
    {
        float idealValue = GetIdealAggressionForState(currentState);
        float margin = 0.2f; // Margen del 20%

        if (currentAggression < idealValue - margin || currentAggression > idealValue + margin)
        {
            if (UnityEngine.Random.value < 0.3f)
            {
                EvaluateDecisionTree();
            }
        }
    }

    private float GetIdealAggressionForState(AIState state)
    {
        return state switch
        {
            AIState.Fleeing => 0.1f,
            AIState.Cautious => 0.35f, // Aumentado de 0.3f
            AIState.Evading => 0.45f, // Aumentado de 0.4f
            AIState.Kiting => 0.6f, // Aumentado de 0.55f
            AIState.Chasing => 0.75f, // Aumentado de 0.7f
            AIState.AggressiveRanged => 0.85f,
            AIState.Flanking => 0.9f,
            _ => 0.5f,
        };
    }

    private void ForceStateTransition()
    {
        switch (currentState)
        {
            case AIState.Kiting:
                if (currentAggression > 0.7f && Time.time - lastFlankTime > flankCooldown)
                {
                    currentState = AIState.Flanking;
                    lastFlankTime = Time.time;
                }
                else if (currentAggression > 0.6f)
                {
                    currentState = AIState.AggressiveRanged;
                }
                else
                {
                    currentState = AIState.Repositioning;
                }
                break;

            case AIState.AggressiveRanged:
                if (
                    UnityEngine.Random.value < flankingChance
                    && Time.time - lastFlankTime > flankCooldown
                )
                {
                    currentState = AIState.Flanking;
                    lastFlankTime = Time.time;
                }
                else
                {
                    currentState = AIState.Repositioning;
                }
                break;

            case AIState.Cautious:
                currentState = currentAggression > 0.45f ? AIState.Kiting : AIState.Investigating;
                break;

            case AIState.Chasing:
                currentState = AIState.Kiting;
                break;

            case AIState.Flanking:
                currentState = AIState.AggressiveRanged;
                break;

            default:
                currentState = AIState.Kiting;
                break;
        }

        lastStateChangeTime = Time.time;
        if (showDecisionTreeDebug)
            Debug.Log($"Transición forzada -> {currentState}");
    }

    private void BuildDecisionTree()
    {
        // ========== ÁRBOL DE DECISIONES MEJORADO ==========

        // 1. ¿Amenaza MUY ALTA? (daño masivo reciente + múltiples amenazas)
        var extremeThreatNode = new ConditionNode(
            condition: (ctx) =>
                ctx.highThreatDamageReceived > enemyStats.maxHealth * 0.4f && ctx.multipleThreats,
            trueAction: (ai, ctx) =>
            {
                ai.currentState = AIState.Fleeing;
                ai.currentAggression = 0.05f;
                ai.fleeStartTime = Time.time;
                if (ai.showDecisionTreeDebug)
                    Debug.Log("AMENAZA EXTREMA -> Fleeing INMEDIATO");
            }
        );

        // 2. ¿Acaba de recibir daño? (reacción inmediata)
        var justDamagedNode = new ConditionNode(
            condition: (ctx) => ctx.justTookDamage && ctx.timeSinceLastDamage < 0.5f,
            trueAction: (ai, ctx) =>
            {
                float reactionSeverity = Mathf.Clamp01(
                    ctx.recentDamageReceived / (ai.enemyStats.maxHealth * 0.2f)
                );

                if (reactionSeverity > 0.6f)
                {
                    ai.currentState = AIState.Evading;
                    ai.evadeEndTime = Time.time + ai.damageReactionDuration * reactionSeverity;
                    ai.evadeDirection = CalculateEvadeDirection(ctx);
                    ai.justTookDamage = false;
                }
                else if (reactionSeverity > 0.3f)
                {
                    ai.currentState = AIState.Cautious;
                    ai.justTookDamage = false;
                }
                else
                {
                    ai.justTookDamage = false;
                }

                ai.currentAggression = Mathf.Max(
                    ai.minAggression,
                    ai.currentAggression - reactionSeverity * 0.2f
                );
            }
        );

        // 3. ¿Está actualmente evadiendo?
        var isEvadingNode = new ConditionNode(
            condition: (ctx) => ctx.isEvading && ctx.evadeTimeRemaining > 0,
            trueAction: (ai, ctx) =>
            {
                ai.currentState = AIState.Evading;
            }
        );

        // 4. ¿Salud CRÍTICA? (menos del 30%)
        var healthCriticalNode = new ConditionNode(
            condition: (ctx) => ctx.healthPercent <= fleeThreshold,
            trueAction: (ai, ctx) =>
            {
                if (
                    ctx.distanceToPlayer < ai.minSafeDistance * 1.5f
                    || ctx.immediateThreatLevel > 0.6f
                )
                {
                    ai.currentState = AIState.Fleeing;
                    ai.currentAggression = 0.1f;
                    ai.fleeStartTime = Time.time;
                }
                else
                {
                    ai.currentState = AIState.Cautious;
                    ai.currentAggression = 0.25f;
                }
            }
        );

        // 5. ¿Está huyendo actualmente?
        var isFleeingNode = new ConditionNode(
            condition: (ctx) =>
                ctx.isRecoveringFromFlee
                || (ctx.timeSinceFleeStart > 3f && ctx.healthPercent > recoverHealthThreshold),
            trueAction: (ai, ctx) =>
            {
                float safeDistance = ai.isMultipleThreats ? 25f : ai.safeDistanceToStopFleeing;
                if (ctx.distanceToPlayer > safeDistance || ctx.healthPercent > 0.5f)
                {
                    ai.currentState = AIState.Cautious;
                    ai.isRecoveringFromFlee = false;
                    ai.currentAggression = 0.35f;
                }
            }
        );

        // 6. ¿Salud BAJA? (30-60%)
        var healthLowNode = new ConditionNode(
            condition: (ctx) =>
                ctx.healthPercent <= cautionThreshold && ctx.healthPercent > fleeThreshold,
            trueAction: (ai, ctx) =>
            {
                if (ctx.distanceToPlayer < ai.minSafeDistance * 1.3f)
                {
                    ai.currentState = AIState.Kiting;
                }
                else if (ctx.recentDamageReceived > ai.enemyStats.maxHealth * 0.04f)
                {
                    ai.currentState = AIState.Cautious;
                }
                else
                {
                    ai.currentState = AIState.Kiting;
                }

                ai.currentAggression = Mathf.Lerp(
                    0.35f,
                    0.65f,
                    (ctx.healthPercent - ai.fleeThreshold)
                        / (ai.cautionThreshold - ai.fleeThreshold)
                );
            }
        );

        // 7. ¿Player visible?
        var playerVisibleNode = new ConditionNode(
            condition: (ctx) => ctx.playerVisible,
            trueAction: null,
            falseAction: (ai, ctx) =>
            {
                if (
                    ai.currentState == AIState.Chasing
                    || ai.currentState == AIState.AggressiveRanged
                    || ai.currentState == AIState.Kiting
                    || ai.currentState == AIState.Cautious
                    || ai.currentState == AIState.Evading
                    || ai.currentState == AIState.Flanking
                )
                {
                    ai.currentState = AIState.Investigating;
                    ai.investigationEndTime = Time.time + ai.investigateTime;
                }
                else
                {
                    ai.currentState = AIState.Patrolling;
                }
            }
        );

        // SUBÁRBOL DE COMBATE (salud > 60% y player visible)
        var combatSubtree = BuildCombatSubtree();
        playerVisibleNode.SetTrueNode(combatSubtree);

        // Conectar jerarquía
        healthLowNode.SetFalseNode(playerVisibleNode);
        isFleeingNode.SetFalseNode(healthLowNode);
        healthCriticalNode.SetFalseNode(isFleeingNode);
        isEvadingNode.SetFalseNode(healthCriticalNode);
        justDamagedNode.SetFalseNode(isEvadingNode);
        extremeThreatNode.SetFalseNode(justDamagedNode);

        decisionTreeRoot = extremeThreatNode;
    }

    private DecisionNode BuildCombatSubtree()
    {
        // 1. ¿Necesita reposicionarse?
        var repositionNode = new ConditionNode(
            condition: (ctx) =>
                ctx.timeSinceLastReposition > repositionCooldown
                && ctx.timeInCurrentState > 2f
                && ctx.currentAggression > 0.5f,
            trueAction: (ai, ctx) =>
            {
                ai.currentState = AIState.Repositioning;
                ai.lastRepositionTime = Time.time;
            }
        );

        // 2. ¿Está demasiado cerca?
        var tooCloseNode = new ConditionNode(
            condition: (ctx) => ctx.distanceToPlayer < minSafeDistance,
            trueAction: (ai, ctx) =>
            {
                ai.currentState = AIState.Kiting;
            }
        );

        // 3. ¿Puede flanquear?
        var flankNode = new ConditionNode(
            condition: (ctx) =>
                ctx.timeSinceLastFlank > flankCooldown
                && ctx.currentAggression > 0.7f
                && UnityEngine.Random.value < flankingChance * difficultyMultiplier,
            trueAction: (ai, ctx) =>
            {
                ai.currentState = AIState.Flanking;
                ai.lastFlankTime = Time.time;
            }
        );

        // 4. DECISIÓN PRINCIPAL BASADA EN AGRESIÓN
        var combatDecisionNode = new ConditionNode(
            condition: (ctx) => true,
            trueAction: (ai, ctx) =>
            {
                // DECISIÓN BASADA DIRECTAMENTE EN AGRESIÓN
                if (ctx.currentAggression > 0.8f) // Muy alta agresión
                {
                    if (UnityEngine.Random.value > 0.3f)
                    {
                        ai.currentState = AIState.AggressiveRanged;
                    }
                    else
                    {
                        ai.currentState = AIState.Chasing;
                    }
                }
                else if (ctx.currentAggression > 0.65f) // Alta agresión
                {
                    float randomChoice = UnityEngine.Random.value;
                    if (randomChoice > 0.6f)
                    {
                        ai.currentState = AIState.AggressiveRanged;
                    }
                    else if (randomChoice > 0.3f)
                    {
                        ai.currentState = AIState.Chasing;
                    }
                    else
                    {
                        ai.currentState = AIState.Kiting;
                    }
                }
                else if (ctx.currentAggression > 0.5f) // Agresión media
                {
                    ai.currentState = AIState.Kiting;
                }
                else if (ctx.currentAggression > 0.35f) // Agresión baja
                {
                    ai.currentState = AIState.Cautious;
                }
                else // Agresión muy baja
                {
                    ai.currentState = AIState.Cautious;
                }

                if (ai.showDecisionTreeDebug)
                    Debug.Log($"Agresión: {ctx.currentAggression:F2} -> {ai.currentState}");
            }
        );

        // Conectar jerarquía
        flankNode.SetFalseNode(combatDecisionNode);
        tooCloseNode.SetFalseNode(flankNode);
        repositionNode.SetFalseNode(tooCloseNode);

        return repositionNode;
    }

    private Vector2 CalculateEvadeDirection(DecisionContext ctx)
    {
        Vector2 awayFromThreat = Vector2.zero;

        if (ctx.lastDamageSource != null)
        {
            awayFromThreat = (
                ctx.enemyPosition - (Vector2)ctx.lastDamageSource.transform.position
            ).normalized;
        }
        else if (ctx.playerVisible)
        {
            awayFromThreat = (ctx.enemyPosition - ctx.playerPosition).normalized;
        }
        else
        {
            awayFromThreat = new Vector2(
                UnityEngine.Random.Range(-1f, 1f),
                UnityEngine.Random.Range(-1f, 1f)
            ).normalized;
        }

        // Aplicar evitación de muros
        awayFromThreat = FindEscapeFromWall(awayFromThreat);

        float lateralAngle = UnityEngine.Random.Range(-45f, 45f) * Mathf.Deg2Rad;
        Vector2 lateralDir = new Vector2(
            awayFromThreat.x * Mathf.Cos(lateralAngle) - awayFromThreat.y * Mathf.Sin(lateralAngle),
            awayFromThreat.x * Mathf.Sin(lateralAngle) + awayFromThreat.y * Mathf.Cos(lateralAngle)
        );

        return lateralDir.normalized;
    }

    private void EvaluateDecisionTree()
    {
        if (decisionTreeRoot != null)
        {
            AIState previousState = currentState;

            decisionTreeRoot.Evaluate(this, decisionContext);

            if (previousState != currentState)
            {
                lastStateChangeTime = Time.time;
                if (showDebug && showDecisionTreeDebug)
                    Debug.Log($"Estado cambiado: {previousState} -> {currentState}");
            }
        }
    }

    private void ExecuteState()
    {
        switch (currentState)
        {
            case AIState.Idle:
                break;

            case AIState.Patrolling:
                PatrolBehavior();
                break;

            case AIState.Chasing:
                ChaseBehavior();
                break;

            case AIState.Fleeing:
                FleeBehavior();
                break;

            case AIState.Investigating:
                SetTarget(lastKnownPlayerPosition);
                break;

            case AIState.Kiting:
                KitingBehavior();
                break;

            case AIState.AggressiveRanged:
                AggressiveRangedBehavior();
                break;

            case AIState.Repositioning:
                RepositioningBehavior();
                break;

            case AIState.Evading:
                EvadingBehavior();
                break;

            case AIState.Cautious:
                CautiousBehavior();
                break;

            case AIState.Flanking:
                FlankingBehavior();
                break;
        }
    }

    private void PatrolBehavior()
    {
        if (patrolPoints.Count == 0)
            return;

        Vector2 targetPoint = patrolPoints[currentPatrolIndex];
        float distance = Vector2.Distance(transform.position, targetPoint);

        if (distance < nodeReachedDistance)
        {
            patrolTimer += Time.deltaTime;
            if (patrolTimer >= patrolWaitTime)
            {
                currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Count;
                patrolTimer = 0f;
                SetTarget(patrolPoints[currentPatrolIndex]);
            }
        }
        else
        {
            SetTarget(targetPoint);
        }
    }

    private void ChaseBehavior()
    {
        if (player == null)
            return;

        // Con alta agresión, busca acercarse más
        float aggressionFactor = Mathf.Clamp01((currentAggression - 0.6f) / 0.4f);
        float desiredDistance = Mathf.Lerp(
            preferredRange + 1f,
            minSafeDistance * 1.5f,
            aggressionFactor
        );

        Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;
        float currentDistance = toPlayer.magnitude;

        if (currentDistance > desiredDistance)
        {
            // Perseguir con posibilidad de flanqueo
            if (UnityEngine.Random.value < 0.3f * difficultyMultiplier)
            {
                Vector2 flankPosition =
                    (Vector2)player.position + new Vector2(-toPlayer.y, toPlayer.x).normalized * 2f;
                SetTarget(flankPosition);
            }
            else
            {
                SetTarget(player.position);
            }
        }
        else
        {
            // Movimiento de flanqueo agresivo
            float flankIntensity = aggressionFactor * 2f;
            Vector2 lateral =
                new Vector2(-toPlayer.y, toPlayer.x).normalized
                * Mathf.Sin(Time.time * 2f * flankIntensity)
                * 3f;
            SetTarget((Vector2)transform.position + lateral);
        }
    }

    private void FleeBehavior()
    {
        if (player == null)
            return;

        Vector2 fleeDirection;

        if (lastDamageSource != null && lastDamageSource != player.gameObject)
        {
            fleeDirection = (
                (Vector2)transform.position - (Vector2)lastDamageSource.transform.position
            ).normalized;
        }
        else
        {
            fleeDirection = ((Vector2)transform.position - (Vector2)player.position).normalized;
        }

        // APLICAR DETECCIÓN DE MUROS EN LA HUIDA
        fleeDirection = FindEscapeFromWall(fleeDirection);

        // Añadir aleatoriedad para evitar quedar atrapado
        float randomAngle = UnityEngine.Random.Range(-60f, 60f) * Mathf.Deg2Rad;
        Vector2 randomDir = new Vector2(
            fleeDirection.x * Mathf.Cos(randomAngle) - fleeDirection.y * Mathf.Sin(randomAngle),
            fleeDirection.x * Mathf.Sin(randomAngle) + fleeDirection.y * Mathf.Cos(randomAngle)
        );

        // Verificar si hay muro en la dirección aleatoria
        RaycastHit2D hit = Physics2D.Raycast(
            transform.position,
            randomDir,
            wallCheckDistance * 3f,
            wallLayer
        );

        if (hit.collider != null)
        {
            // Buscar dirección alternativa
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f * Mathf.Deg2Rad;
                Vector2 testDir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

                hit = Physics2D.Raycast(
                    transform.position,
                    testDir,
                    wallCheckDistance * 3f,
                    wallLayer
                );

                if (hit.collider == null)
                {
                    randomDir = testDir;
                    break;
                }
            }
        }

        Vector2 fleeTarget = (Vector2)transform.position + randomDir * 20f;
        SetTarget(fleeTarget);

        // Verificar si puede dejar de huir
        float safeDistance = isMultipleThreats ? 30f : safeDistanceToStopFleeing;
        float distanceToThreat =
            lastDamageSource != null
                ? Vector2.Distance(transform.position, lastDamageSource.transform.position)
                : Vector2.Distance(transform.position, player.position);

        float healthPercent = enemyStats.CurrentHealth / (float)enemyStats.maxHealth;

        if (distanceToThreat > safeDistance || healthPercent > recoverHealthThreshold)
        {
            isRecoveringFromFlee = true;
        }
    }

    private void KitingBehavior()
    {
        if (player == null)
            return;

        Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;
        float currentDistance = toPlayer.magnitude;

        // Distancia objetivo basada en agresión
        float minKitingDistance = preferredRange - 1f;
        float maxKitingDistance = preferredRange + 2f;
        float targetDistance = Mathf.Lerp(maxKitingDistance, minKitingDistance, currentAggression);

        if (currentDistance < targetDistance - 0.5f)
        {
            Vector2 awayDirection = -toPlayer.normalized;
            // Aplicar evitación de muros
            awayDirection = FindEscapeFromWall(awayDirection);
            Vector2 kiteTarget = (Vector2)transform.position + awayDirection * 3f;
            SetTarget(kiteTarget);
        }
        else if (currentDistance > targetDistance + 0.5f)
        {
            SetTarget(player.position);
        }
        else
        {
            // Movimiento lateral con variación según agresión
            float lateralIntensity = Mathf.Lerp(0.8f, 1.5f, currentAggression);
            Vector2 lateral =
                new Vector2(-toPlayer.y, toPlayer.x).normalized
                * Mathf.Sin(Time.time * 2f * lateralIntensity)
                * 1.5f;
            SetTarget((Vector2)transform.position + lateral);
        }
    }

    private void AggressiveRangedBehavior()
    {
        if (player == null)
            return;

        Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;
        float currentDistance = toPlayer.magnitude;

        // Con alta agresión, busca posición más cercana
        float aggressionRange = Mathf.Lerp(
            preferredRange,
            preferredRange * 0.7f,
            Mathf.Clamp01((currentAggression - 0.7f) / 0.3f)
        );

        // Buscar posición de ataque óptima
        float angleOffset = Mathf.Sin(Time.time * 1.5f) * 60f * Mathf.Deg2Rad;
        Vector2 attackPosition =
            (Vector2)player.position
            + new Vector2(Mathf.Cos(angleOffset), Mathf.Sin(angleOffset)) * aggressionRange;

        // Aplicar evitación de muros
        Vector2 toAttackPosition = attackPosition - (Vector2)transform.position;
        toAttackPosition = FindEscapeFromWall(toAttackPosition);
        attackPosition = (Vector2)transform.position + toAttackPosition.normalized * 3f;

        SetTarget(attackPosition);

        // Ocasionalmente intentar flanquear
        if (
            Time.time - lastStateChangeTime > 2f
            && UnityEngine.Random.value < flankingChance * difficultyMultiplier
        )
        {
            currentState = AIState.Flanking;
            lastFlankTime = Time.time;
        }
    }

    private void FlankingBehavior()
    {
        if (player == null)
            return;

        Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;

        // Buscar posición de flanqueo (perpendicular al jugador)
        Vector2 flankDirection = new Vector2(-toPlayer.y, toPlayer.x).normalized;

        // Decidir lado del flanqueo basado en la posición actual
        float side = Mathf.Sign(Vector2.Dot(flankDirection, transform.right));
        flankDirection *= side;

        // Aplicar evitación de muros
        flankDirection = FindEscapeFromWall(flankDirection);

        Vector2 flankPosition = (Vector2)player.position + flankDirection * (preferredRange * 0.8f);
        SetTarget(flankPosition);

        // Volver a comportamiento normal después de un tiempo
        if (Time.time - lastFlankTime > 2f)
        {
            currentState = currentAggression > 0.7f ? AIState.AggressiveRanged : AIState.Kiting;
        }
    }

    private void RepositioningBehavior()
    {
        if (player == null)
            return;

        Vector2 playerPos = player.position;
        float bestScore = -1f;
        Vector2 bestPosition = playerPos + Vector2.right * preferredRange;

        // Evaluar múltiples posiciones
        for (int i = 0; i < 12; i++)
        {
            float angle = i * 30f * Mathf.Deg2Rad;
            Vector2 testPos =
                playerPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * preferredRange;

            float score = EvaluatePositionScore(testPos);
            if (score > bestScore)
            {
                bestScore = score;
                bestPosition = testPos;
            }
        }

        // Aplicar evitación de muros
        Vector2 toBestPosition = bestPosition - (Vector2)transform.position;
        toBestPosition = FindEscapeFromWall(toBestPosition);
        bestPosition = (Vector2)transform.position + toBestPosition.normalized * 2f;

        SetTarget(bestPosition);

        if (Vector2.Distance(transform.position, bestPosition) < 1f)
        {
            currentState = currentAggression > 0.7f ? AIState.AggressiveRanged : AIState.Kiting;
        }
    }

    private void EvadingBehavior()
    {
        if (Time.time > evadeEndTime)
        {
            currentState = decisionContext.healthPercent > 0.6f ? AIState.Kiting : AIState.Cautious;
            return;
        }

        float evadeTimeLeft = evadeEndTime - Time.time;
        float evadeStrength = Mathf.Lerp(0.5f, 1.5f, evadeTimeLeft / damageReactionDuration);

        // Aplicar evitación de muros durante la evasión
        evadeDirection = FindEscapeFromWall(evadeDirection);

        Vector2 evadeTarget = (Vector2)transform.position + evadeDirection * evadeStrength * 8f;
        SetTarget(evadeTarget);
    }

    private void CautiousBehavior()
    {
        if (player == null)
            return;

        Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;
        float currentDistance = toPlayer.magnitude;

        // Mantener mayor distancia según agresión
        float safeDistanceMultiplier = Mathf.Lerp(
            2f,
            1.3f,
            (currentAggression - minAggression) / (0.35f - minAggression)
        );
        float safeDistance = preferredRange * safeDistanceMultiplier;

        if (currentDistance < safeDistance)
        {
            Vector2 retreatDir = -toPlayer.normalized;
            // Aplicar evitación de muros
            retreatDir = FindEscapeFromWall(retreatDir);
            Vector2 cautiousTarget = (Vector2)transform.position + retreatDir * 4f;
            SetTarget(cautiousTarget);
        }
        else
        {
            // Movimiento lateral mínimo
            Vector2 lateral =
                new Vector2(-toPlayer.y, toPlayer.x).normalized
                * Mathf.Sin(Time.time * 0.8f)
                * 0.8f;
            SetTarget((Vector2)transform.position + lateral);
        }

        if (
            Time.time - lastDamageTime > 4f
            && decisionContext.healthPercent > 0.5f
            && !isMultipleThreats
        )
        {
            currentState = AIState.Kiting;
        }
    }

    private float EvaluatePositionScore(Vector2 position)
    {
        if (player == null)
            return 0f;

        float score = 0f;

        float distanceToPlayer = Vector2.Distance(position, player.position);
        float distanceScore = 1f - Mathf.Abs(distanceToPlayer - preferredRange) / preferredRange;
        score += distanceScore * 0.4f;

        if (HasLineOfSight(position))
            score += 0.3f;

        // Penalizar posiciones cerca de muros
        RaycastHit2D hit = Physics2D.Raycast(position, Vector2.right, 1f, wallLayer);
        if (hit.collider != null)
            score -= 0.2f;

        float moveDistance = Vector2.Distance(transform.position, position);
        score += (1f - Mathf.Clamp01(moveDistance / 8f)) * 0.1f;

        // Bonus por cobertura
        RaycastHit2D[] coverHits = Physics2D.RaycastAll(
            position,
            (Vector2)player.position - position,
            distanceToPlayer,
            wallLayer
        );

        if (coverHits.Length > 0)
            score += 0.1f;

        return Mathf.Clamp01(score);
    }

    private bool HasLineOfSight(Vector2 position)
    {
        if (player == null)
            return false;

        Vector2 direction = (Vector2)player.position - position;
        RaycastHit2D hit = Physics2D.Raycast(
            position,
            direction.normalized,
            direction.magnitude,
            LayerMask.GetMask("Ground", "Wall")
        );
        return hit.collider == null;
    }

    private void SetTarget(Vector2 targetPosition)
    {
        if (pathfinder == null)
            return;

        // Ajustar intervalo según dificultad
        float adjustedInterval = pathUpdateInterval / difficultyMultiplier;

        bool shouldRecalculate =
            currentPath == null
            || currentPath.Count == 0
            || Vector2.Distance(targetPosition, lastTargetPosition) > 0.5f
            || Time.time - lastPathUpdateTime > adjustedInterval;

        if (!shouldRecalculate)
            return;

        lastTargetPosition = targetPosition;
        lastPathUpdateTime = Time.time;

        currentPath = pathfinder.FindPath(transform.position, targetPosition);
        if (currentPath != null && currentPath.Count > 0)
        {
            pathfinder.SetLastPath(currentPath);
            currentPathIndex = 0;
        }
        else
        {
            if (showDebug)
                Debug.LogWarning("No path found to target");
            currentPath = null;
        }
    }

    private void CheckNodeReached()
    {
        if (currentPath == null || currentPath.Count == 0)
            return;
        if (currentPathIndex >= currentPath.Count)
            return;

        Vector2 currentTarget = currentPath[currentPathIndex];
        float distance = Vector2.Distance(transform.position, currentTarget);

        if (distance < nodeReachedDistance)
        {
            currentPathIndex++;
            if (currentPathIndex >= currentPath.Count)
            {
                currentPath = null;
                currentPathIndex = 0;
            }
        }
    }

    public Vector2 GetNextPathPoint()
    {
        if (currentPath == null || currentPath.Count == 0)
            return transform.position;
        if (currentPathIndex >= currentPath.Count)
            return currentPath[^1];
        return currentPath[currentPathIndex];
    }

    public bool HasPath()
    {
        return currentPath != null && currentPath.Count > 0 && currentPathIndex < currentPath.Count;
    }

    private void OnDrawGizmos()
    {
        if (!showDebug || !Application.isPlaying)
            return;

        // Draw current state
        Gizmos.color = currentState switch
        {
            AIState.Chasing => Color.red,
            AIState.Fleeing => Color.blue,
            AIState.Investigating => Color.yellow,
            AIState.Patrolling => Color.green,
            AIState.Kiting => new Color(1, 0.5f, 0),
            AIState.AggressiveRanged => Color.magenta,
            AIState.Repositioning => Color.cyan,
            AIState.Evading => new Color(1, 0, 1),
            AIState.Cautious => new Color(0.5f, 0.5f, 1),
            AIState.Flanking => new Color(1, 0.3f, 0.7f),
            _ => Color.gray,
        };
        Gizmos.DrawWireSphere(transform.position, 0.5f);

        // Draw combat ranges
        Gizmos.color = new Color(0, 1, 0, 0.1f);
        Gizmos.DrawWireSphere(transform.position, preferredRange);

        Gizmos.color = new Color(1, 0, 0, 0.1f);
        Gizmos.DrawWireSphere(transform.position, minSafeDistance);

        // Draw aggression level
        Gizmos.color = Color.Lerp(Color.red, Color.green, currentAggression);
        Gizmos.DrawRay(transform.position, Vector2.up * currentAggression * 2f);

        // Draw difficulty indicator
        Gizmos.color = difficultyLevel switch
        {
            1 => Color.green,
            2 => Color.yellow,
            3 => new Color(1, 0.5f, 0),
            4 => Color.red,
            5 => new Color(0.5f, 0, 0.5f),
            _ => Color.white,
        };
        Gizmos.DrawRay(transform.position + Vector3.right * 0.3f, Vector2.up * 0.5f);

        // Draw wall detection
        if (showWallDetection && wallAvoidanceDirection.magnitude > 0.1f)
        {
            Gizmos.color = new Color(1, 0, 0, 0.5f);
            Gizmos.DrawRay(transform.position, wallAvoidanceDirection * 2f);
        }

        // Draw threat assessment
        Gizmos.color = new Color(1, 0.5f, 0, 0.1f);
        Gizmos.DrawWireSphere(transform.position, threatAssessRadius);

        if (isMultipleThreats)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, 0.7f);
        }

        // Draw last damage source
        if (lastDamageSource != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(transform.position, lastDamageSource.transform.position);
            Gizmos.DrawWireSphere(lastDamageSource.transform.position, 0.3f);
        }

        // Draw sight range
        Gizmos.color = playerInSight ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position, sightRange);

        // Draw wall check rays
        if (showWallDetection)
        {
            Gizmos.color = new Color(0, 0.5f, 1, 0.3f);
            for (int i = 0; i < maxWallChecks; i++)
            {
                float angle = (360f / maxWallChecks) * i * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Gizmos.DrawRay(transform.position, direction * wallCheckDistance);
            }
        }
    }
}
