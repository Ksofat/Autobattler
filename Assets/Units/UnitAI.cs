using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;


public class UnitAI : MonoBehaviour
{

    private const float TANK_AGGRO_THRESHOLD = 5f;

    private Unit unit;
    private bool isRunning;
    private Coroutine aiCoroutine;
    
    public void Initialize(Unit u) => unit = u;

    public void StartAI()
    {
        isRunning = true;
        aiCoroutine = StartCoroutine(AILoop());
    }

    public void StopAI()
    {
        isRunning = false;
        if (aiCoroutine != null)
        {
            StopCoroutine(aiCoroutine);
            aiCoroutine = null;
        }
    }
    
    private IEnumerator AILoop()
    {
        while (isRunning && unit.IsAlive)
        {
            yield return StartCoroutine(AITick());
        }
    }

    private IEnumerator AITick()
    {
        List<Unit> enemies = GetLivingEnemies();

        if (enemies.Count == 0)
        {
            yield return new WaitForSeconds(0.25f);
            yield break;
        }
        
        Unit target = SelectTarget(enemies);

        if (target == null)
        {
            yield return new WaitForSeconds(0.25f);
            yield break;
        }

        float distToTarget = GridManager.Instance.GridDistance(unit.gridPos, target.gridPos);

        if (distToTarget <= unit.data.attackRange)
        {
            yield return StartCoroutine(unit.PerformAttack(target));
            float cooldown = Mathf.Max(0.1f, 1f / unit.TotalAttackSpeed);
            yield return new WaitForSeconds(cooldown);
        }
        else
        {
            List<Vector2Int> path = GridManager.Instance.FindPath(unit.gridPos, target.gridPos, unit);

            if (path != null && path.Count > 0)
            {
                Vector2Int nextStep = path[0];
                GridCell nextCell   = GridManager.Instance.GetCell(nextStep);
                
                if (nextCell != null && (!nextCell.IsOccupied || nextCell.occupyingUnit == target))
                {
                    yield return StartCoroutine(unit.MoveTo(nextStep));
                }
                else
                {
                    yield return new WaitForSeconds(0.2f);
                }
            }
            else
            {
                yield return new WaitForSeconds(0.35f);
            }
        }
    }
    

    private Unit SelectTarget(List<Unit> enemies)
    {
        var tanks    = enemies.Where(e => e.data.isTank).ToList();
        var nonTanks = enemies.Where(e => !e.data.isTank).ToList();
        
        if (tanks.Count == 0)
            return GetNearestReachable(enemies);
        
        Unit bestTank = GetNearestReachable(tanks);

        if (bestTank == null)
        {
            Unit fallback = GetNearestReachable(nonTanks.Count > 0 ? nonTanks : enemies);
            return fallback;
        }

        float distToTank = GridManager.Instance.GridDistance(unit.gridPos, bestTank.gridPos);
        
        if (distToTank <= TANK_AGGRO_THRESHOLD)
        {
            if (unit.data.attackRange <= 1.5f)
            {
                bool canReachTank = GridManager.Instance.HasPath(unit.gridPos, bestTank.gridPos, unit);

                if (canReachTank)
                {
                    return bestTank;
                }
                else
                {
                    Unit nearest = GetNearestReachable(enemies);
                    return nearest ?? bestTank;
                }
            }
            else
            {
                return bestTank;
            }
        }
        else
        {

            float effectiveTankDist = distToTank / bestTank.data.aggroWeight;

            if (nonTanks.Count > 0)
            {
                Unit nearestNonTank = GetNearestReachable(nonTanks);

                if (nearestNonTank != null)
                {
                    float distNonTank = GridManager.Instance.GridDistance(unit.gridPos, nearestNonTank.gridPos);
                    
                    return effectiveTankDist <= distNonTank ? bestTank : nearestNonTank;
                }
            }

            return bestTank; 
        }
    }
    
    private Unit GetNearestReachable(List<Unit> candidates)
    {
        Unit  best      = null;
        float bestDist  = float.MaxValue;
        bool  isMelee   = unit.data.attackRange <= 1.5f;

        foreach (Unit candidate in candidates)
        {
            if (!candidate.IsAlive) continue;

            float dist = GridManager.Instance.GridDistance(unit.gridPos, candidate.gridPos);

            if (dist >= bestDist) continue;
            
            if (!isMelee)
            {
                bestDist = dist;
                best     = candidate;
                continue;
            }

            if (GridManager.Instance.HasPath(unit.gridPos, candidate.gridPos, unit))
            {
                bestDist = dist;
                best     = candidate;
            }
        }

        return best;
    }

    private List<Unit> GetLivingEnemies()
    {
        UnitTeam enemyTeam = unit.team == UnitTeam.Player ? UnitTeam.Enemy : UnitTeam.Player;
        return BattleManager.Instance
            .GetUnits(enemyTeam)
            .Where(u => u != null && u.IsAlive)
            .ToList();
    }
}
