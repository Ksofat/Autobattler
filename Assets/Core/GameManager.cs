using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public enum GameState
{
    Preparation,
    Battle,
    BattleResult,
    GameOver,
    Victory
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Referencje managerow")]
    public GridManager    gridManager;
    public BattleManager  battleManager;
    public WaveManager    waveManager;
    public ShopManager    shopManager;
    public PlayerData     playerData;
    public TraitManager   traitManager;
    public GameUI         gameUI;

    [Header("Prefab jednostki gracza")]
    public GameObject playerUnitPrefab;

    [Header("Czas fazy przygotowania (sekundy)")]
    public float prepDuration = 45f;

    public GameState CurrentState { get; private set; }

    private float prepTimer;
    private bool  timerActive;

    private readonly Dictionary<Unit, Vector2Int> savedPositions = new Dictionary<Unit, Vector2Int>();


    void Awake() => Instance = this;

    void Start()
    {
        battleManager.OnBattleEnd += HandleBattleEnd;
        EnterPreparation();
    }

    void Update()
    {
        if (!timerActive || CurrentState != GameState.Preparation) return;
        prepTimer -= Time.deltaTime;
        gameUI?.UpdatePrepTimer(prepTimer);
        if (prepTimer <= 0f) StartBattle();
    }


    private void EnterPreparation()
    {
        CurrentState = GameState.Preparation;
        int waveNumber = waveManager.CurrentWaveIndex + 1;

        playerData.SetLevelFromWave(waveNumber);

        if (waveManager.CurrentWaveIndex > 0)
        {
            playerData.GrantRoundIncome(waveNumber);
            var lastWave = waveManager.waves[waveManager.CurrentWaveIndex - 1];
            playerData.AddGold(lastWave.goldReward);
        }

        shopManager.GenerateShop(playerData.Level);
        traitManager.RefreshBonuses();
        FindObjectOfType<TraitPanel>()?.Refresh();

        prepTimer   = prepDuration;
        timerActive = true;

        gameUI?.OnEnterPreparation(waveNumber, waveManager.TotalWaves, prepDuration);
        FindObjectOfType<ShopUI>()?.SetWaveLabel(waveNumber, waveManager.TotalWaves);
        FindObjectOfType<ShopUI>()?.SetShopVisible(true);
    }

    public void StartBattle()
    {
        if (CurrentState != GameState.Preparation) return;

        timerActive  = false;
        CurrentState = GameState.Battle;

        SavePlayerPositions();

        waveManager.SpawnCurrentWave();
        traitManager.RefreshBonuses();
        FindObjectOfType<TraitPanel>()?.Refresh();
        battleManager.StartBattle();

        gameUI?.OnEnterBattle(waveManager.CurrentWaveIndex + 1);
        FindObjectOfType<ShopUI>()?.SetShopVisible(false);
    }

    private void HandleBattleEnd(bool playerWon)
    {
        StartCoroutine(BattleEndSequence(playerWon));
    }

    private IEnumerator BattleEndSequence(bool playerWon)
    {
        CurrentState = GameState.BattleResult;
        gameUI?.OnBattleResult(playerWon);

        yield return new WaitForSeconds(2f);

        if (!playerWon)
        {
            CurrentState = GameState.GameOver;
            gameUI?.OnGameOver();
            yield break;
        }

        yield return StartCoroutine(RestorePlayerUnits());

        waveManager.AdvanceWave();

        if (!waveManager.HasMoreWaves)
        {
            CurrentState = GameState.Victory;
            gameUI?.OnVictory();
            yield break;
        }

        EnterPreparation();
    }

    private void SavePlayerPositions()
    {
        savedPositions.Clear();

        foreach (var cell in gridManager.GetPlayerCells())
        {
            if (cell.IsOccupied && cell.occupyingUnit != null
                && cell.occupyingUnit.team == UnitTeam.Player)
            {
                savedPositions[cell.occupyingUnit] = new Vector2Int(cell.col, cell.row);
            }
        }

        Debug.Log($"[GameManager] Zapisano pozycje {savedPositions.Count} jednostek gracza.");
    }


    private IEnumerator RestorePlayerUnits()
    {
        foreach (var cell in gridManager.GetPlayerCells())
            if (cell.IsOccupied && cell.occupyingUnit?.team == UnitTeam.Player)
                cell.RemoveUnit();

        foreach (var kvp in savedPositions)
        {
            Unit unit = kvp.Key;
            Vector2Int savedPos = kvp.Value;

            if (unit == null || !unit.IsAlive) continue;

            GridCell targetCell = gridManager.GetCell(savedPos);
            if (targetCell == null) continue;

            targetCell.PlaceUnit(unit);
            unit.transform.position = targetCell.transform.position;
            unit.SetState(UnitState.Idle);

            unit.currentHealth = unit.TotalMaxHealth;
        }

        savedPositions.Clear();
        Debug.Log("[GameManager] Jednostki gracza przywrócone na miejsca.");

        yield return null;
    }


    public bool PlaceUnitFromBench(UnitData unitData, GridCell targetCell)
    {
        if (CurrentState != GameState.Preparation)
        { gameUI?.ShowMessage("Tylko w fazie przygotowania!", 1.5f); return false; }

        if (!targetCell.isPlayerSide)
        { gameUI?.ShowMessage("Tylko twoja polowa planszy!", 1.5f); return false; }

        if (targetCell.IsOccupied)
        { gameUI?.ShowMessage("To pole jest zajete!", 1.5f); return false; }

        if (!playerData.CanPlaceMoreUnits())
        { gameUI?.ShowMessage($"Limit: {playerData.MaxUnitsOnBoard} jednostek (Poziom {playerData.Level})", 2f); return false; }

        if (playerUnitPrefab == null)
        { Debug.LogError("[GameManager] playerUnitPrefab nie przypisany!"); return false; }

        Vector3 pos   = targetCell.transform.position;
        pos.z         = 0f;
        GameObject go = Instantiate(playerUnitPrefab, pos, Quaternion.identity);
        go.name       = $"Player_{unitData.unitName}";

        Unit unit = go.GetComponent<Unit>() ?? go.AddComponent<Unit>();
        unit.Initialize(unitData, UnitTeam.Player);
        targetCell.PlaceUnit(unit);

        playerData.RemoveFromBench(unitData);
        traitManager.RefreshBonuses();
        FindObjectOfType<TraitPanel>()?.Refresh();

        return true;
    }

    public bool ReturnUnitToBench(GridCell cell)
    {
        if (CurrentState != GameState.Preparation) return false;
        if (!cell.IsOccupied) return false;

        Unit unit = cell.occupyingUnit;
        cell.RemoveUnit();
        playerData.AddToBench(unit.data);
        Destroy(unit.gameObject);

        traitManager.RefreshBonuses();
        FindObjectOfType<TraitPanel>()?.Refresh();
        FindObjectOfType<ShopUI>()?.RefreshShop();
        return true;
    }

    public void RestartGame()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }
}