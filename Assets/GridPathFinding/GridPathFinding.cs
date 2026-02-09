using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;

public class GridPathfinding : MonoBehaviour
{
    public int width = 10;
    public int height = 15;
    public float cellSize = 1f;
    public LayerMask bucketLayer; // Layer để check xem xô khác có đang đứng đó không

    [Header("Manual Obstacles")]
    // Danh sách tọa độ các ô bạn muốn làm vật cản (nhập tay trên Inspector)
    public List<Vector2Int> staticObstacleCoords = new List<Vector2Int>();
    
    private GridNode[,] grid;
    
    [SerializeField] GameObject obstaclePrefab;
    [SerializeField] GameObject gridPrefab;

    void Awake()
    {
        InitializeGrid();
    }
    internal void SetGridCanMove(int x, int y, bool canMove)
    {
        grid[x, y].isWalkable = canMove;
    }

    // Khởi tạo bàn chơi dựa trên kích thước ô
// Trong hàm InitializeGrid
    void InitializeGrid()
    {
        grid = new GridNode[width, height];
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                // Cộng thêm vị trí của transform hiện tại
                Vector3 localPos = new Vector3(x * cellSize, 0, y * cellSize);
                Vector3 worldPos = transform.position + localPos; 
            
                grid[x, y] = new GridNode(new Vector2Int(x, y), worldPos);
            
                if (staticObstacleCoords.Contains(new Vector2Int(x, y)))
                {
                    grid[x, y].isWalkable = false;

                    if (obstaclePrefab != null)
                    {
                        // Khi Instantiate, dùng worldPos đã tính
                        GameObject obj = Instantiate(obstaclePrefab, worldPos, Quaternion.identity, transform);
                        obj.transform.localScale = Vector3.one * cellSize;
                        obj.name = $"Obstacle_{x}_{y}";
                    }
                }
            }
        }
        
        GenGrids();
    }

    // Cập nhật trạng thái các ô (ô nào có xô đứng thì không cho đi qua)
    /*public void UpdateNodesWalkability()
    {
        foreach (var node in grid)
        {
            // Kiểm tra tại vị trí ô có Collider của xô khác không
            Collider[] colliders = Physics.OverlapSphere(node.worldPos, cellSize * 0.4f, bucketLayer);
            
            // Nếu có vật cản và vật đó không phải là chính mình
            node.isWalkable = (colliders.Length == 0);
        }
    }*/

    // HÀM CHÍNH: Kiểm tra xem có thể đi đến đích hay không
    public bool CanReachTarget(Vector2Int startCoord, Vector2Int targetCoord, out List<Vector3> worldPath)
    {
        worldPath = new List<Vector3>();
        //UpdateNodesWalkability(); // Cập nhật vật cản trước khi tìm

        if (!IsInsideGrid(targetCoord) || !grid[targetCoord.x, targetCoord.y].isWalkable)
            return false;

        Queue<GridNode> openSet = new Queue<GridNode>();
        HashSet<GridNode> closedSet = new HashSet<GridNode>();

        GridNode startNode = grid[startCoord.x, startCoord.y];
        GridNode targetNode = grid[targetCoord.x, targetCoord.y];

        openSet.Enqueue(startNode);
        
        while (openSet.Count > 0)
        {
            GridNode currentNode = openSet.Dequeue();
            if (currentNode == targetNode)
            {
                worldPath = RetracePath(startNode, targetNode);
                return true;
            }

            foreach (GridNode neighbor in GetNeighbors(currentNode))
            {
                if (!neighbor.isWalkable || closedSet.Contains(neighbor)) continue;

                if (!openSet.Contains(neighbor))
                {
                    neighbor.parent = currentNode;
                    openSet.Enqueue(neighbor);
                }
            }
            closedSet.Add(currentNode);
        }

        return false;
    }

    // Lấy các ô lân cận (Lên, Xuống, Trái, Phải)
    List<GridNode> GetNeighbors(GridNode node)
    {
        List<GridNode> neighbors = new List<GridNode>();
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        foreach (var dir in dirs)
        {
            Vector2Int checkPos = node.gridPos + dir;
            if (IsInsideGrid(checkPos))
                neighbors.Add(grid[checkPos.x, checkPos.y]);
        }
        return neighbors;
    }

    bool IsInsideGrid(Vector2Int pos) => pos.x >= 0 && pos.x < width && pos.y >= 0 && pos.y < height;

    List<Vector3> RetracePath(GridNode startNode, GridNode endNode)
    {
        List<Vector3> path = new List<Vector3>();
        GridNode curr = endNode;
        while (curr != startNode)
        {
            path.Add(curr.worldPos);
            curr = curr.parent;
        }
        path.Reverse();
        return path;
    }
    void GenGrids()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3 previewPos = transform.position + new Vector3(x * cellSize, 0, y * cellSize);
                GameObject cellObj = Instantiate(gridPrefab, previewPos, Quaternion.identity, transform);

                float scale = cellSize * 0.9f;
                //cellObj.transform.localScale = Vector3.one * (cellSize * 0.9f);
                cellObj.transform.localScale = new Vector3(scale, cellObj.transform.localScale.y, scale);
            }
        }
    }
    public Vector3 GetWorldPosFromGrid(Vector2Int gridPos)
    {
        if (IsInsideGrid(gridPos))
        {
            // Chuyển đổi từ tọa độ local của Grid sang tọa độ thế giới thực tế
            return transform.TransformPoint(new Vector3(gridPos.x * cellSize, 0, gridPos.y * cellSize));
        }
        return Vector3.zero;
    }
    public Vector2Int GetNearestValidTopTarget(Vector2Int startGridPos, bool checkWalkable = true)
    {
        Vector2Int nearestTarget = new Vector2Int(-1, -1);
        int minPathStep = int.MaxValue;
        int targetY = height - 1;

        for (int x = 0; x < width; x++)
        {
            Vector2Int potentialTarget = new Vector2Int(x, targetY);

            // Chỉ xét nếu ô đó đi được
            if ((!checkWalkable || grid[x, targetY].isWalkable) && CanReachTarget(startGridPos, new Vector2Int(x, targetY), out List<Vector3> worldPath))
            {
                // Thử tìm đường thực tế từ vị trí hiện tại đến ô đích này
                if (CanReachTarget(startGridPos, potentialTarget, out List<Vector3> path))
                {
                    // path.Count chính là số bước đi thực tế
                    if (path.Count < minPathStep)
                    {
                        minPathStep = path.Count;
                        nearestTarget = potentialTarget;
                    }
                }
            }
        }

        return nearestTarget;
    }
}