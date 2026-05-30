using UnityEngine;
using System.Collections;

public enum UnitState { Idle, Moving, Attacking, Dead }
public enum UnitTeam  { Player, Enemy }

[RequireComponent(typeof(SpriteRenderer))]
public class Unit : MonoBehaviour
{
    [HideInInspector] public UnitData data;
    [HideInInspector] public UnitTeam team;


    [HideInInspector] public float bonusAttackDamage = 0f;
    [HideInInspector] public float bonusMaxHealth    = 0f;
    [HideInInspector] public float bonusArmor        = 0f;
    [HideInInspector] public float bonusAttackSpeed  = 0f;
    [HideInInspector] public float bonusMoveSpeed    = 0f;


    public float TotalAttackDamage => data.attackDamage + bonusAttackDamage;
    public float TotalMaxHealth    => data.maxHealth    + bonusMaxHealth;
    public float TotalArmor        => Mathf.Clamp(data.armor + bonusArmor, 0f, 90f);
    public float TotalAttackSpeed  => Mathf.Max(0.1f, data.attackSpeed + bonusAttackSpeed);
    public float TotalMoveSpeed    => Mathf.Max(0.5f, data.moveSpeed   + bonusMoveSpeed);


    [HideInInspector] public Vector2Int gridPos;
    [HideInInspector] public float currentHealth;

    public UnitState State { get; private set; } = UnitState.Idle;
    public bool IsAlive => State != UnitState.Dead;


    private SpriteRenderer sr;
    private UnitAI ai;

    public event System.Action<Unit> OnDeath;

    //  INIT

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        ai = GetComponent<UnitAI>() ?? gameObject.AddComponent<UnitAI>();
    }

    public void Initialize(UnitData unitData, UnitTeam unitTeam)
    {
        data          = unitData;
        team          = unitTeam;
        currentHealth = data.maxHealth;

        bonusAttackDamage = 0f;
        bonusMaxHealth    = 0f;
        bonusArmor        = 0f;
        bonusAttackSpeed  = 0f;
        bonusMoveSpeed    = 0f;

        if (data.sprite != null) sr.sprite = data.sprite;

        sr.flipX       = (team == UnitTeam.Enemy);
        sr.sortingOrder = 10; // zawsze nad siatka

        sr.color = team == UnitTeam.Player
            ? new Color(0.55f, 0.85f, 1.0f)
            : new Color(1.0f,  0.55f, 0.55f);

        ai.Initialize(this);
    }

 
    //  BITWA

    public void StartBattle() { if (IsAlive) ai.StartAI(); }
    public void StopBattle()  { ai.StopAI(); State = UnitState.Idle; }

    public void TakeDamage(float rawDamage)
    {
        if (!IsAlive) return;
 
        float reduction = TotalArmor / 100f;
        float actual    = rawDamage * (1f - reduction);
        currentHealth  -= actual;
 
        // Pokaż liczbę obrażeń — krit gdy zadano >150% bazowych obrazen
        bool isCrit = actual > (data.attackDamage * 1.5f);
        DamagePopup.Show(transform.position, actual, isCrit);
 
        StartCoroutine(DamageFlash());
        if (currentHealth <= 0f) Die();
    }


    //  RUCH


    public IEnumerator MoveTo(Vector2Int targetPos)
    {
        if (!IsAlive) yield break;
        State = UnitState.Moving;

        GridCell oldCell = GridManager.Instance.GetCell(gridPos);
        GridCell newCell = GridManager.Instance.GetCell(targetPos);

        if (oldCell != null && oldCell.occupyingUnit == this) oldCell.RemoveUnit();
        newCell?.PlaceUnit(this);
        gridPos = targetPos;

        Vector3 startWorld  = transform.position;
        Vector3 targetWorld = newCell != null
            ? newCell.transform.position
            : GridManager.Instance.GridToWorld(targetPos);

        targetWorld.z = 0f;

        float duration = GridManager.Instance.cellSize / TotalMoveSpeed;
        float elapsed  = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(startWorld, targetWorld, elapsed / duration);
            yield return null;
        }

        transform.position = targetWorld;
        if (State == UnitState.Moving) State = UnitState.Idle;
    }


    //  ATAK


    public IEnumerator PerformAttack(Unit target)
    {
        if (!IsAlive || target == null || !target.IsAlive) yield break;

        State = UnitState.Attacking;

        Vector3 origin = transform.position;
        Vector3 lunge  = (target.transform.position - origin).normalized
                         * (GridManager.Instance.cellSize * 0.28f);

        float t = 0f;
        while (t < 0.12f)
        {
            t += Time.deltaTime;
            transform.position = Vector3.Lerp(origin, origin + lunge, t / 0.12f);
            yield return null;
        }

        if (target != null && target.IsAlive)
            target.TakeDamage(TotalAttackDamage);

        t = 0f;
        while (t < 0.10f)
        {
            t += Time.deltaTime;
            transform.position = Vector3.Lerp(origin + lunge, origin, t / 0.10f);
            yield return null;
        }

        transform.position = origin;
        if (State == UnitState.Attacking) State = UnitState.Idle;
    }

    //  SMIERC

    private void Die()
    {
        State = UnitState.Dead;
        ai.StopAI();

        GridCell cell = GridManager.Instance.GetCell(gridPos);
        if (cell != null && cell.occupyingUnit == this)
            cell.RemoveUnit();

        OnDeath?.Invoke(this);

        Destroy(gameObject);
    }

    private IEnumerator DeathFade()
    {
        Color start = sr.color;
        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            if (sr) sr.color = Color.Lerp(start, Color.clear, t / 0.5f);
            yield return null;
        }
        Destroy(gameObject);
    }

    private IEnumerator DamageFlash()
    {
        Color orig = sr.color;
        sr.color = Color.white;
        yield return new WaitForSeconds(0.07f);
        if (sr) sr.color = orig;
    }

    public void SetState(UnitState s) => State = s;
}