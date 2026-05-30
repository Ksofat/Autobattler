using UnityEngine;
using System.Collections.Generic;
using System.Linq;


public class ShopManager : MonoBehaviour
{
    public static ShopManager Instance;

    [Header("Konfiguracja sklepu")]
    [Tooltip("Wszystkie dostepne jednostki w grze")]
    public List<UnitData> globalUnitPool = new List<UnitData>();

    [Tooltip("Liczba slotow w sklepie")]
    public int shopSlots = 5;

    [Tooltip("Koszt odswiezenia sklepu")]
    public int refreshCost = 2;
    
    private readonly List<UnitData> currentOffers = new List<UnitData>();
    
    public event System.Action OnShopChanged;

    void Awake() => Instance = this;

    //Generowanie ofert
    public void GenerateShop(int playerLevel)
    {
        currentOffers.Clear();

        List<UnitData> pool = BuildWeightedPool(playerLevel);

        if (pool.Count == 0)
        {
            Debug.LogWarning("[ShopManager] Pula jednostek jest pusta!");
            return;
        }

        for (int i = 0; i < shopSlots; i++)
        {
            UnitData pick = pool[Random.Range(0, pool.Count)];
            currentOffers.Add(pick);
        }

        OnShopChanged?.Invoke();
    }



    private List<UnitData> BuildWeightedPool(int playerLevel)
    {
        var pool = new List<UnitData>();

        foreach (UnitData unit in globalUnitPool)
        {
            if (unit == null) continue;

            int weight = GetUnitWeight(unit.goldCost, playerLevel);

            for (int i = 0; i < weight; i++)
                pool.Add(unit);
        }

        return pool;
    }

    private int GetUnitWeight(int tier, int playerLevel)
    {
        return playerLevel switch
        {
            1 => tier == 1 ? 100 : 0,
            
            2 => tier switch
            {
                1 => 85,
                2 => 15,
                _ => 0
            },
            
            3 => tier switch
            {
                1 => 65,
                2 => 30,
                3 => 5,
                _ => 0
            },
            
            4 => tier switch
            {
                1 => 45,
                2 => 40,
                3 => 14,
                4 => 1,  
                _ => 0
            },
            
            >= 5 => tier switch
            {
                1 => 35,
                2 => 42,
                3 => 20,
                4 => 3,  
                _ => 0
            },

            _ => 0
        };
    }
    

    public bool TryBuy(int slotIndex, out UnitData purchased)
    {
        purchased = null;

        if (slotIndex < 0 || slotIndex >= currentOffers.Count) return false;

        UnitData unit = currentOffers[slotIndex];
        if (unit == null) return false;

        if (!PlayerData.Instance.CanAfford(unit.goldCost))
        {
            Debug.Log("[ShopManager] Za malo zlota.");
            return false;
        }

        if (!PlayerData.Instance.HasBenchSpace())
        {
            Debug.Log("[ShopManager] Brak miejsca na lawce.");
            return false;
        }

        PlayerData.Instance.SpendGold(unit.goldCost);
        PlayerData.Instance.AddToBench(unit);

        currentOffers[slotIndex] = null; 
        purchased = unit;

        OnShopChanged?.Invoke();
        return true;
    }
    
    public bool TryRefresh(int playerLevel)
    {
        if (!PlayerData.Instance.SpendGold(refreshCost))
        {
            return false;
        }

        GenerateShop(playerLevel);
        return true;
    }
    

    public IReadOnlyList<UnitData> CurrentOffers => currentOffers;

    public UnitData GetOffer(int index)
        => (index >= 0 && index < currentOffers.Count) ? currentOffers[index] : null;
}
