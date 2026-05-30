using UnityEngine;
using System.Collections;


public class DamagePopup : MonoBehaviour
{

    private const float FLOAT_SPEED   = 1.4f;   
    private const float FADE_START    = 0.4f;  
    private const float LIFETIME      = 0.9f;  
    private const float FONT_SIZE_DMG = 5;     
    private const float FONT_SIZE_CRIT= 7;      
    private const float RANDOM_OFFSET = 0.3f;  

    private static readonly Color COL_NORMAL  = new Color(1f,   0.95f, 0.95f, 1f);
    private static readonly Color COL_CRIT    = new Color(1f,   0.85f, 0.1f,  1f);
    private static readonly Color COL_HEAL    = new Color(0.3f, 1f,   0.3f,  1f);


    private TextMesh textMesh;
    private float    elapsed;
    private Color    baseColor;


    public static DamagePopup Show(Vector3 worldPos, float damage, bool isCrit = false)
    {
        GameObject go = new GameObject("DmgPopup");
        
        float offsetX = Random.Range(-RANDOM_OFFSET, RANDOM_OFFSET);
        go.transform.position = worldPos + new Vector3(offsetX, 0.3f, -1f);

        DamagePopup popup = go.AddComponent<DamagePopup>();
        popup.Setup(damage, isCrit, false);
        return popup;
    }
    
    public static DamagePopup ShowHeal(Vector3 worldPos, float amount)
    {
        GameObject go = new GameObject("HealPopup");
        go.transform.position = worldPos + new Vector3(
            Random.Range(-RANDOM_OFFSET, RANDOM_OFFSET), 0.3f, -1f);

        DamagePopup popup = go.AddComponent<DamagePopup>();
        popup.Setup(amount, false, true);
        return popup;
    }
    

    private void Setup(float value, bool isCrit, bool isHeal)
    {
        textMesh           = gameObject.AddComponent<TextMesh>();
        textMesh.fontSize  = isCrit ? Mathf.RoundToInt(FONT_SIZE_CRIT * 10)
                                    : Mathf.RoundToInt(FONT_SIZE_DMG  * 10);
        textMesh.anchor    = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        
        if (isHeal)
            textMesh.text = $"+{Mathf.RoundToInt(value)}";
        else if (isCrit)
            textMesh.text = $"{Mathf.RoundToInt(value)}!";
        else
            textMesh.text = Mathf.RoundToInt(value).ToString();
        
        baseColor = isHeal ? COL_HEAL : (isCrit ? COL_CRIT : COL_NORMAL);
        textMesh.color = baseColor;
        
        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 20;
        
        transform.localScale = Vector3.one * 0.08f;
        
        if (isCrit)
            transform.localScale = Vector3.one * 0.13f;

        StartCoroutine(Animate(isCrit));
    }

    private IEnumerator Animate(bool isCrit)
    {
        Vector3 startScale = transform.localScale;
        Vector3 normScale  = Vector3.one * 0.08f;

        while (elapsed < LIFETIME)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / LIFETIME;
            
            transform.position += Vector3.up * FLOAT_SPEED * Time.deltaTime;
            
            if (isCrit && elapsed < 0.15f)
                transform.localScale = Vector3.Lerp(startScale, normScale, elapsed / 0.15f);
            
            if (elapsed > FADE_START)
            {
                float fadeT = (elapsed - FADE_START) / (LIFETIME - FADE_START);
                Color c = baseColor;
                c.a = Mathf.Lerp(1f, 0f, fadeT);
                textMesh.color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
    }
}
