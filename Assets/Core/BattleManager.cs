using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public enum BattlePhase { Preparation, Battle, Result }


public class BattleManager : MonoBehaviour
{
    public static BattleManager Instance;

    private readonly List<Unit> playerUnits = new List<Unit>();
    private readonly List<Unit> enemyUnits  = new List<Unit>();

    public BattlePhase CurrentPhase { get; private set; } = BattlePhase.Preparation;
    
    public event System.Action<bool> OnBattleEnd;

    void Awake() => Instance = this;
    

    public void RegisterUnit(Unit unit)
    {
        if (unit.team == UnitTeam.Player) playerUnits.Add(unit);
        else                              enemyUnits.Add(unit);

        unit.OnDeath += OnUnitDied;
    }


    public void ClearAll()
    {
        foreach (var u in playerUnits) if (u != null) u.OnDeath -= OnUnitDied;
        foreach (var u in enemyUnits)  if (u != null) u.OnDeath -= OnUnitDied;

        playerUnits.Clear();
        enemyUnits.Clear();
        CurrentPhase = BattlePhase.Preparation;
    }

    public List<Unit> GetUnits(UnitTeam team)
        => team == UnitTeam.Player ? playerUnits : enemyUnits;
    

    public void StartBattle()
    {
        CurrentPhase = BattlePhase.Battle;

        foreach (var u in playerUnits) if (u != null && u.IsAlive) u.StartBattle();
        foreach (var u in enemyUnits)  if (u != null && u.IsAlive) u.StartBattle();

        StartCoroutine(WinConditionLoop());
    }

    private void StopAllUnits()
    {
        foreach (var u in playerUnits) if (u != null) u.StopBattle();
        foreach (var u in enemyUnits)  if (u != null) u.StopBattle();
    }

    private IEnumerator WinConditionLoop()
    {
        yield return new WaitForSeconds(0.5f);

        while (CurrentPhase == BattlePhase.Battle)
        {
            yield return new WaitForSeconds(0.4f);

            bool playerAlive = playerUnits.Any(u => u != null && u.IsAlive);
            bool enemyAlive  = enemyUnits.Any(u => u != null && u.IsAlive);

            if (!playerAlive || !enemyAlive)
            {
                FinishBattle(playerAlive);
                yield break;
            }
        }
    }

    private void FinishBattle(bool playerWon)
    {
        CurrentPhase = BattlePhase.Result;
        StopAllUnits();
        OnBattleEnd?.Invoke(playerWon);
    }

    private void OnUnitDied(Unit unit)
    {
        Debug.Log($"[Battle] {unit.data?.unitName} ({unit.team}) padl.");
    }
    

    public int AliveCount(UnitTeam team)
        => GetUnits(team).Count(u => u != null && u.IsAlive);
}
