using UnityEngine;
using DG.Tweening;
using System.Collections.Generic;

public class Mover : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float moveSpeed = 6.0f;
    public GridPathfinding gridSystem; 

    [Header("State")]
    public bool isMoving = false;
    [SerializeField] private Vector2Int currentGridPos;

    void Start()
    {
        if (gridSystem == null) {
            Debug.LogError("Chưa gán GridPathfinding cho Mover!");
            return;
        }

        // 1. Khởi tạo vị trí ô lưới dựa trên transform của gridSystem
        //currentGridPos = WorldToGridPos(transform.position);
        
        // 2. Đánh dấu ô đang đứng là vật cản
        gridSystem.SetGridCanMove(currentGridPos.x, currentGridPos.y, false);
        
        // 3. Snap vị trí và hướng xoay (Nếu muốn nhân vật xoay theo Grid)
        transform.position = gridSystem.GetWorldPosFromGrid(currentGridPos);
        transform.rotation = gridSystem.transform.rotation;
    }

    [SerializeField] private Vector2Int target;
    [ContextMenu("Test Move Player")]
    public void Test()
    {
        CommandMoveTo(target);
    }

    [ContextMenu("Move To Nearest Target")]
    public void MoveToNearestTarget()
    {
        Vector2Int nearestTarget = gridSystem.GetNearestValidTopTarget(currentGridPos);
        if (nearestTarget.x < 0)
            return;
        
        CommandMoveTo(nearestTarget);
    }

    internal bool IsCanMoveState()
    {
        Vector2Int nearestTarget = gridSystem.GetNearestValidTopTarget(currentGridPos, false);
        if (nearestTarget.x < 0)
            return false;
        
        return true;
    }
    public void CommandMoveTo(Vector2Int targetGridPos)
    {
        if (isMoving) return;

        // Tìm đường đi (Hàm này trong GridPathfinding đã được tối ưu cho Local Space)
        if (gridSystem.CanReachTarget(currentGridPos, targetGridPos, out List<Vector3> worldPath))
        {
            gridSystem.SetGridCanMove(currentGridPos.x, currentGridPos.y, true);
            StartCoroutine(MoveSequence(worldPath, targetGridPos));
        }
        else
        {
            Debug.LogWarning("Đường đi bị chặn!");
            transform.DOShakePosition(0.5f, 0.2f);
        }
    }

    private System.Collections.IEnumerator MoveSequence(List<Vector3> path, Vector2Int finalGridPos)
    {
        isMoving = true;

        // Di chuyển qua các điểm Path đã tính toán trong không gian World
        Tween moveTween = transform.DOPath(path.ToArray(), moveSpeed)
            .SetSpeedBased()
            .SetEase(Ease.Linear);

        // Nếu bạn muốn nhân vật luôn xoay mặt về hướng Grid (nếu Grid xoay ngang)
        // transform.DORotateQuaternion(gridSystem.transform.rotation, 0.3f);

        yield return moveTween.WaitForCompletion();

        currentGridPos = finalGridPos;
        isMoving = false;
        gridSystem.SetGridCanMove(currentGridPos.x, currentGridPos.y, false);
    }

    // --- HÀM QUAN TRỌNG: Quy đổi chuẩn theo Grid bị xoay/di chuyển ---
    private Vector2Int WorldToGridPos(Vector3 worldPos)
    {
        // Chuyển vị trí từ World Space về Local Space của Grid
        Vector3 localPos = gridSystem.transform.InverseTransformPoint(worldPos);

        // Tính toán chỉ số x, y dựa trên cellSize trong không gian Local
        int x = Mathf.RoundToInt(localPos.x / gridSystem.cellSize);
        int y = Mathf.RoundToInt(localPos.z / gridSystem.cellSize);

        return new Vector2Int(x, y);
    }

    #region User Interact
    // --- SỰ KIỆN CLICK ---
    private void OnMouseDown()
    {
        OnClick();
    }

    void OnClick()
    {
        if(!IsCanMoveState()) //tmp, sau này chỉ can check current state
            return;
        
        MoveToNearestTarget();
    }
    #endregion
}