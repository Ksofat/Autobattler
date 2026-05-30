using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class ShopUI : MonoBehaviour
{
    public static ShopUI Instance;

    private static readonly Color COL_PANEL      = new Color(0.08f, 0.08f, 0.13f, 0.97f);
    private static readonly Color COL_SLOT_BUY   = new Color(0.13f, 0.38f, 0.13f, 1f);
    private static readonly Color COL_SLOT_CANT  = new Color(0.33f, 0.18f, 0.18f, 1f);
    private static readonly Color COL_SLOT_SOLD  = new Color(0.10f, 0.10f, 0.10f, 1f);
    private static readonly Color COL_BENCH_SLOT = new Color(0.18f, 0.28f, 0.42f, 1f);
    private static readonly Color COL_BENCH_SEL  = new Color(0.25f, 0.55f, 0.90f, 1f);
    private static readonly Color COL_REFRESH    = new Color(0.18f, 0.42f, 0.62f, 1f);
    private static readonly Color COL_START      = new Color(0.13f, 0.52f, 0.18f, 1f);
    private static readonly Color COL_GOLD       = new Color(1f, 0.85f, 0.2f);
    private static readonly Color COL_TEXT       = Color.white;

    private const float PANEL_W = 210f;

    private Canvas rootCanvas;
    private GameObject leftPanel;

    private readonly List<GameObject> shopSlotGOs  = new List<GameObject>();
    private readonly List<GameObject> benchSlotGOs = new List<GameObject>();

    private TextMeshProUGUI goldLabel;
    private TextMeshProUGUI levelLabel;
    private TextMeshProUGUI waveLabel;

    private UnitData selectedBenchUnit = null;
    private int      selectedBenchIdx  = -1;
    private float    benchStartY       = 0.5f;


    void Awake() => Instance = this;

    void Start()
    {
        rootCanvas = FindObjectOfType<Canvas>();
        if (rootCanvas == null) { Debug.LogError("[ShopUI] Brak Canvas!"); return; }

        BuildPanel();

        ShopManager.Instance.OnShopChanged += RefreshShop;
        PlayerData.Instance.OnGoldChanged  += RefreshShop;
        PlayerData.Instance.OnBenchChanged += RefreshBench;

        RefreshShop();
        RefreshBench();
    }


    //  BUDOWANIE

    void BuildPanel()
    {
        // Caly lewy panel
        leftPanel = NewGO("LeftPanel", rootCanvas.transform);
        SetImg(leftPanel, COL_PANEL);
        var rt = leftPanel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 0);
        rt.anchorMax = new Vector2(0, 1);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = new Vector2(PANEL_W, 0);

        float y = 1f; // pozycja w anchor (0=dol, 1=gora)

        // Info
        y = AddSection(y, 0.13f, new Color(0.05f, 0.05f, 0.10f, 1f), out var infoSec);
        goldLabel  = AddTMPLeft("Zloto: 8G",   infoSec, new Vector2(0.05f,0.65f), new Vector2(0.95f,0.97f), 15, COL_GOLD);
        levelLabel = AddTMPLeft("Poziom: 1",   infoSec, new Vector2(0.05f,0.34f), new Vector2(0.95f,0.65f), 12, new Color(0.8f,0.8f,1f));
        waveLabel  = AddTMPLeft("Fala: 1/5",   infoSec, new Vector2(0.05f,0.03f), new Vector2(0.95f,0.34f), 12, new Color(0.7f,1f,0.7f));

        //Sklep header
        y = AddSection(y, 0.04f, new Color(0.10f, 0.20f, 0.10f, 1f), out var shopHdr);
        Lbl(shopHdr, "▼ SKLEP", COL_GOLD, 12, FontStyles.Bold);

        //Sklep sloty
        int slotCount = ShopManager.Instance != null ? ShopManager.Instance.shopSlots : 5;
        float shopSlotH = 0.085f;

        for (int i = 0; i < slotCount; i++)
        {
            int idx = i;
            y = AddSection(y, shopSlotH, COL_SLOT_BUY, out var slot);

            // pasek tier po lewej
            var tb = Sub("Tier", slot, new Vector2(0,0), new Vector2(0.055f,1));
            SetImg(tb, GetTierColor(1));

            AddTMPLeft("???",  slot, new Vector2(0.07f,0.50f), new Vector2(0.75f,0.97f), 12, COL_TEXT,  name:"Name");
            AddTMPLeft("",     slot, new Vector2(0.07f,0.02f), new Vector2(0.75f,0.50f), 9,  new Color(0.7f,0.85f,1f), name:"Trait");

            var costT = AddTMPRight("1G", slot, new Vector2(0.75f,0.08f), new Vector2(0.98f,0.92f), 14, COL_GOLD);
            costT.name = "Cost";

            var btn = slot.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = new Color(0.2f,0.6f,0.2f,1f);
            cb.pressedColor     = new Color(0.1f,0.3f,0.1f,1f);
            cb.colorMultiplier  = 1f;
            btn.colors = cb;
            btn.onClick.AddListener(() => OnBuyClicked(idx));

            shopSlotGOs.Add(slot);
        }

        y -= 0.005f;

        //Przyciski
        y = AddSection(y, 0.07f, Color.clear, out var btnRow);
        AddBtn("Odswiez (2G)", btnRow, new Vector2(0.02f,0.08f), new Vector2(0.98f,0.92f), COL_REFRESH, OnRefreshClicked, 10);

        y -= 0.005f;

        //Lawka header
        y = AddSection(y, 0.04f, new Color(0.10f, 0.15f, 0.25f, 1f), out var benchHdr);
        Lbl(benchHdr, "▼ LAWKA", new Color(0.7f,0.85f,1f), 12, FontStyles.Bold);

        benchStartY = y;
    }
    
    //  ODSWIEZANIE


    public void RefreshShop()
    {
        if (shopSlotGOs.Count == 0) return;
        var offers = ShopManager.Instance.CurrentOffers;
        int gold   = PlayerData.Instance.Gold;

        if (goldLabel  != null) goldLabel.text  = $"Zloto: {gold}G";
        if (levelLabel != null) levelLabel.text = $"Poz.{PlayerData.Instance.Level}  [{PlayerData.Instance.BoardUnitsCount()}/{PlayerData.Instance.MaxUnitsOnBoard} jednostek]";

        for (int i = 0; i < shopSlotGOs.Count; i++)
        {
            var slot  = shopSlotGOs[i];
            var offer = i < offers.Count ? offers[i] : null;

            var nameT  = slot.transform.Find("Name")?.GetComponent<TextMeshProUGUI>();
            var traitT = slot.transform.Find("Trait")?.GetComponent<TextMeshProUGUI>();
            var costT  = slot.transform.Find("Cost")?.GetComponent<TextMeshProUGUI>();
            var tierB  = slot.transform.Find("Tier")?.GetComponent<Image>();
            var bg     = slot.GetComponent<Image>();
            var btn    = slot.GetComponent<Button>();

            if (offer == null)
            {
                if (nameT)  nameT.text  = "— zakupiono —";
                if (traitT) traitT.text = "";
                if (costT)  costT.text  = "";
                if (tierB)  tierB.color = new Color(0.15f,0.15f,0.15f);
                if (bg)     bg.color    = COL_SLOT_SOLD;
                if (btn)    btn.interactable = false;
            }
            else
            {
                bool canAfford = gold >= offer.goldCost;
                bool canBuy    = canAfford && PlayerData.Instance.HasBenchSpace();

                if (nameT)  { nameT.text = offer.unitName; nameT.color = COL_TEXT; }

                string traits = "";
                if (offer.traits != null)
                {
                    var names = new List<string>();
                    foreach (var t in offer.traits) if (t != null) names.Add(t.traitName);
                    traits = string.Join(" · ", names);
                }
                if (traitT) traitT.text = traits;

                if (costT)  { costT.text = $"{offer.goldCost}G"; costT.color = canAfford ? COL_GOLD : Color.red; }
                if (tierB)  tierB.color = GetTierColor(offer.goldCost);
                if (bg)     bg.color    = canBuy ? COL_SLOT_BUY : COL_SLOT_CANT;
                if (btn)    btn.interactable = canBuy;
            }
        }
    }

    public void RefreshBench()
    {
        foreach (var g in benchSlotGOs) if (g) Destroy(g);
        benchSlotGOs.Clear();

        var bench = PlayerData.Instance.GetBench();
        float y   = benchStartY;
        float h   = 0.072f;

        if (bench.Count == 0)
        {
            var hint = Sub("BenchHint", leftPanel, new Vector2(0.02f, y - h * 0.8f), new Vector2(0.98f, y));
            SetImg(hint, Color.clear);
            var t = Lbl(hint, "Lawka pusta", new Color(0.5f,0.5f,0.5f), 11);
            benchSlotGOs.Add(hint);
            return;
        }

        for (int i = 0; i < bench.Count && y > 0.01f; i++)
        {
            int     idx = i;
            UnitData ud = bench[i];

            var slot = Sub($"BSlot_{i}", leftPanel,
                new Vector2(0.01f, y - h + 0.004f),
                new Vector2(0.99f, y - 0.004f));
            SetImg(slot, selectedBenchIdx == i ? COL_BENCH_SEL : COL_BENCH_SLOT);

            var tb = Sub("Tier", slot, new Vector2(0,0), new Vector2(0.055f,1));
            SetImg(tb, GetTierColor(ud.goldCost));

            AddTMPLeft(ud.unitName,
                slot, new Vector2(0.07f,0.48f), new Vector2(ud.isTank ? 0.78f : 0.98f, 0.97f), 12, COL_TEXT);

            string stats = $"HP:{ud.maxHealth:0}  DMG:{ud.attackDamage:0}";
            AddTMPLeft(stats, slot, new Vector2(0.07f,0.02f), new Vector2(0.98f,0.48f), 9, new Color(0.7f,0.7f,0.7f));

            if (ud.isTank)
                AddTMPRight("TANK", slot, new Vector2(0.75f,0.50f), new Vector2(0.99f,0.97f), 9, COL_GOLD);

            var btn = slot.AddComponent<Button>();
            btn.onClick.AddListener(() => OnBenchSlotClicked(idx, ud));

            benchSlotGOs.Add(slot);
            y -= h;
        }
    }
    
    //  AKCJE

    void OnBuyClicked(int idx)
    {
        if (GameManager.Instance.CurrentState != GameState.Preparation)
        { ShowMsg("Sklep tylko w fazie przygotowania!"); return; }
        if (!ShopManager.Instance.TryBuy(idx, out _))
            ShowMsg(!PlayerData.Instance.HasBenchSpace() ? "Brak miejsca na lawce!" : "Za malo zlota!");
    }

    void OnRefreshClicked()
    {
        if (GameManager.Instance.CurrentState != GameState.Preparation)
        { ShowMsg("Tylko w fazie przygotowania!"); return; }
        if (!ShopManager.Instance.TryRefresh(PlayerData.Instance.Level))
            ShowMsg($"Za malo zlota! (potrzeba {ShopManager.Instance.refreshCost}G)");
    }

    void OnStartBattleClicked() => GameManager.Instance?.StartBattle();

    void OnBenchSlotClicked(int idx, UnitData ud)
    {
        if (GameManager.Instance.CurrentState != GameState.Preparation)
        { ShowMsg("Tylko w fazie przygotowania!"); return; }
        if (selectedBenchIdx == idx)
        { selectedBenchIdx = -1; selectedBenchUnit = null; RefreshBench(); return; }
        selectedBenchIdx = idx; selectedBenchUnit = ud;
        RefreshBench();
        ShowMsg($"{ud.unitName} — kliknij niebieskie pole na planszy");
    }

    public bool TryPlaceSelectedUnit(GridCell cell)
    {
        if (selectedBenchUnit == null) return false;
        bool ok = GameManager.Instance.PlaceUnitFromBench(selectedBenchUnit, cell);
        if (ok) { selectedBenchUnit = null; selectedBenchIdx = -1; RefreshBench(); }
        else ShowMsg("Nie mozna tu postawic!");
        return ok;
    }

    public bool HasSelectedUnit => selectedBenchUnit != null;
    public void SetShopVisible(bool v) { if (leftPanel) leftPanel.SetActive(v); }
    public void SetWaveLabel(int w, int t) { if (waveLabel != null) waveLabel.text = $"Fala: {w}/{t}"; }
    

    float AddSection(float y, float h, Color bg, out GameObject go)
    {
        go = Sub($"Sec_{y:F2}", leftPanel,
            new Vector2(0, y - h),
            new Vector2(1, y));
        SetImg(go, bg);
        return y - h;
    }

    GameObject NewGO(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        return go;
    }

    GameObject Sub(string name, GameObject parent, Vector2 aMin, Vector2 aMax)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<Image>().color = Color.clear;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return go;
    }

    void SetImg(GameObject go, Color c)
    {
        var img = go.GetComponent<Image>() ?? go.AddComponent<Image>();
        img.color = c;
    }

    TextMeshProUGUI MakeTMP(GameObject parent, string text, Vector2 aMin, Vector2 aMax,
        int fs, Color col, bool left = false, string name = "TMP")
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text; tmp.fontSize = fs; tmp.color = col;
        tmp.alignment = left ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        var rt = tmp.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return tmp;
    }

    TextMeshProUGUI AddTMPLeft(string text, GameObject parent, Vector2 aMin, Vector2 aMax,
        int fs, Color col, string name = "TMP")
        => MakeTMP(parent, text, aMin, aMax, fs, col, left: true, name: name);

    TextMeshProUGUI AddTMPRight(string text, GameObject parent, Vector2 aMin, Vector2 aMax,
        int fs, Color col)
    {
        var t = MakeTMP(parent, text, aMin, aMax, fs, col, left: false);
        t.alignment = TextAlignmentOptions.Right;
        return t;
    }

    TextMeshProUGUI Lbl(GameObject parent, string text, Color col, int fs, FontStyles style = FontStyles.Normal)
    {
        var t = MakeTMP(parent, text, Vector2.zero, Vector2.one, fs, col);
        t.fontStyle = style;
        return t;
    }

    void AddBtn(string label, GameObject parent, Vector2 aMin, Vector2 aMax,
        Color bg, UnityEngine.Events.UnityAction onClick, int fs = 11)
    {
        var go  = Sub(label, parent, aMin, aMax);
        SetImg(go, bg);
        var btn = go.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = bg; cb.highlightedColor = bg * 1.4f;
        cb.pressedColor = bg * 0.6f; cb.colorMultiplier = 1f;
        btn.colors = cb;
        btn.onClick.AddListener(onClick);
        MakeTMP(go, label, Vector2.zero, Vector2.one, fs, COL_TEXT);
    }

    Color GetTierColor(int cost) => cost switch
    {
        1 => new Color(0.55f, 0.55f, 0.60f),
        2 => new Color(0.15f, 0.55f, 0.80f),
        3 => new Color(0.70f, 0.35f, 0.80f),
        _ => Color.gray
    };

    void ShowMsg(string msg)
    {
        var gui = FindObjectOfType<GameUI>();
        if (gui != null) gui.ShowMessage(msg, 2f);
        else Debug.Log($"[ShopUI] {msg}");
    }
}