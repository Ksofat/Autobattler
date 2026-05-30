using UnityEngine;
using System.Collections.Generic;
using System.Linq;


public class TraitManager : MonoBehaviour
{
    public static TraitManager Instance;

    [Header("Wszystkie traity w grze")]
    [Tooltip("Przeciagnij tu wszystkie TraitData ScriptableObjecty")]
    public List<TraitData> allTraits = new List<TraitData>();

    void Awake() => Instance = this;


    public void RefreshBonuses()
    {
        List<Unit> boardUnits = GetBoardUnits();


        ResetBonuses(boardUnits);


        foreach (var trait in allTraits)
        {
            if (trait == null) continue;

            int activeCount = trait.CountActiveUnits(boardUnits);
            TraitThreshold threshold = trait.GetActiveThreshold(activeCount);

            if (threshold == null) continue; 

            ApplyThresholdBonuses(trait, threshold, boardUnits);

            Debug.Log($"[Traits] '{trait.traitName}' aktywny ({activeCount}/{threshold.unitsRequired}+): " +
                      $"{threshold.bonusDescription}");
        }
    }

    private void ApplyThresholdBonuses(TraitData trait, TraitThreshold t, List<Unit> boardUnits)
    {

        List<Unit> targets = t.onlyTraitUnits
            ? boardUnits.Where(u => trait.requiredUnits.Contains(u.data)).ToList()
            : boardUnits;

        foreach (var unit in targets)
        {
            if (unit == null || !unit.IsAlive) continue;

            if (t.dmgPercent != 0f)
                unit.bonusAttackDamage += unit.data.attackDamage * (t.dmgPercent / 100f);

   
            if (t.hpPercent != 0f)
            {
                float bonusHp = unit.data.maxHealth * (t.hpPercent / 100f);
                unit.bonusMaxHealth  += bonusHp;
                unit.currentHealth   += bonusHp; 
            }


            if (t.armorFlat != 0f)
                unit.bonusArmor += t.armorFlat;


            if (t.atkSpdPercent != 0f)
                unit.bonusAttackSpeed += unit.data.attackSpeed * (t.atkSpdPercent / 100f);


            if (t.moveSpdPercent != 0f)
                unit.bonusMoveSpeed += unit.data.moveSpeed * (t.moveSpdPercent / 100f);
        }
    }

    private void ResetBonuses(List<Unit> units)
    {
        foreach (var unit in units)
        {
            if (unit == null) continue;
            unit.bonusAttackDamage = 0f;
            unit.bonusMaxHealth    = 0f;
            unit.bonusArmor        = 0f;
            unit.bonusAttackSpeed  = 0f;
            unit.bonusMoveSpeed    = 0f;
        }
    }


    public struct TraitStatus
    {
        public TraitData  trait;
        public int        activeCount;   
        public int        totalPossible; 
        public int        nextThreshold; 
        public bool       isActive;
        public string     activeBonusDesc;
    }

    public List<TraitStatus> GetAllTraitStatuses()
    {
        List<Unit> boardUnits = GetBoardUnits();
        var result = new List<TraitStatus>();

        foreach (var trait in allTraits)
        {
            if (trait == null || trait.requiredUnits.Count == 0) continue;

            int active = trait.CountActiveUnits(boardUnits);
            if (active == 0) continue; 

            TraitThreshold activeThresh = trait.GetActiveThreshold(active);

            result.Add(new TraitStatus
            {
                trait          = trait,
                activeCount    = active,
                totalPossible  = trait.requiredUnits.Count,
                nextThreshold  = trait.GetNextThreshold(active),
                isActive       = activeThresh != null,
                activeBonusDesc= activeThresh?.bonusDescription ?? ""
            });
        }

        return result.OrderByDescending(s => s.isActive)
                     .ThenByDescending(s => s.activeCount)
                     .ToList();
    }



    private List<Unit> GetBoardUnits()
    {
        return GridManager.Instance
            .GetPlayerCells()
            .Where(c => c.IsOccupied && c.occupyingUnit != null)
            .Select(c => c.occupyingUnit)
            .ToList();
    }
}