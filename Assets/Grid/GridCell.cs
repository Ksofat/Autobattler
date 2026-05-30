using UnityEngine;


public class GridCell : MonoBehaviour
{
    [Header("Pozycja")]
    public int col;
    public int row;
    public bool isPlayerSide;


    public Unit occupyingUnit;

    private SpriteRenderer sr;
    private Color baseColor;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) baseColor = sr.color;
    }

 
    public void SetHighlight(bool on)
    {
        if (sr == null) return;
        sr.color = on ? new Color(1f, 1f, 0.3f, 0.7f) : baseColor;
    }

    public void SetBaseColor(Color color)
    {
        baseColor = color;
        if (sr != null) sr.color = color;
    }


    public void PlaceUnit(Unit unit)
    {
        occupyingUnit = unit;
        if (unit != null)
            unit.gridPos = new Vector2Int(col, row);
    }

    public void RemoveUnit()
    {
        occupyingUnit = null;
    }

    public bool IsOccupied => occupyingUnit != null;

    public Vector2Int GridPos => new Vector2Int(col, row);
}
