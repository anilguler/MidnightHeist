
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class GridPathfinder : MonoBehaviour
{
    [SerializeField] Tilemap floor;
    [SerializeField] Tilemap walls;
    [SerializeField] Door[] doors;

    class Node
    {
        public Vector2Int cell;
        public int g;
        public int h;
        public Node parent;
        public int F => g + h;
    }

    
    bool IsWalkable(Vector2Int cell)
    {
    Vector3Int c = new Vector3Int(cell.x, cell.y, 0);

    foreach (Door door in doors)
    {
        Vector3Int doorCell = floor.WorldToCell(door.transform.position);

        if (!door.IsOpen && doorCell == c)
            return false;
    }

    return floor.HasTile(c) && !walls.HasTile(c);
}


    int Heuristic(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    public List<Vector2> FindPath(Vector2 startWorld, Vector2 targetWorld)
    {
        Vector3Int s = floor.WorldToCell(startWorld);
        Vector3Int t = floor.WorldToCell(targetWorld);

        Vector2Int start = new Vector2Int(s.x, s.y);
        Vector2Int target = new Vector2Int(t.x, t.y);

        if (!IsWalkable(target)) return null;

        List<Node> open = new List<Node>();
        HashSet<Vector2Int> closed = new HashSet<Vector2Int>();
        Dictionary<Vector2Int, Node> all = new Dictionary<Vector2Int, Node>();

        Node startNode = new Node { cell = start, g = 0, h = Heuristic(start, target) };
        open.Add(startNode);
        all[start] = startNode;

        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        while (open.Count > 0)
        {
            Node current = open[0];

            foreach (Node n in open)
                if (n.F < current.F) current = n;

            if (current.cell == target) return Retrace(current);

            open.Remove(current);
            closed.Add(current.cell);

            foreach (Vector2Int d in dirs)
            {
                Vector2Int next = current.cell + d;

                if (closed.Contains(next) || !IsWalkable(next)) continue;

                int newG = current.g + 1;

                if (!all.TryGetValue(next, out Node node))
                {
                    node = new Node { cell = next, h = Heuristic(next, target) };
                    all[next] = node;
                }
                else if (newG >= node.g)
                {
                    continue;
                }

                node.g = newG;
                node.parent = current;

                if (!open.Contains(node)) open.Add(node);
            }
        }

        return null;
    }

    List<Vector2> Retrace(Node end)
    {
        List<Vector2> path = new List<Vector2>();
        Node n = end;

        while (n != null)
        {
            path.Add(floor.GetCellCenterWorld(new Vector3Int(n.cell.x, n.cell.y, 0)));
            n = n.parent;
        }

        path.Reverse();
        return path;
    }
[SerializeField] Transform debugFrom;
[SerializeField] Transform debugTo;

void OnDrawGizmos()
{
    if (!Application.isPlaying || debugFrom == null || debugTo == null) return;

    List<Vector2> path = FindPath(debugFrom.position, debugTo.position);
    if (path == null) return;

    Gizmos.color = Color.cyan;
    for (int i = 0; i < path.Count - 1; i++)
        Gizmos.DrawLine(path[i], path[i + 1]);
}
}
