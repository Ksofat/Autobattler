using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;


public class GameUI : MonoBehaviour
{
    [Header("HUD")]
    public TextMeshProUGUI goldText;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI waveText;
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI messageText;

    public Button     startBattleButton;

    [Header("Rezultat")]
    public GameObject      resultPanel;
    public TextMeshProUGUI resultText;
    public Button          restartButton;

    [Header("Panele faz")]
    public GameObject prepPhasePanel;
    public GameObject battlePhasePanel;

    private readonly List<GameObject> shopSlotGOs  = new List<GameObject>();
    private readonly List<GameObject> benchSlotGOs = new List<GameObject>();
    private Coroutine messageCoroutine;



    void Start()
    {
        startBattleButton?.onClick.AddListener(() => GameManager.Instance.StartBattle());
        restartButton?.onClick.AddListener(() => GameManager.Instance.RestartGame());

        PlayerData.Instance.OnGoldChanged  += RefreshHUD;
        PlayerData.Instance.OnLevelChanged += RefreshHUD;
 

        resultPanel?.SetActive(false);
        RefreshHUD();
    }




    public void OnEnterPreparation(int wave, int totalWaves, float timer)
    {
        prepPhasePanel?.SetActive(true);
        battlePhasePanel?.SetActive(false);
        resultPanel?.SetActive(false);

        waveText?.SetText($"Fala {wave} / {totalWaves}");
        UpdatePrepTimer(timer);
        RefreshHUD();
    }

    public void OnEnterBattle(int wave)
    {
        prepPhasePanel?.SetActive(false);
        battlePhasePanel?.SetActive(true);

        waveText?.SetText($"Fala {wave} - BITWA!");
        timerText?.SetText("");
    }

    public void OnBattleResult(bool playerWon)
    {
        ShowMessage(playerWon ? "Zwyciestwo w tej fali!" : "Porazka...", 2f);
    }

    public void OnGameOver()
    {
        resultPanel?.SetActive(true);
        resultText?.SetText("PORAZKA\nTwoje jednostki zostaly pokonane.");
    }

    public void OnVictory()
    {
        resultPanel?.SetActive(true);
        resultText?.SetText("ZWYCIESTWO!\nPrzetrwales wszystkie fale!");
    }




    private void RefreshHUD()
    {
        PlayerData pd = PlayerData.Instance;
        goldText?.SetText($"Zloto: {pd.Gold}");
        levelText?.SetText($"Poz. {pd.Level}  [{pd.BoardUnitsCount()}/{pd.MaxUnitsOnBoard} jednostek]");
    }

    public void UpdatePrepTimer(float seconds)
    {
        timerText?.SetText($"Start za: {Mathf.CeilToInt(Mathf.Max(0, seconds))}s");
    }




    public void ShowMessage(string msg, float duration = 2f)
    {
        if (messageText == null) return;

        if (messageCoroutine != null) StopCoroutine(messageCoroutine);
        messageCoroutine = StartCoroutine(ShowMessageCoroutine(msg, duration));
    }

    private IEnumerator ShowMessageCoroutine(string msg, float duration)
    {
        messageText.gameObject.SetActive(true);
        messageText.text = msg;
        yield return new WaitForSeconds(duration);
        messageText.gameObject.SetActive(false);
    }
}
