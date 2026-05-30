using UnityEngine;


public class HealthBar : MonoBehaviour
{
    [Header("Wygląd")]
    public float width      = 0.9f;   
    public float height     = 0.10f;  
    public float yOffset    = 0.70f;  

    public Color bgColor    = new Color(0.15f, 0.15f, 0.15f, 0.85f);
    public Color highColor  = new Color(0.20f, 0.85f, 0.20f, 1f);
    public Color midColor   = new Color(0.95f, 0.75f, 0.10f, 1f);
    public Color lowColor   = new Color(0.90f, 0.15f, 0.15f, 1f);

    private Unit           unit;
    private SpriteRenderer fillRenderer;
    private Transform      fillTransform;

    public static HealthBar AddTo(Unit targetUnit)
    {
        HealthBar hb = targetUnit.gameObject.AddComponent<HealthBar>();
        hb.unit = targetUnit;
        return hb;
    }


    void Start()
    {
        if (unit == null) unit = GetComponent<Unit>();
        if (unit == null) { Destroy(this); return; }

        BuildBar();
    }

    void BuildBar()
    {
        Sprite pixel = CreatePixelSprite();

        GameObject bg = new GameObject("HPBar_BG");
        bg.transform.SetParent(transform);
        bg.transform.localPosition = new Vector3(0f, yOffset, -0.1f);
        bg.transform.localScale    = new Vector3(width, height, 1f);

        var bgSr = bg.AddComponent<SpriteRenderer>();
        bgSr.sprite       = pixel;
        bgSr.color        = bgColor;
        bgSr.sortingOrder = 11; 


        GameObject fillRoot = new GameObject("HPBar_FillRoot");
        fillRoot.transform.SetParent(transform);
        fillRoot.transform.localPosition = new Vector3(-width / 2f, yOffset, -0.2f);

        GameObject fill = new GameObject("HPBar_Fill");
        fill.transform.SetParent(fillRoot.transform);
        fill.transform.localPosition = new Vector3(0f, 0f, 0f);
        fill.transform.localScale    = new Vector3(width, height, 1f);

        fillRenderer  = fill.AddComponent<SpriteRenderer>();
        fillRenderer.sprite       = pixel;
        fillRenderer.color        = highColor;
        fillRenderer.sortingOrder = 12;

        fillTransform = fillRoot.transform;

        bg.transform.localScale = new Vector3(width + 0.04f, height + 0.03f, 1f);
    }

    void Update()
    {
        if (unit == null || fillRenderer == null) return;
        if (!unit.IsAlive) { gameObject.SetActive(false); return; }

        float ratio = Mathf.Clamp01(unit.currentHealth / unit.TotalMaxHealth);

        Vector3 s = fillTransform.GetChild(0).localScale;
        fillTransform.GetChild(0).localScale = new Vector3(width * ratio, s.y, s.z);

        fillTransform.GetChild(0).localPosition = new Vector3(width * ratio / 2f, 0f, 0f);

        fillRenderer.color = ratio > 0.6f ? highColor
                           : ratio > 0.3f ? midColor
                                          : lowColor;
    }

    private static Sprite _pixelSprite;

    private static Sprite CreatePixelSprite()
    {
        if (_pixelSprite != null) return _pixelSprite;

        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();

        _pixelSprite = Sprite.Create(tex,
            new Rect(0, 0, 1, 1),
            new Vector2(0.5f, 0.5f),
            1f);

        return _pixelSprite;
    }
}
