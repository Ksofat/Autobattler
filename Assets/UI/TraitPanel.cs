using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class TraitPanel : MonoBehaviour
{
    public static TraitPanel Instance;

    private static readonly Color COL_BG         = new Color(0.07f, 0.07f, 0.12f, 0.95f);
    private static readonly Color COL_HEADER_BG  = new Color(0.05f, 0.05f, 0.10f, 1f);
    private static readonly Color COL_ACTIVE      = new Color(0.12f, 0.45f, 0.15f, 1f);
    private static readonly Color COL_INACTIVE    = new Color(0.22f, 0.22f, 0.27f, 1f);
    private static readonly Color COL_GOLD        = new Color(1f,   0.85f, 0.20f, 1f);
    private static readonly Color COL_TEXT        = Color.white;
    private static readonly Color COL_DESC        = new Color(0.75f, 1f,   0.75f, 1f);
    private static readonly Color COL_INACTIVE_TXT= new Color(0.55f, 0.55f, 0.55f, 1f);

    private const float PANEL_W  = 185f;
    private const float SLOT_H   = 0.072f;  
    private Canvas    rootCanvas;
    private GameObject panel;
    private readonly List<GameObject> slotGOs = new List<GameObject>();
    private float slotsStartY;



    void Awake() => Instance = this;

    void Start()
    {
        rootCanvas = FindObjectOfType<Canvas>();
        if (rootCanvas == null) { Debug.LogError("[TraitPanel] Brak Canvas!"); return; }

        Build();
        Refresh();
    }

    void Build()
    {
        panel = NewPanel("TraitPanel", rootCanvas.transform);
        var rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.offsetMin = new Vector2(-PANEL_W, 0f);
        rt.offsetMax = Vector2.zero;
        Img(panel, COL_BG);

        float y = 1f;

        var hdr = Sec("Header", panel, new Vector2(0, y - 0.06f), new Vector2(1, y));
        Img(hdr, COL_HEADER_BG);
        Lbl(hdr, "SYNERGIE", Vector2.zero, Vector2.one, 14, COL_GOLD, FontStyles.Bold);
        y -= 0.06f;

        var hint = Sec("Hint", panel, new Vector2(0, y - 0.05f), new Vector2(1, y));
        Img(hint, Color.clear);
        Lbl(hint, "Postaw jednostki by aktywowac",
            new Vector2(0.03f,0), new Vector2(0.97f,1), 9, COL_INACTIVE_TXT);
        y -= 0.05f;

        y -= 0.005f;
        slotsStartY = y;
    }


    public void Refresh()
    {
        foreach (var g in slotGOs) if (g) Destroy(g);
        slotGOs.Clear();

        if (panel == null || TraitManager.Instance == null) return;

        var statuses = TraitManager.Instance.GetAllTraitStatuses();

        float y = slotsStartY;

        if (statuses.Count == 0)
        {
            var empty = Sec("Empty", panel,
                new Vector2(0.03f, y - 0.08f), new Vector2(0.97f, y));
            Img(empty, Color.clear);
            Lbl(empty, "Brak jednostek na planszy",
                Vector2.zero, Vector2.one, 10, COL_INACTIVE_TXT);
            slotGOs.Add(empty);
            return;
        }

        foreach (var s in statuses)
        {
            if (y - SLOT_H < 0.01f) break;

            var slot = Sec($"T_{s.trait.traitName}", panel,
                new Vector2(0.02f, y - SLOT_H + 0.005f),
                new Vector2(0.98f, y - 0.005f));
            Img(slot, s.isActive ? COL_ACTIVE : COL_INACTIVE);

            var bar = Sec("Bar", slot, new Vector2(0, 0), new Vector2(0.04f, 1));
            Img(bar, s.isActive ? new Color(0.3f, 1f, 0.4f) : new Color(0.4f, 0.4f, 0.4f));

            Lbl(slot, s.trait.traitName,
                new Vector2(0.06f, 0.48f), new Vector2(0.75f, 0.97f),
                11, COL_TEXT, FontStyles.Normal, left: true);

            string countStr = s.nextThreshold > 0
                ? $"{s.activeCount}/{s.nextThreshold}"
                : $"{s.activeCount}✓";

            var countLbl = Lbl(slot, countStr,
                new Vector2(0.72f, 0.48f), new Vector2(0.98f, 0.97f),
                11, s.isActive ? COL_GOLD : COL_INACTIVE_TXT);
            countLbl.alignment = TextAlignmentOptions.Right;
            countLbl.fontStyle = s.isActive ? FontStyles.Bold : FontStyles.Normal;

            string desc = "";
            if (s.isActive && !string.IsNullOrEmpty(s.activeBonusDesc))
                desc = s.activeBonusDesc;
            else if (!s.isActive && s.nextThreshold > 0)
                desc = $"potrzeba {s.nextThreshold - s.activeCount} wiecej";

            if (!string.IsNullOrEmpty(desc))
            {
                Lbl(slot, desc,
                    new Vector2(0.06f, 0.02f), new Vector2(0.98f, 0.48f),
                    8, s.isActive ? COL_DESC : COL_INACTIVE_TXT,
                    left: true);
            }

            slotGOs.Add(slot);
            y -= SLOT_H;
        }
    }


    public void SetVisible(bool v) { if (panel) panel.SetActive(v); }



    GameObject NewPanel(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        return go;
    }

    GameObject Sec(string name, GameObject parent, Vector2 aMin, Vector2 aMax)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<Image>().color = Color.clear;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return go;
    }

    void Img(GameObject go, Color c)
    {
        var img = go.GetComponent<Image>() ?? go.AddComponent<Image>();
        img.color = c;
    }

    TextMeshProUGUI Lbl(GameObject parent, string text,
        Vector2 aMin, Vector2 aMax, int fs, Color col,
        FontStyles style = FontStyles.Normal, bool left = false)
    {
        var go  = new GameObject("T");
        go.transform.SetParent(parent.transform, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text      = text;
        tmp.fontSize  = fs;
        tmp.color     = col;
        tmp.fontStyle = style;
        tmp.alignment = left ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
        tmp.enableWordWrapping  = false;
        tmp.overflowMode        = TextOverflowModes.Ellipsis;
        var rt = tmp.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return tmp;
    }
}