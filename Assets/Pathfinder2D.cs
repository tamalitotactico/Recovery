using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Pathfinder2D : MonoBehaviour
{
    [Header("Graph Reference")]
    public NavigationGraph2D graph;

    [Header("Pathfinding Settings")]
    public bool useOctileHeuristic = true;
    public float heuristicWeight = 1f;
    public bool smoothPaths = true;
    public int maxIterations = 1000;

    [Header("Debug")]
    public bool drawLastPath = true;
    public Color pathColor = Color.green;
    public float pathDrawDuration = 5f;

    // ---------------------------------------------------
    // Nodo interno usado por A*
    // ---------------------------------------------------
    private class PathNode
    {
        public Node node;
        public PathNode parent;
        public float gCost;
        public float hCost;
        public float fCost => gCost + (hCost * 1.0001f); // Small tie-breaker

        public PathNode(Node n)
        {
            node = n;
        }
    }

    // ---------------------------------------------------
    // Función principal para obtener ruta (CORREGIDA)
    // ---------------------------------------------------
    public List<Vector2> FindPath(Vector2 startPos, Vector2 targetPos)
    {
        if (graph == null)
        {
            Debug.LogWarning("Pathfinder: No graph assigned!");
            return null;
        }

        // Verificar que el graph esté generado
        if (!graph.isGraphGenerated)
        {
            Debug.LogWarning("Pathfinder: Graph not generated!");
            return null;
        }

        Node startNode = graph.GetClosestNode(startPos);
        Node targetNode = graph.GetClosestNode(targetPos);

        if (startNode == null)
        {
            Debug.LogWarning($"Pathfinder: No start node found near {startPos}");
            return null;
        }

        if (targetNode == null)
        {
            Debug.LogWarning($"Pathfinder: No target node found near {targetPos}");
            return null;
        }

        // Early exit: start and target are the same node
        if (startNode == targetNode)
            return new List<Vector2> { startNode.position, targetNode.position };

        // Use priority-based open set
        var openSet = new PriorityQueue<PathNode>();
        var closedSet = new HashSet<Node>();
        var nodeLookup = new Dictionary<Node, PathNode>();

        PathNode startPathNode = new PathNode(startNode)
        {
            gCost = 0f,
            hCost = Heuristic(startNode, targetNode),
        };

        openSet.Enqueue(startPathNode, startPathNode.fCost);
        nodeLookup[startNode] = startPathNode;

        int iterations = 0;

        while (openSet.Count > 0 && iterations < maxIterations)
        {
            iterations++;

            PathNode current = openSet.Dequeue();
            closedSet.Add(current.node);

            // Found path
            if (current.node == targetNode)
            {
                List<Vector2> rawPath = RetracePath(current);

                if (smoothPaths)
                    return SmoothPath(rawPath);
                else
                    return rawPath;
            }

            // Explore neighbors
            foreach (var edge in current.node.edges)
            {
                Node neighbor = edge.to;

                if (closedSet.Contains(neighbor))
                    continue;

                // Calculate cost usando el costo REAL del edge
                float edgeCost = graph.GetEdgeCost(edge);
                float tentativeG = current.gCost + edgeCost;

                // Check if neighbor is already in open set
                if (nodeLookup.TryGetValue(neighbor, out PathNode existingNode))
                {
                    if (tentativeG < existingNode.gCost)
                    {
                        // Update with better path
                        existingNode.gCost = tentativeG;
                        existingNode.parent = current;
                        openSet.UpdatePriority(existingNode, existingNode.fCost);
                    }
                }
                else
                {
                    // Add new node to open set
                    PathNode neighborNode = new PathNode(neighbor)
                    {
                        gCost = tentativeG,
                        hCost = Heuristic(neighbor, targetNode),
                        parent = current,
                    };

                    openSet.Enqueue(neighborNode, neighborNode.fCost);
                    nodeLookup[neighbor] = neighborNode;
                }
            }
        }

        if (iterations >= maxIterations)
            Debug.LogWarning("Pathfinder: Max iterations reached!");
        else
            Debug.LogWarning("Pathfinder: No path found!");

        return null;
    }

    // ---------------------------------------------------
    // Path smoothing (MEJORADO)
    // ---------------------------------------------------
    private List<Vector2> SmoothPath(List<Vector2> path)
    {
        if (path == null || path.Count < 3)
            return path;

        List<Vector2> smoothed = new List<Vector2>();
        smoothed.Add(path[0]);

        int lastIndex = 0;
        
        while (lastIndex < path.Count - 1)
        {
            int farthestVisible = lastIndex + 1;
            
            // Encontrar el punto más lejano visible desde el último punto
            for (int i = lastIndex + 2; i < path.Count; i++)
            {
                if (HasLineOfSight(smoothed[smoothed.Count - 1], path[i]))
                {
                    farthestVisible = i;
                }
                else
                {
                    break;
                }
            }
            
            // Añadir el punto más lejano visible
            smoothed.Add(path[farthestVisible]);
            lastIndex = farthestVisible;
        }

        return smoothed;
    }

    private bool HasLineOfSight(Vector2 from, Vector2 to)
    {
        if (graph == null)
            return true;

        // Check for obstacles between points
        RaycastHit2D hit = Physics2D.Linecast(from, to, graph.groundMask);
        return hit.collider == null;
    }

    // ---------------------------------------------------
    // Heurísticas
    // ---------------------------------------------------
    private float Heuristic(Node a, Node b)
    {
        if (useOctileHeuristic)
            return OctileHeuristic(a.position, b.position) * heuristicWeight;
        else
            return EuclideanHeuristic(a.position, b.position) * heuristicWeight;
    }

    private float EuclideanHeuristic(Vector2 a, Vector2 b)
    {
        return Vector2.Distance(a, b);
    }

    private float OctileHeuristic(Vector2 a, Vector2 b)
    {
        float dx = Mathf.Abs(a.x - b.x);
        float dy = Mathf.Abs(a.y - b.y);

        // Octile distance: D1 = 1, D2 = sqrt(2)
        float D = 1f;
        float D2 = Mathf.Sqrt(2f);

        return D * (dx + dy) + (D2 - 2 * D) * Mathf.Min(dx, dy);
    }

    // ---------------------------------------------------
    // Reconstrucción del camino
    // ---------------------------------------------------
    private List<Vector2> RetracePath(PathNode endNode)
    {
        var path = new List<Vector2>();
        PathNode current = endNode;

        while (current != null)
        {
            path.Add(current.node.position);
            current = current.parent;
        }

        path.Reverse();
        return path;
    }

    // ---------------------------------------------------
    // Utility functions
    // ---------------------------------------------------
    public bool IsPathValid(List<Vector2> path)
    {
        if (path == null || path.Count < 2)
            return false;

        if (graph == null)
            return false;

        // Check if all points are reachable
        for (int i = 0; i < path.Count - 1; i++)
        {
            Node fromNode = graph.GetClosestNode(path[i]);
            Node toNode = graph.GetClosestNode(path[i + 1]);

            if (fromNode == null || toNode == null)
                return false;

            // Check if there's a direct edge between these nodes
            bool hasEdge = false;
            foreach (var edge in fromNode.edges)
            {
                if (edge.to == toNode)
                {
                    hasEdge = true;
                    break;
                }
            }

            if (!hasEdge)
            {
                // No hay conexión directa, el camino no es válido
                return false;
            }
        }

        return true;
    }

    // ---------------------------------------------------
    // Helper class: Priority Queue optimizada
    // ---------------------------------------------------
    private class PriorityQueue<T>
    {
        private List<(T item, float priority)> heap = new List<(T, float)>();
        private Dictionary<T, int> itemIndices = new Dictionary<T, int>();

        public int Count => heap.Count;

        public void Enqueue(T item, float priority)
        {
            heap.Add((item, priority));
            itemIndices[item] = heap.Count - 1;
            BubbleUp(heap.Count - 1);
        }

        public T Dequeue()
        {
            if (heap.Count == 0)
                return default(T);

            var result = heap[0].item;

            if (heap.Count > 1)
            {
                heap[0] = heap[heap.Count - 1];
                itemIndices[heap[0].item] = 0;
                heap.RemoveAt(heap.Count - 1);
                BubbleDown(0);
            }
            else
            {
                heap.RemoveAt(0);
            }

            itemIndices.Remove(result);
            return result;
        }

        public void UpdatePriority(T item, float newPriority)
        {
            if (!itemIndices.TryGetValue(item, out int index))
                return;

            float oldPriority = heap[index].priority;
            heap[index] = (item, newPriority);

            if (newPriority < oldPriority)
                BubbleUp(index);
            else
                BubbleDown(index);
        }

        public bool Contains(T item) => itemIndices.ContainsKey(item);

        private void BubbleUp(int index)
        {
            while (index > 0)
            {
                int parent = (index - 1) / 2;
                if (heap[index].priority >= heap[parent].priority)
                    break;

                Swap(index, parent);
                index = parent;
            }
        }

        private void BubbleDown(int index)
        {
            int last = heap.Count - 1;

            while (true)
            {
                int left = index * 2 + 1;
                int right = index * 2 + 2;
                int smallest = index;

                if (left <= last && heap[left].priority < heap[smallest].priority)
                    smallest = left;
                if (right <= last && heap[right].priority < heap[smallest].priority)
                    smallest = right;

                if (smallest == index)
                    break;

                Swap(index, smallest);
                index = smallest;
            }
        }

        private void Swap(int i, int j)
        {
            var temp = heap[i];
            heap[i] = heap[j];
            heap[j] = temp;

            itemIndices[heap[i].item] = i;
            itemIndices[heap[j].item] = j;
        }

        public void Clear()
        {
            heap.Clear();
            itemIndices.Clear();
        }
    }

    // ---------------------------------------------------
    // Debug Visualization
    // ---------------------------------------------------
    private List<Vector2> lastPath = null;
    private float lastPathTime = 0f;

    public void SetLastPath(List<Vector2> path)
    {
        lastPath = path;
        lastPathTime = Time.time;
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawLastPath || lastPath == null || lastPath.Count < 2)
            return;

        if (Time.time - lastPathTime > pathDrawDuration)
            return;

        Gizmos.color = pathColor;
        
        // Draw path lines
        for (int i = 0; i < lastPath.Count - 1; i++)
        {
            Gizmos.DrawLine(lastPath[i], lastPath[i + 1]);
        }
        
        // Draw path points
        Gizmos.color = pathColor * 0.8f;
        foreach (var point in lastPath)
        {
            Gizmos.DrawSphere(point, 0.05f);
        }
        
        // Draw start and end markers
        if (lastPath.Count > 0)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(lastPath[0], 0.08f);
            
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(lastPath[lastPath.Count - 1], 0.08f);
        }
    }

    // ---------------------------------------------------
    // Public API adicional
    // ---------------------------------------------------
    
    /// <summary>
    /// Encuentra camino y lo dibuja automáticamente
    /// </summary>
    public List<Vector2> FindAndDrawPath(Vector2 startPos, Vector2 targetPos)
    {
        var path = FindPath(startPos, targetPos);
        if (path != null)
        {
            SetLastPath(path);
        }
        return path;
    }

    /// <summary>
    /// Verifica si hay camino entre dos posiciones
    /// </summary>
    public bool HasPath(Vector2 startPos, Vector2 targetPos)
    {
        return FindPath(startPos, targetPos) != null;
    }

    /// <summary>
    /// Obtiene el próximo waypoint en el camino (para movimiento)
    /// </summary>
    public Vector2? GetNextWaypoint(Vector2 currentPos, Vector2 targetPos, float reachedDistance = 0.1f)
    {
        var path = FindPath(currentPos, targetPos);
        if (path == null || path.Count < 2)
            return null;

        // Si estamos muy cerca del primer waypoint, devolver el siguiente
        if (Vector2.Distance(currentPos, path[1]) < reachedDistance && path.Count > 2)
        {
            return path[2];
        }
        
        return path[1]; // Siguiente waypoint después de la posición actual
    }
}