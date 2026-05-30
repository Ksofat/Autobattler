using UnityEngine;
using System.Collections.Generic;

public class PlayerData : MonoBehaviour
{
    public static PlayerData Instance;

    [Header("Poczatkowe wartosci")]
    public int startingGold  = 8;
    public int maxBenchSize  = 9;

    [Header("Sloty na planszy wg poziomu")]
    [Tooltip("unitSlotsByLevel[i] = maks. jednostek na planszy przy poziomie i+1")]
    public int[] unitSlotsByLevel = { 1, 2, 3, 4, 5, 6, 7, 8, 9 };

    [Header("Dochod bazy")]
    public int baseIncomePerRound = 5;
    public int incomePerWave      = 1; 


    public int Gold  { get; private set; }
    public int Level { get; private set; } = 1;

    private readonly List<UnitData> bench = new List<UnitData>();
    
    public event System.Action OnGoldChanged;
    public event System.Action OnLevelChanged;
    public event System.Action OnBenchChanged;

    void Awake()
    {
        Instance = this;
        Gold = startingGold;
    }
    

    public void AddGold(int amount)
    {
        Gold += amount;
        OnGoldChanged?.Invoke();
    }

    public bool SpendGold(int amount)
    {
        if (Gold < amount) return false;
        Gold -= amount;
        OnGoldChanged?.Invoke();
        return true;
    }

    public bool CanAfford(int amount) => Gold >= amount;
    
    public void GrantRoundIncome(int waveNumber)
    {
        int income = baseIncomePerRound + waveNumber * incomePerWave;
        AddGold(income);
        Debug.Log($"[PlayerData] Dochod za fale {waveNumber}: +{income} zlota (lacznie: {Gold})");
    }
    


    public void SetLevelFromWave(int waveNumber)
    {
        Level = Mathf.Clamp(waveNumber, 1, unitSlotsByLevel.Length);
        OnLevelChanged?.Invoke();
        Debug.Log($"[PlayerData] Poziom gracza: {Level} (maks. {MaxUnitsOnBoard} jednostek na planszy)");
    }
    
    public int MaxUnitsOnBoard
    {
        get
        {
            int idx = Mathf.Clamp(Level - 1, 0, unitSlotsByLevel.Length - 1);
            return unitSlotsByLevel[idx];
        }
    }
    

    public bool HasBenchSpace() => bench.Count < maxBenchSize;

    public bool AddToBench(UnitData unit)
    {
        if (!HasBenchSpace()) return false;
        bench.Add(unit);
        OnBenchChanged?.Invoke();
        return true;
    }

    public void RemoveFromBench(UnitData unit)
    {
        bench.Remove(unit);
        OnBenchChanged?.Invoke();
    }

    public IReadOnlyList<UnitData> GetBench() => bench;
    

    public int BoardUnitsCount()
    {
        int count = 0;
        foreach (var cell in GridManager.Instance.GetPlayerCells())
            if (cell.IsOccupied) count++;
        return count;
    }

    public bool CanPlaceMoreUnits() => BoardUnitsCount() < MaxUnitsOnBoard;
}
