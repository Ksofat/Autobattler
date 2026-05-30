using UnityEngine;


public class GridDragDrop : MonoBehaviour
{
    public static GridDragDrop Instance;

    private Camera mainCam;

    void Awake()
    {
        Instance = this;
        mainCam  = Camera.main;
    }

    void Update()
    {
        if (mainCam == null) mainCam = Camera.main;
        if (!Input.GetMouseButtonDown(0)) return;
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.CurrentState != GameState.Preparation) return;

        GridCell cell = GetCellUnderMouse();
        if (cell == null) return;

        HandleCellClick(cell);
    }
    

    private GridCell GetCellUnderMouse()
    {
        GridManager gm = GridManager.Instance;
        if (gm == null) return null;
        
        Vector3 mouseScreen = Input.mousePosition;
        mouseScreen.z = Mathf.Abs(mainCam.transform.position.z);
        Vector3 worldPos = mainCam.ScreenToWorldPoint(mouseScreen);
        worldPos.z = 0f;

 
        Vector3 gridOrigin = gm.transform.position;
        float cellSize     = gm.cellSize;

        float localX = worldPos.x - gridOrigin.x;
        float localY = worldPos.y - gridOrigin.y;
        
        int col = Mathf.RoundToInt(localX / cellSize);
        int row = Mathf.RoundToInt(localY / cellSize);
        
        float tolerance = cellSize * 0.45f;
        float snapX     = col * cellSize;
        float snapY     = row * cellSize;

        if (Mathf.Abs(localX - snapX) > tolerance) return null;
        if (Mathf.Abs(localY - snapY) > tolerance) return null;

        return gm.GetCell(col, row);
    }

    

    private void HandleCellClick(GridCell cell)
    {
        if (ShopUI.Instance != null && ShopUI.Instance.HasSelectedUnit)
        {
            if (!cell.isPlayerSide)
            {
                FindObjectOfType<GameUI>()?.ShowMessage("Tylko twoja polowa planszy!", 1.5f);
                return;
            }
            ShopUI.Instance.TryPlaceSelectedUnit(cell);
            return;
        }
        
        if (cell.IsOccupied && cell.occupyingUnit.team == UnitTeam.Player)
        {
            bool ok = GameManager.Instance.ReturnUnitToBench(cell);
            if (ok) FindObjectOfType<GameUI>()?.ShowMessage("Jednostka wrocila na lawke", 1f);
        }
    }
}