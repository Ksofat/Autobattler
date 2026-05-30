using UnityEngine;
using System.Collections.Generic;


public class GridManager : MonoBehaviour
{
    public static GridManager Instance;

    [Header("Rozmiar siatki")]
    public int   columns    = 8;
    public int   playerRows = 4;
    public int   enemyRows  = 4;
    public float cellSize   = 1.2f;

    [Header("Wizualizacja")]
    public GameObject cellPrefab;
    public Color playerCellColor = new Color(0.2f, 0.5f, 1f,  0.25f);
    public Color enemyCellColor  = new Color(1f,   0.3f, 0.3f, 0.25f);
    public Color highlightColor  = new Color(1f,   1f,   0.3f, 0.70f);

    private GridCell[,] grid;

    public int TotalRows => playerRows + enemyRows;
    public int Columns   => columns;

    void Awake()
    {
        Instance = this;
        grid     = new GridCell[columns, TotalRows];
        BuildGrid();
    }





    void BuildGrid()
    {
        for (int r = 0; r < TotalRows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                Vector3 pos = GridToWorld(c, r);
                GameObject go = Instantiate(cellPrefab, pos, Quaternion.identity, transform);
                go.name = $"Cell_{c}_{r}";

                GridCell cell = go.GetComponent<GridCell>() ?? go.AddComponent<GridCell>();
                cell.col           = c;
                cell.row           = r;
                cell.isPlayerSide  = r < playerRows;
                cell.SetBaseColor(cell.isPlayerSide ? playerCellColor : enemyCellColor);

                grid[c, r] = cell;
            }
        }
    }

    


    public Vector3 GridToWorld(int col, int row)
        => transform.position + new Vector3(col * cellSize, row * cellSize, 0f);

    public Vector3 GridToWorld(Vector2Int pos)
        => GridToWorld(pos.x, pos.y);

    public Vector2Int WorldToGrid(Vector3 worldPos)
    {
        Vector3 local = worldPos - transform.position;
        return new Vector2Int(
            Mathf.RoundToInt(local.x / cellSize),
            Mathf.RoundToInt(local.y / cellSize));
    }

    


    public GridCell GetCell(int col, int row)
        => IsValidCell(col, row) ? grid[col, row] : null;

    public GridCell GetCell(Vector2Int pos) => GetCell(pos.x, pos.y);

    public bool IsValidCell(int col, int row)
        => col >= 0 && col < columns && row >= 0 && row < TotalRows;

    public List<GridCell> GetPlayerCells()
    {
        var list = new List<GridCell>();
        for (int r = 0; r < playerRows; r++)
            for (int c = 0; c < columns; c++)
                list.Add(grid[c, r]);
        return list;
    }

    public List<GridCell> GetEnemyCells()
    {
        var list = new List<GridCell>();
        for (int r = playerRows; r < TotalRows; r++)
            for (int c = 0; c < columns; c++)
                list.Add(grid[c, r]);
        return list;
    }

    public List<GridCell> GetEmptyPlayerCells()
    {
        var list = new List<GridCell>();
        for (int r = 0; r < playerRows; r++)
            for (int c = 0; c < columns; c++)
                if (!grid[c, r].IsOccupied) list.Add(grid[c, r]);
        return list;
    }

    

    public float GridDistance(Vector2Int a, Vector2Int b)
        => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

    
 

    private static readonly Vector2Int[] DIRS =
    {
        Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
    };


    public List<Vector2Int> FindPath(Vector2Int from, Vector2Int to, Unit mover = null)
    {
        if (!IsValidCell(to.x, to.y)) return null;
        if (from == to) return new List<Vector2Int>();

        var openList  = new List<AStarNode>();
        var closedSet = new HashSet<Vector2Int>();
        var nodeMap   = new Dictionary<Vector2Int, AStarNode>();

        var startNode = new AStarNode(from, null, 0f, Heuristic(from, to));
        openList.Add(startNode);
        nodeMap[from] = startNode;

        while (openList.Count > 0)
        {
            int bestIdx = 0;
            for (int i = 1; i < openList.Count; i++)
                if (openList[i].f < openList[bestIdx].f) bestIdx = i;

            AStarNode current = openList[bestIdx];
            openList.RemoveAt(bestIdx);

            if (current.pos == to)
                return ReconstructPath(current);

            closedSet.Add(current.pos);

            foreach (var dir in DIRS)
            {
                Vector2Int nextPos = current.pos + dir;

                if (!IsValidCell(nextPos.x, nextPos.y))  continue;
                if (closedSet.Contains(nextPos))          continue;

                GridCell nextCell = grid[nextPos.x, nextPos.y];

                if (nextPos != to && nextCell.IsOccupied
                    && nextCell.occupyingUnit != mover)   continue;

                float tentativeG = current.g + 1f;

                if (nodeMap.TryGetValue(nextPos, out AStarNode existing))
                {
                    if (tentativeG < existing.g)
                    {
                        existing.g      = tentativeG;
                        existing.f      = tentativeG + Heuristic(nextPos, to);
                        existing.parent = current;
                    }
                }
                else
                {
                    var newNode = new AStarNode(
                        nextPos, current,
                        tentativeG,
                        tentativeG + Heuristic(nextPos, to));

                    openList.Add(newNode);
                    nodeMap[nextPos] = newNode;
                }
            }
        }

        return null; 
    }

    public bool HasPath(Vector2Int from, Vector2Int to, Unit mover = null)
        => FindPath(from, to, mover) != null;
    
    private float Heuristic(Vector2Int a, Vector2Int b)
        => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    
    private List<Vector2Int> ReconstructPath(AStarNode endNode)
    {
        var path = new List<Vector2Int>();
        AStarNode n = endNode;
        while (n.parent != null) { path.Add(n.pos); n = n.parent; }
        path.Reverse();
        return path;
    }

    


    private class AStarNode
    {
        public Vector2Int pos;
        public AStarNode  parent;
        public float      g;  
        public float      f;   

        public AStarNode(Vector2Int pos, AStarNode parent, float g, float f)
        {
            this.pos = pos; this.parent = parent; this.g = g; this.f = f;
        }
    }
}