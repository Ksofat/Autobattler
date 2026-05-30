using UnityEngine;
using System.Collections.Generic;


[CreateAssetMenu(fileName = "NewTrait", menuName = "AutoBattler/Trait Data")]
public class TraitData : ScriptableObject
{
    [Header("Identyfikacja")]
    public string traitName = "Trait";
    [TextArea(2, 4)]
    public string description = "Opis cechy...";
    public Sprite icon;

    [Header("Jednostki tworzace trait")]
    [Tooltip("Przeciagnij tutaj UnitData ktore naleza do tego traitu " +
             "Liczy sie ile z nich stoi JEDNOCZESNIE na planszy")]
    public List<UnitData> requiredUnits = new List<UnitData>();

    [Header("Progi aktywacji i bonusy")]
    public List<TraitThreshold> thresholds = new List<TraitThreshold>();

    //Dane dla TraitManager 


    public int CountActiveUnits(List<Unit> boardUnits)
    {
        int count = 0;
        foreach (var unit in boardUnits)
        {
            if (unit == null || !unit.IsAlive) continue;
            if (requiredUnits.Contains(unit.data)) count++;
        }
        return count;
    }

  
    public TraitThreshold GetActiveThreshold(int activeCount)
    {
        TraitThreshold best = null;
        foreach (var t in thresholds)
            if (activeCount >= t.unitsRequired) best = t;
        return best;
    }


    public int GetNextThreshold(int activeCount)
    {
        foreach (var t in thresholds)
            if (activeCount < t.unitsRequired) return t.unitsRequired;
        return -1; 
    }
}


[System.Serializable]
public class TraitThreshold
{
    [Tooltip("Ile jednostek z traitu musi byc na planszy by aktywowac ten prog")]
    public int unitsRequired = 2;

    [Tooltip("Opis wyswietlany w UI")]
    public string bonusDescription = "";

    [Header("Bonusy procentowe (wartosci dodatnie = buff, ujemne = debuff)")]

    [Tooltip("Bonus do obrazen ataku w %")]
    public float dmgPercent      = 0f;

    [Tooltip("Bonus do max HP w %")]
    public float hpPercent       = 0f;

    [Tooltip("Bonus do armoru w % ")]
    public float armorFlat       = 0f;  

    [Tooltip("Bonus do szybkosci ataku w % ")]
    public float atkSpdPercent   = 0f;

    [Tooltip("Bonus do szybkosci ruchu w % ")]
    public float moveSpdPercent  = 0f;

    [Header("Zastosowanie bonusu")]
    [Tooltip("True = bonus dostaja TYLKO jednostki z tego traitu\n" +
             "False = bonus dostaja WSZYSTKIE jednostki gracza na planszy")]
    public bool onlyTraitUnits = true;
}