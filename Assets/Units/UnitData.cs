using UnityEngine;

[CreateAssetMenu(fileName = "NewUnit", menuName = "AutoBattler/Unit Data")]
public class UnitData : ScriptableObject
{
    [Header("Tozsamosc")]
    public string unitName = "Jednostka";
    public int goldCost = 1;        
    public int tierRequired = 1;   
    public Sprite sprite;

    [Header("Tank / Aggro")]
    public bool isTank = false;

    [Range(1f, 10f)]
    public float aggroWeight = 1f;

    [Header("Statystyki Walki")]
    public float maxHealth = 100f;
    public float attackDamage = 20f;
    public float attackSpeed = 1f;
    public float attackRange = 1f;
    [Range(0f, 75f)]
    public float armor = 0f;

    [Header("Ruch")]

    public float moveSpeed = 3f;

    [Header("Cechy (Traits)")]
    public TraitData[] traits;
}
