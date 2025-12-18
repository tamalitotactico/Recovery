using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// -----------------------------------------------------------------------------
// Node/Edge Enums & Types (public, file-level)
// -----------------------------------------------------------------------------
public enum NodeType
{
    Ground,
    JumpStart,
    FallEdge,
    FallLanding,
}

public enum EdgeType
{
    Walk,
    Jump,
    Fall,
}

[System.Serializable]
public class Node
{
    public Vector2 position;
    public bool walkable;
    public bool isFallNode;
    public NodeType nodeType = NodeType.Ground;

    public readonly List<Edge> edges = new();
    public readonly List<Edge> incomingEdges = new();

    // grid coords for quick lookup (set during generation)
    public int gx = -1;
    public int gy = -1;
}

[System.Serializable]
public class Edge
{
    public Node from;
    public Node to;
    public EdgeType type;

    public Edge(Node f, Node t, EdgeType tp)
    {
        from = f;
        to = t;
        type = tp;
    }
}

// Punto virtual donde realmente comienza la caída
[System.Serializable]
public class VirtualFallPoint
{
    public Vector2 fallStartPosition; // En el AIRE (no walkable)
    public Node fromEdgeNode; // Nodo walkable en el borde de la plataforma
    public Node toLandingNode; // Nodo de aterrizaje walkable
    public int direction; // -1 izquierda, 1 derecha
}

// -----------------------------------------------------------------------------
// NavigationGraph2D
// -----------------------------------------------------------------------------
[ExecuteAlways]
public class NavigationGraph2D : MonoBehaviour
{
    [Header("Grid Setup")]
    public Vector2 gridOrigin = Vector2.zero;
    public Vector2Int gridSize = new Vector2Int(40, 20);
    public float cellSize = 0.5f;
    public LayerMask groundMask;

    [Header("Detection Settings")]
    public float groundCheckDistance = 0.2f;

    [Range(0.1f, 1f)]
    public float overlapFactor = 0.8f;

    [Header("Jump Settings")]
    public float maxJumpHeight = 2.0f;
    public float maxJumpDistance = 3.0f;

    [Range(0.1f, 2f)]
    public float jumpCostMultiplier = 1.5f;

    [Header("Fall Settings")]
    public float fallStartOffset = 0.1f; // Cuánto salir del borde para comenzar a caer
    public float fallStartHeight = 0.05f; // Altura sobre el suelo para comenzar a caer

    [Range(0.1f, 1f)]
    public float fallCostMultiplier = 0.8f;

    [System.Flags]
    public enum GizmoFlags
    {
        None = 0,
        Grid = 1,
        Nodes = 2,
        Edges = 4,
        VirtualPoints = 8,
        All = Grid | Nodes | Edges | VirtualPoints,
    }

    public GizmoFlags gizmoFlags = GizmoFlags.All;
    public bool drawRaycasts = false;

    [Header("Gizmo Colors")]
    public Color groundColor = new Color(0.2f, 0.8f, 0.2f, 0.8f);
    public Color blockedColor = new Color(0.2f, 0.2f, 0.2f, 0.15f);
    public Color walkEdgeColor = Color.white;
    public Color jumpEdgeColor = Color.yellow;
    public Color fallEdgeColor = Color.red;
    public Color fallEdgeNodeColor = new Color(1f, 0.5f, 0f, 0.9f);
    public Color fallLandingColor = Color.cyan;
    public Color virtualFallPointColor = new Color(1f, 0f, 1f, 0.8f);
    public float nodeDrawRadius = 0.06f;

    // Runtime flag to track if graph is generated
    public bool isGraphGenerated = false;

    // internal structures
    public List<Node> nodes = new();
    public List<VirtualFallPoint> virtualFallPoints = new();
    private Node[,] grid;
    private int gx,
        gy;

    // -----------------------
    // Unity lifecycle
    // -----------------------
    private void OnEnable()
    {
        GenerateGraphIfNeeded();
    }

    private void OnValidate()
    {
        // Only regenerate in editor, not at runtime
#if UNITY_EDITOR
        if (!Application.isPlaying && isGraphGenerated)
        {
            SceneView.RepaintAll();
        }
#endif
    }

    private void Start()
    {
        if (!isGraphGenerated || grid == null)
        {
            Debug.Log("NavigationGraph2D: Generating graph at runtime start");
            GenerateGraph();
        }
    }

    private void GenerateGraphIfNeeded()
    {
        if (isGraphGenerated && grid != null && nodes.Count > 0)
            return;

        GenerateGraph();
    }

    // -----------------------
    // Public API
    // -----------------------
    public void GenerateGraph()
    {
        Debug.Log(
            $"NavigationGraph2D: Generating graph at {gridOrigin}, size {gridSize}, cellSize {cellSize}"
        );

        if (cellSize <= 0f)
        {
            Debug.LogError("Cell size must be greater than 0!");
            cellSize = 0.1f;
        }

        gx = Mathf.Max(1, gridSize.x);
        gy = Mathf.Max(1, gridSize.y);

        grid = new Node[gx, gy];
        nodes.Clear();
        virtualFallPoints.Clear();

        CreateGridNodes();
        ConnectWalkEdges();
        CreateFallEdges();
        CreateJumpEdges();
        ClassifyNodeTypes();

        isGraphGenerated = true;

        // Debug info
        int walkableCount = nodes.Count(n => n.walkable);
        int edgeCount = nodes.Sum(n => n.edges.Count);

        Debug.Log(
            $"Graph generated: {walkableCount}/{nodes.Count} walkable nodes, {edgeCount} total edges, {virtualFallPoints.Count} virtual fall points"
        );

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            SceneView.RepaintAll();
        }
#endif
    }

    // -----------------------
    // Grid & Nodes
    // -----------------------
    private void CreateGridNodes()
    {
        Vector2 cellOffset = Vector2.one * (cellSize * 0.5f);

        for (int x = 0; x < gx; x++)
        {
            for (int y = 0; y < gy; y++)
            {
                Vector2 wp = gridOrigin + new Vector2(x * cellSize, y * cellSize) + cellOffset;
                Node n = new Node
                {
                    position = wp,
                    walkable = DetectGroundAt(wp),
                    isFallNode = false,
                    nodeType = NodeType.Ground,
                    gx = x,
                    gy = y,
                };

                grid[x, y] = n;
                nodes.Add(n);
            }
        }
    }

    private bool DetectGroundAt(Vector2 worldPos)
    {
        // OverlapBox: detect colliders occupying the cell center (solid)
        float size = cellSize * overlapFactor;
        Vector2 boxSize = Vector2.one * size;
        bool solidAt = Physics2D.OverlapBox(worldPos, boxSize, 0f, groundMask);
        if (solidAt)
        {
            if (Application.isPlaying && drawRaycasts)
                Debug.DrawRay(worldPos, Vector2.up * 0.1f, Color.red, 2f);
            return true;
        }

        // Raycast down short distance to see if there's ground just below
        RaycastHit2D hit = Physics2D.Raycast(
            worldPos,
            Vector2.down,
            groundCheckDistance,
            groundMask
        );
        bool hasGround = hit.collider != null;

        if (Application.isPlaying && drawRaycasts)
        {
            Debug.DrawRay(
                worldPos,
                Vector2.down * groundCheckDistance,
                hasGround ? Color.green : Color.gray,
                2f
            );
        }

        return hasGround;
    }

    // -----------------------
    // Walk Edges
    // -----------------------
    private void ConnectWalkEdges()
    {
        // Clear edges
        foreach (var n in nodes)
        {
            n.edges.Clear();
            n.incomingEdges.Clear();
            n.isFallNode = false;
        }

        for (int x = 0; x < gx; x++)
        {
            for (int y = 0; y < gy; y++)
            {
                var n = grid[x, y];
                if (n == null || !n.walkable)
                    continue;

                // Cardinal directions
                TryAddWalkEdge(n, x - 1, y); // Left
                TryAddWalkEdge(n, x + 1, y); // Right
                TryAddWalkEdge(n, x, y - 1); // Down
                TryAddWalkEdge(n, x, y + 1); // Up

                // Diagonal connections
                TryAddWalkEdge(n, x - 1, y + 1); // Up-Left
                TryAddWalkEdge(n, x + 1, y + 1); // Up-Right
                TryAddWalkEdge(n, x - 1, y - 1); // Down-Left
                TryAddWalkEdge(n, x + 1, y - 1); // Down-Right
            }
        }
    }

    private void TryAddWalkEdge(Node from, int tx, int ty)
    {
        if (!InsideGrid(tx, ty))
            return;

        Node to = grid[tx, ty];
        if (to == null || !to.walkable)
            return;

        // Check line of sight
        if (HasLineOfSight(from.position, to.position))
        {
            AddEdge(from, to, EdgeType.Walk);
        }
    }

    // -----------------------
    // Fall detection & edges (CORREGIDO)
    // -----------------------
    private void CreateFallEdges()
    {
        for (int x = 0; x < gx; x++)
        {
            for (int y = 0; y < gy; y++)
            {
                Node edgeNode = grid[x, y];
                if (edgeNode == null || !edgeNode.walkable)
                    continue;

                // Verificar bordes izquierdo y derecho
                CheckAndCreateFallEdge(edgeNode, -1); // Izquierda
                CheckAndCreateFallEdge(edgeNode, 1); // Derecha
            }
        }
    }

    private void CheckAndCreateFallEdge(Node edgeNode, int direction)
    {
        int nextX = edgeNode.gx + direction;
        int nextY = edgeNode.gy;

        // Si la celda adyacente está vacía, es un borde de caída
        if (IsEmptyAt(nextX, nextY))
        {
            // Marcar como nodo de borde
            edgeNode.isFallNode = true;

            // Calcular punto de inicio REAL de la caída (en el aire)
            Vector2 fallStartPos =
                edgeNode.position
                + new Vector2(direction * (cellSize * 0.5f + fallStartOffset), fallStartHeight);

            // Buscar punto de aterrizaje con raycast
            float maxFall = cellSize * (gy - edgeNode.gy + 10);
            RaycastHit2D hit = Physics2D.Raycast(fallStartPos, Vector2.down, maxFall, groundMask);

            if (hit.collider != null)
            {
                // Encontrar nodo de aterrizaje MÁS CERCANO usando búsqueda localizada
                Node landing = FindLandingNode(hit.point);

                if (landing != null && landing.walkable && landing != edgeNode)
                {
                    // Añadir arista de caída
                    AddEdge(edgeNode, landing, EdgeType.Fall);

                    // Crear punto virtual de caída
                    virtualFallPoints.Add(
                        new VirtualFallPoint
                        {
                            fallStartPosition = fallStartPos,
                            fromEdgeNode = edgeNode,
                            toLandingNode = landing,
                            direction = direction,
                        }
                    );

                    // Debug visual
                    if (Application.isPlaying && drawRaycasts)
                    {
                        Debug.DrawLine(fallStartPos, hit.point, Color.magenta, 2f);
                        Debug.DrawRay(
                            edgeNode.position,
                            new Vector2(direction * 0.2f, 0.1f),
                            Color.cyan,
                            2f
                        );
                    }
                }
            }
        }
    }

    // Método CORREGIDO para encontrar nodo de aterrizaje
    private Node FindLandingNode(Vector2 hitPoint)
    {
        // Convertir a coordenadas de grid local
        Vector2 localPos = hitPoint - gridOrigin;
        int centerX = Mathf.FloorToInt(localPos.x / cellSize);
        int centerY = Mathf.FloorToInt(localPos.y / cellSize);

        Node bestNode = null;
        float bestDistance = float.MaxValue;
        float maxSearchDistance = cellSize * 1.5f; // Buscar en radio de 1.5 celdas

        // Buscar en área 3x3 alrededor del punto de impacto
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                int x = centerX + dx;
                int y = centerY + dy;

                if (!InsideGrid(x, y))
                    continue;

                Node candidate = grid[x, y];
                if (candidate == null || !candidate.walkable)
                    continue;

                float distance = Vector2.Distance(candidate.position, hitPoint);
                if (distance < bestDistance && distance <= maxSearchDistance)
                {
                    bestDistance = distance;
                    bestNode = candidate;
                }
            }
        }

        return bestNode;
    }

    private bool IsEmptyAt(int x, int y)
    {
        if (!InsideGrid(x, y))
            return true;

        Node node = grid[x, y];
        return node == null || !node.walkable;
    }

    // -----------------------
    // Jump edges detection (OPTIMIZADO)
    // -----------------------
    private void CreateJumpEdges()
    {
        // Calcular radios de búsqueda en celdas
        int maxJumpCellsY = Mathf.CeilToInt(maxJumpHeight / cellSize);
        int maxJumpCellsX = Mathf.CeilToInt(maxJumpDistance / cellSize);

        // Pre-filtrar nodos walkable para mejor performance
        var walkableNodes = new List<Node>();
        for (int x = 0; x < gx; x++)
        {
            for (int y = 0; y < gy; y++)
            {
                if (grid[x, y] != null && grid[x, y].walkable)
                    walkableNodes.Add(grid[x, y]);
            }
        }

        foreach (var fromNode in walkableNodes)
        {
            // Área de búsqueda limitada alrededor del nodo
            int xStart = Mathf.Max(0, fromNode.gx - maxJumpCellsX);
            int xEnd = Mathf.Min(gx - 1, fromNode.gx + maxJumpCellsX);
            int yStart = Mathf.Max(0, fromNode.gy - 1); // Un poco hacia abajo
            int yEnd = Mathf.Min(gy - 1, fromNode.gy + maxJumpCellsY);

            for (int tx = xStart; tx <= xEnd; tx++)
            {
                for (int ty = yStart; ty <= yEnd; ty++)
                {
                    if (tx == fromNode.gx && ty == fromNode.gy)
                        continue;

                    Node toNode = grid[tx, ty];
                    if (toNode == null || !toNode.walkable)
                        continue;

                    // Calcular distancia real
                    float distX = Mathf.Abs(toNode.position.x - fromNode.position.x);
                    float distY = toNode.position.y - fromNode.position.y;

                    // Verificar rangos de salto
                    if (distX > maxJumpDistance || distY > maxJumpHeight)
                        continue;

                    // No permitir saltar significativamente hacia abajo
                    if (distY < -cellSize * 0.5f)
                        continue;

                    // Verificar línea de visión
                    if (HasLineOfSight(fromNode.position, toNode.position))
                    {
                        // Verificación adicional: el salto debe ser físicamente posible
                        if (IsJumpPhysicallyPossible(fromNode.position, toNode.position))
                        {
                            AddEdge(fromNode, toNode, EdgeType.Jump);

                            if (Application.isPlaying && drawRaycasts)
                            {
                                Debug.DrawLine(
                                    fromNode.position,
                                    toNode.position,
                                    Color.yellow,
                                    2f
                                );
                            }
                        }
                    }
                }
            }
        }
    }

    private bool IsJumpPhysicallyPossible(Vector2 from, Vector2 to)
    {
        // Física básica de salto: verificar que la altura no sea imposible
        float horizontalDist = Mathf.Abs(to.x - from.x);
        float verticalDist = to.y - from.y;

        // Fórmula simplificada: para una distancia horizontal, necesita cierta altura mínima
        float minRequiredHeight = horizontalDist * 0.3f; // 30% de la distancia horizontal como altura mínima

        if (verticalDist < 0)
            return true; // Saltar hacia abajo es siempre posible (caída)

        return verticalDist >= minRequiredHeight;
    }

    // -----------------------
    // Utilities & helpers
    // -----------------------
    private bool InsideGrid(int x, int y) => x >= 0 && x < gx && y >= 0 && y < gy;

    private bool HasLineOfSight(Vector2 from, Vector2 to)
    {
        RaycastHit2D hit = Physics2D.Linecast(from, to, groundMask);
        return hit.collider == null;
    }

    private void AddEdge(Node from, Node to, EdgeType type)
    {
        // Avoid duplicate edges
        foreach (var e in from.edges)
            if (e.to == to && e.type == type)
                return;

        Edge ed = new Edge(from, to, type);
        from.edges.Add(ed);
        to.incomingEdges.Add(ed);
    }

    /// <summary>
    /// Busca el nodo más cercano a una posición (OPTIMIZADO)
    /// </summary>
    public Node GetClosestNode(Vector2 pos, float maxSearchDistance = 5f)
    {
        if (grid == null || !isGraphGenerated)
        {
            Debug.LogWarning("GetClosestNode: Graph not generated!");
            return null;
        }

        // Convertir a coordenadas de grid
        Vector2 localPos = pos - gridOrigin;
        int centerX = Mathf.FloorToInt(localPos.x / cellSize);
        int centerY = Mathf.FloorToInt(localPos.y / cellSize);

        Node best = null;
        float bestDist = float.MaxValue;
        float maxDistSqr = maxSearchDistance * maxSearchDistance;

        // Buscar en área expandida alrededor
        int searchRadius = Mathf.CeilToInt(maxSearchDistance / cellSize) + 1;

        for (int dx = -searchRadius; dx <= searchRadius; dx++)
        {
            for (int dy = -searchRadius; dy <= searchRadius; dy++)
            {
                int x = centerX + dx;
                int y = centerY + dy;

                if (!InsideGrid(x, y))
                    continue;

                Node n = grid[x, y];
                if (n == null || !n.walkable)
                    continue;

                float distSqr = (n.position - pos).sqrMagnitude;
                if (distSqr < bestDist && distSqr <= maxDistSqr)
                {
                    bestDist = distSqr;
                    best = n;
                }
            }
        }

        if (best == null)
            Debug.LogWarning(
                $"GetClosestNode: No walkable node found near {pos} within {maxSearchDistance} units"
            );

        return best;
    }

    /// <summary>
    /// Obtiene la posición real donde comenzar una caída
    /// </summary>
    public bool TryGetFallStartPosition(Node fromNode, Node toNode, out Vector2 fallStartPos)
    {
        fallStartPos = fromNode.position;

        foreach (var vfp in virtualFallPoints)
        {
            if (vfp.fromEdgeNode == fromNode && vfp.toLandingNode == toNode)
            {
                fallStartPos = vfp.fallStartPosition;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Obtiene el costo de una arista (usado por Pathfinder)
    /// </summary>
    public float GetEdgeCost(Edge edge)
    {
        float distance = Vector2.Distance(edge.from.position, edge.to.position);

        return edge.type switch
        {
            EdgeType.Walk => distance,
            EdgeType.Jump => distance * jumpCostMultiplier,
            EdgeType.Fall => distance * fallCostMultiplier,
            _ => distance,
        };
    }

    // -----------------------
    // Node classification (CORREGIDO)
    // -----------------------
    private void ClassifyNodeTypes()
    {
        foreach (var n in nodes)
        {
            if (!n.walkable)
            {
                n.nodeType = NodeType.Ground;
                continue;
            }

            // Determinar tipo basado en múltiples criterios
            bool isFallEdge = n.isFallNode;
            bool isFallLanding = n.incomingEdges.Any(e => e.type == EdgeType.Fall);
            bool isJumpStart = n.edges.Any(e => e.type == EdgeType.Jump);

            // Prioridad: FallEdge > FallLanding > JumpStart > Ground
            // (Un nodo puede tener múltiples características)
            if (isFallEdge)
            {
                n.nodeType = NodeType.FallEdge;
            }
            else if (isFallLanding)
            {
                n.nodeType = NodeType.FallLanding;
            }
            else if (isJumpStart)
            {
                n.nodeType = NodeType.JumpStart;
            }
            else
            {
                n.nodeType = NodeType.Ground;
            }
        }
    }

    // -----------------------
    // Gizmos (Editor only) - CORREGIDO
    // -----------------------
    private void OnDrawGizmos()
    {
        // No dibujar si no hay graph generado
        if (!isGraphGenerated || grid == null)
            return;

        // Draw grid si está habilitado
        if ((gizmoFlags & GizmoFlags.Grid) != 0)
            DrawGridGizmos();

        if (nodes == null || nodes.Count == 0)
            return;

        // Draw virtual fall points
        if ((gizmoFlags & GizmoFlags.VirtualPoints) != 0)
        {
            foreach (var vfp in virtualFallPoints)
            {
                Gizmos.color = virtualFallPointColor;
                Gizmos.DrawSphere(vfp.fallStartPosition, nodeDrawRadius * 0.7f);

                // Línea al nodo de borde
                Gizmos.color = Color.magenta;
                Gizmos.DrawLine(vfp.fallStartPosition, vfp.fromEdgeNode.position);
            }
        }

        // Draw nodes
        if ((gizmoFlags & GizmoFlags.Nodes) != 0)
        {
            foreach (var n in nodes)
            {
                if (!n.walkable)
                    continue;

                Color col = n.nodeType switch
                {
                    NodeType.JumpStart => jumpEdgeColor,
                    NodeType.FallEdge => fallEdgeNodeColor,
                    NodeType.FallLanding => fallLandingColor,
                    _ => groundColor,
                };

                Gizmos.color = col;
                Gizmos.DrawSphere(n.position, nodeDrawRadius);
            }
        }

        // Draw edges
        if ((gizmoFlags & GizmoFlags.Edges) != 0)
        {
            foreach (var n in nodes)
            {
                foreach (var e in n.edges)
                {
                    Gizmos.color = e.type switch
                    {
                        EdgeType.Walk => walkEdgeColor,
                        EdgeType.Jump => jumpEdgeColor,
                        EdgeType.Fall => fallEdgeColor,
                        _ => Color.white,
                    };

                    // Para aristas de caída, dibujar línea punteada
                    if (e.type == EdgeType.Fall)
                    {
                        DrawDottedLine(e.from.position, e.to.position, 0.1f);
                    }
                    else
                    {
                        Gizmos.DrawLine(e.from.position, e.to.position);
                    }
                }
            }
        }
    }

    private void DrawDottedLine(Vector3 from, Vector3 to, float segmentLength)
    {
        float distance = Vector3.Distance(from, to);
        Vector3 direction = (to - from).normalized;
        int segments = Mathf.CeilToInt(distance / segmentLength);

        for (int i = 0; i < segments; i++)
        {
            float start = i * segmentLength;
            float end = Mathf.Min(start + segmentLength * 0.5f, distance);

            if (start < distance)
            {
                Vector3 segmentStart = from + direction * start;
                Vector3 segmentEnd = from + direction * end;
                Gizmos.DrawLine(segmentStart, segmentEnd);
            }
        }
    }

    private void DrawGridGizmos()
    {
        Vector2 cellOffset = Vector2.one * (cellSize * 0.5f);
        Vector3 bl = (Vector3)gridOrigin;

        // Draw cell squares
        Gizmos.color = blockedColor;
        for (int x = 0; x < gx; x++)
        {
            for (int y = 0; y < gy; y++)
            {
                Node n = grid[x, y];
                Color cellColor =
                    (n == null) ? blockedColor : (n.walkable ? groundColor : blockedColor);
                cellColor.a = 0.15f; // Semi-transparente

                Gizmos.color = cellColor;
                Vector3 center =
                    bl + new Vector3(x * cellSize, y * cellSize, 0) + (Vector3)cellOffset;
                Gizmos.DrawCube(center, Vector3.one * (cellSize * 0.9f));
            }
        }

        // Draw grid lines
        Gizmos.color = Color.gray;
        for (int x = 0; x <= gx; x++)
        {
            Vector3 a = bl + new Vector3(x * cellSize, 0f, 0f);
            Vector3 b = bl + new Vector3(x * cellSize, gy * cellSize, 0f);
            Gizmos.DrawLine(a, b);
        }
        for (int y = 0; y <= gy; y++)
        {
            Vector3 a = bl + new Vector3(0f, y * cellSize, 0f);
            Vector3 b = bl + new Vector3(gx * cellSize, y * cellSize, 0f);
            Gizmos.DrawLine(a, b);
        }
    }

    // AÑADE esto a tu NavigationGraph2D.cs:

    public List<Node> GetAllWalkableNodes()
    {
        List<Node> walkableNodes = new List<Node>();

        if (nodes == null)
            return walkableNodes;

        foreach (var node in nodes)
        {
            if (node.walkable)
                walkableNodes.Add(node);
        }

        return walkableNodes;
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(NavigationGraph2D))]
public class NavigationGraph2DEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        NavigationGraph2D graph = (NavigationGraph2D)target;

        EditorGUILayout.Space();

        // Add a button to manually regenerate the graph
        if (GUILayout.Button("Generate Graph"))
        {
            graph.GenerateGraph();
            SceneView.RepaintAll();
        }

        // Add a button to clear the graph
        if (GUILayout.Button("Clear Graph"))
        {
            graph.nodes.Clear();
            graph.virtualFallPoints.Clear();
            graph.isGraphGenerated = false;
            SceneView.RepaintAll();
        }

        EditorGUILayout.Space();

        // Show debug info
        EditorGUILayout.LabelField("Graph Info", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"Nodes: {graph.nodes?.Count ?? 0}");
        if (graph.nodes != null && graph.nodes.Count > 0)
        {
            int walkable = 0;
            int fallEdges = 0;
            int jumpStarts = 0;
            int fallLandings = 0;

            foreach (var n in graph.nodes)
            {
                if (n.walkable)
                    walkable++;
                if (n.nodeType == NodeType.FallEdge)
                    fallEdges++;
                if (n.nodeType == NodeType.JumpStart)
                    jumpStarts++;
                if (n.nodeType == NodeType.FallLanding)
                    fallLandings++;
            }

            EditorGUILayout.LabelField($"Walkable: {walkable}");
            EditorGUILayout.LabelField($"Fall Edges: {fallEdges}");
            EditorGUILayout.LabelField($"Jump Starts: {jumpStarts}");
            EditorGUILayout.LabelField($"Fall Landings: {fallLandings}");
            EditorGUILayout.LabelField(
                $"Virtual Fall Points: {graph.virtualFallPoints?.Count ?? 0}"
            );
        }

        if (GUI.changed)
        {
            EditorUtility.SetDirty(target);
            SceneView.RepaintAll();
        }
    }

    private void OnSceneGUI()
    {
        NavigationGraph2D graph = (NavigationGraph2D)target;
        if (graph != null)
        {
            HandleUtility.Repaint();
        }
    }
}
#endif
