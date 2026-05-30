using UnityEngine;
using System.Collections.Generic;


[System.Serializable]
public class WaveData
{
    public string waveName = "Fala";
    [Tooltip("Jednostki wroga spawnowane w tej fali")]
    public List<UnitData> enemyUnits = new List<UnitData>();
    [Tooltip("Zloto przyznane graczowi po wygraniu fali")]
    public int goldReward = 5;
}


public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance;

    [Header("Fale")]
    public List<WaveData> waves = new List<WaveData>();

    [Header("Prefab jednostki")]
    [Tooltip("Prefab z komponentami Unit + SpriteRenderer")]
    public GameObject unitPrefab;

    public int CurrentWaveIndex { get; private set; } = 0;
    public int TotalWaves       => waves.Count;
    public bool HasMoreWaves    => CurrentWaveIndex < waves.Count;

    public WaveData CurrentWaveData
        => HasMoreWaves ? waves[CurrentWaveIndex] : null;

    void Awake() => Instance = this;


    public void SpawnCurrentWave()
    {
        if (!HasMoreWaves)
        {
            Debug.LogWarning("[WaveManager] Brak wiecej fal!");
            return;
        }

        WaveData wave = waves[CurrentWaveIndex];
        Debug.Log($"[WaveManager] Spawnuje {wave.waveName} ({wave.enemyUnits.Count} wrogow)");
        
        BattleManager.Instance.ClearAll();
        
        foreach (var cell in GridManager.Instance.GetPlayerCells())
            if (cell.occupyingUnit != null)
                BattleManager.Instance.RegisterUnit(cell.occupyingUnit);
        
        List<GridCell> enemyCells = GetShuffledEnemyCells();
        int spawnIndex = 0;

        foreach (UnitData unitData in wave.enemyUnits)
        {
            if (unitData == null) continue;
            if (spawnIndex >= enemyCells.Count)
            {
                Debug.LogWarning("[WaveManager] Za duzo wrogow! Brak miejsca na siatce.");
                break;
            }

            SpawnEnemy(unitData, enemyCells[spawnIndex++]);
        }
    }

    private void SpawnEnemy(UnitData data, GridCell cell)
    {
        if (unitPrefab == null)
        {
            Debug.LogError("[WaveManager] unitPrefab nie jest przypisany!");
            return;
        }

        Vector3 spawnPos = GridManager.Instance.GridToWorld(cell.col, cell.row);
        GameObject go    = Instantiate(unitPrefab, spawnPos, Quaternion.identity);
        go.name          = $"Enemy_{data.unitName}";

        Unit unit = go.GetComponent<Unit>();
        if (unit == null) unit = go.AddComponent<Unit>();

        unit.Initialize(data, UnitTeam.Enemy);
        cell.PlaceUnit(unit);

        BattleManager.Instance.RegisterUnit(unit);
    }
    

    public void AdvanceWave()
    {
        CurrentWaveIndex++;
        Debug.Log($"[WaveManager] Przechodzimy do fali {CurrentWaveIndex + 1}/{TotalWaves}");
    }
    

    private List<GridCell> GetShuffledEnemyCells()
    {
        List<GridCell> cells = GridManager.Instance.GetEnemyCells();
        
        for (int i = cells.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (cells[i], cells[j]) = (cells[j], cells[i]);
        }

        return cells;
    }
}
