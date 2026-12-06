using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[Serializable]
public class DaySchedule
{
    public string dayName = "Dzień 1";
    public List<DocumentData> documents = new List<DocumentData>();
}

public class CensorRoomManager : MonoBehaviour
{
    [Header("Referencje Pergaminu")]
    [SerializeField] private ParchmentView parchmentView;

    [Header("Elementy UI Komnaty")]
    [Header("Świeca (Etapy wypalania)")]

   
    [SerializeField] private Image candleImage;
    [SerializeField] private List<CandleStage> candleStages = new List<CandleStage>(); // 6 elementów: 0 = pełna, 5 = wypalona
    [SerializeField] private float flameFrameRate = 8f; // Klatki na sekundę dla płomienia

    private int _currentCandleStageIndex = -1;
    private float _flameAnimTimer = 0f;
    private int _flameFrameIndex = 0;
    [SerializeField] private Slider inkAmountSlider;
    [SerializeField] private TextMeshProUGUI inkAmountText;
    [SerializeField] private TextMeshProUGUI ducatsText;
    [SerializeField] private TextMeshProUGUI dayProgressText; // np. "Dzień 1/5 | List 3/10"

    [Header("Panel Game Over")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Image gameOverBackgroundImage; 
    [SerializeField] private Sprite kingExecutionBackground; 
    [SerializeField] private Sprite peasantRevoltBackground;
    [SerializeField] private TextMeshProUGUI gameOverTitleText;
    [SerializeField] private TextMeshProUGUI gameOverDescriptionText;
    [SerializeField] private TextMeshProUGUI gameOverStatsText;
    [SerializeField] private Image gameOverIllustrationImage;
    [SerializeField] private Sprite kingExecutionSprite;
    [SerializeField] private Sprite peasantRevoltSprite;

    [Serializable]
    public class CandleStage
    {
        public string stageName;
        public Sprite[] frames; 
    }

    [Header("Paski Nastrojów (0 = Śmierć, 100 = Pełne zadowolenie)")]
    [FormerlySerializedAs("kingWrathSlider")]
    [SerializeField] private Slider kingMoodSlider;
    [SerializeField] private Slider peasantMoodSlider;

    [Header("Harmonogram 5 Dni (po 10 listów na dzień)")]
    [SerializeField] private List<DaySchedule> days = new List<DaySchedule>();

    [Header("Panele UI (Sklep i Koniec Dema)")]
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private TextMeshProUGUI daySummaryText;
    [SerializeField] private GameObject demoVictoryPanel;
    [SerializeField] private TextMeshProUGUI shopDucatsText;

    /*
    [Header("Zasoby i Ekonomia")]
    public float maxCandleWax = 60f;
    public float currentCandleWax = 60f;
    public int maxInk = 3;
    public int currentInk = 3;
    public int ducats = 0;
    public int baseDailyWage = 3; // Symboliczna płaca od Króla za przetrwany dzień

    

    [Header("Nastroje Świata (0 - 100)")]
    [FormerlySerializedAs("kingWrath")]
    public int kingMood = 50;      // <= 0 -> Ścięcie
    public int peasantMood = 50;   // <= 0 -> Nabicie na widły

    

    private int _currentDayIndex = 0;
    private int _currentDocIndex = 0;
    private int _dailyBribesEarned = 0;
    private bool _isShiftActive = false;

    */

    [Header("Ceny i Wartości Ulepszeń w Sklepie")]
    public int inkUpgradeCost = 5;
    public int inkUpgradeAmount = 1;

    public int candleUpgradeCost = 5;
    public float candleUpgradeSeconds = 15f;

    public int kingFlatteryCost = 4;
    public int kingFlatteryMoodBoost = 20;

    public int peasantTributeCost = 4;
    public int peasantTributeMoodBoost = 20;

    [Header("Zdarzenia dla Grafika / Audio")]
    public UnityEvent onInkUsed;
    public UnityEvent onDocumentSealed;
    public UnityEvent onShiftEnded;
    public UnityEvent onDemoCompleted;
    public UnityEvent<string> onGameOver;
    [SerializeField] private UnityEvent onPenWrite;
    [SerializeField] private UnityEvent onUpgradeBought; 
    [SerializeField] private UnityEvent onOutOfInk;

    [SerializeField] PlayerStatus playerStatus;
    private void Start()
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (shopPanel != null) shopPanel.SetActive(false);
        if (demoVictoryPanel != null) demoVictoryPanel.SetActive(false);

        parchmentView.OnTokenClicked = HandleTokenClick;
        StartShift();
    }

    private void Update()
    {
        if (!playerStatus._isShiftActive) return;

        playerStatus.currentCandleWax -= Time.deltaTime;
        if (playerStatus.currentCandleWax <= 0f)
        {
            playerStatus.currentCandleWax = 0f;
            UpdateCandleUI();
            OnCandleBurnedOut();
            return;
        }

        UpdateCandleUI();
    }

    public void StartShift()
    {
        if (days == null || days.Count == 0)
        {
            Debug.LogError("Brak skonfigurowanych dni w CensorRoomManager!");
            return;
        }

        _currentCandleStageIndex = -1;
        playerStatus.currentCandleWax = playerStatus.maxCandleWax;
        playerStatus.currentInk = playerStatus.maxInk;
        playerStatus._currentDocIndex = 0;
        playerStatus._dailyBribesEarned = 0;
        playerStatus._isShiftActive = true;

        UpdateCandleUI();
        UpdateInkUI();
        UpdateDucatsUI();
        UpdateStatusUI();
        LoadCurrentDocument();
    }

    private void LoadCurrentDocument()
    {
        var todayDocs = days[playerStatus._currentDayIndex].documents;

        if (playerStatus._currentDocIndex < todayDocs.Count)
        {
            parchmentView.LoadDocument(todayDocs[playerStatus._currentDocIndex]);
            UpdateProgressUI();
        }
        else
        {
            EndShift();
        }
    }

    private bool HandleTokenClick(DocumentToken token)
    {
        if (!playerStatus._isShiftActive || token.isRedacted) return false;

        if (playerStatus.currentInk >= token.inkCost)
        {
            playerStatus.currentInk -= token.inkCost;
            token.isRedacted = true;

            UpdateInkUI();
            onPenWrite?.Invoke();
            onInkUsed?.Invoke();
            return true;
        }

        Debug.Log("Brak atramentu w kałamarzu!");
        onOutOfInk?.Invoke();
        return false;
    }

    public void SealAndSendCurrentDocument()
    {
        if (!playerStatus._isShiftActive) return;

        var todayDocs = days[playerStatus._currentDayIndex].documents;
        if (playerStatus._currentDocIndex >= todayDocs.Count) return;

        EvaluateDocument(todayDocs[playerStatus._currentDocIndex]);
        UpdateStatusUI();
        UpdateDucatsUI();
        onDocumentSealed?.Invoke();

        if (CheckGameOverConditions()) return;

        playerStatus._currentDocIndex++;
        LoadCurrentDocument();
    }

    private void EvaluateDocument(DocumentData doc)
    {
        foreach (var token in doc.tokens)
        {
            if (!token.isEditable) continue;

            if (token.tags.HasFlag(WordTag.Ego) && !token.isRedacted)
                playerStatus.kingMood -= token.egoAngryPenalty;

            if (token.tags.HasFlag(WordTag.Info) && token.isRedacted)
                playerStatus.kingMood -= token.infoMissingPenalty;

            if (token.tags.HasFlag(WordTag.Peasant))
                playerStatus.peasantMood += token.isRedacted ? token.peasantImpact : -token.peasantImpact;

            if (token.isRedacted && token.bribeReward > 0)
            {
                playerStatus.ducats += token.bribeReward;
                playerStatus._dailyBribesEarned += token.bribeReward;
            }
        }

        playerStatus.kingMood = Mathf.Clamp(playerStatus.kingMood, 0, 100);
        playerStatus.peasantMood = Mathf.Clamp(playerStatus.peasantMood, 0, 100);
    }

    private void OnCandleBurnedOut()
    {
        Debug.Log("Świeca zgasła! Reszta dokumentów z dzisiejszego stosu idzie bez cenzury!");
        var todayDocs = days[playerStatus._currentDayIndex].documents;

        while (playerStatus._currentDocIndex < todayDocs.Count)
        {
            EvaluateDocument(todayDocs[playerStatus._currentDocIndex]);
            playerStatus._currentDocIndex++;
        }

        UpdateStatusUI();
        UpdateDucatsUI();

        if (!CheckGameOverConditions())
        {
            EndShift();
        }
    }

    private bool CheckGameOverConditions()
    {
        if (playerStatus.kingMood <= 0)
        {
            TriggerGameOver(
                "WYROK: ZDRADA STANU",
                "Cierpliwosc Krola dobiegla konca. Twoj ostatni pergamin przypieczetowal Twoj los - o swicie kat na dziedzincu oddzielil Twoją glowe od reszty ciala.",
                kingExecutionSprite,
                kingExecutionBackground);
            return true;
        }

        if (playerStatus.peasantMood <= 0)
        {
            TriggerGameOver(
                "BUNT LUDU: SZTURM NA CYTADELE",
                "Doprowadzony do ostatecznosci tlum wylamal bramy zamku. Nikt nie sluchal Twoich tlumaczen - dla chlopow byles piorem tyrana. Skonczyles na widlach.",
                peasantRevoltSprite,
                peasantRevoltBackground);
            return true;
        }

        return false;
    }
    private void TriggerGameOver(string title, string description, Sprite illustration, Sprite background)
    {
        playerStatus._isShiftActive = false;

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);

            if (gameOverBackgroundImage != null && background != null)
                gameOverBackgroundImage.sprite = background;

            if (gameOverTitleText != null)
                gameOverTitleText.text = title;

            if (gameOverDescriptionText != null)
                gameOverDescriptionText.text = description;

            if (gameOverStatsText != null)
                gameOverStatsText.text = $"Przetrwane dni: {playerStatus._currentDayIndex} / {days.Count}  |  Zgromadzone dukaty: {playerStatus.ducats}";

            if (gameOverIllustrationImage != null)
            {
                gameOverIllustrationImage.sprite = illustration;
                gameOverIllustrationImage.gameObject.SetActive(illustration != null);
            }
        }

        onGameOver?.Invoke(title);
    }
    // Podepnij pod przycisk "Zagraj ponownie" (zarówno w GameOverPanel, jak i DemoVictoryPanel)
    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void EndShift()
    {
        playerStatus._isShiftActive = false;

        // Symboliczna wypłata od Króla za przetrwany dzień
        playerStatus.ducats += playerStatus.baseDailyWage;
        UpdateDucatsUI();

        // Sprawdzenie czy to był ostatni (5.) dzień dema
        if (playerStatus._currentDayIndex + 1 >= days.Count)
        {
            Debug.Log("Przetrwałeś wszystkie 5 dni! Koniec dema.");
            if (demoVictoryPanel != null) demoVictoryPanel.SetActive(true);
            onDemoCompleted?.Invoke();
            return;
        }

        if (daySummaryText != null)
        {
            daySummaryText.text =
               $"Dzień {playerStatus._currentDayIndex + 1} zakończony!\n" +
                $"Żołd królewski: +{playerStatus.baseDailyWage} dukatów\n" +
                $"Łapówki z listów: +{playerStatus._dailyBribesEarned} dukatów";
        }

        if (shopPanel != null) shopPanel.SetActive(true);
        onShiftEnded?.Invoke();
    }

    // =========================================================
    // METODY SKLEPU (podepnij pod OnClick przycisków w ShopPanel)
    // =========================================================

    public void BuyInkUpgrade()
    {
        if (playerStatus.ducats < inkUpgradeCost) return;

        playerStatus.ducats -= inkUpgradeCost;
        playerStatus.maxInk += inkUpgradeAmount;
        UpdateDucatsUI();
        onUpgradeBought?.Invoke();
    }

    public void BuyCandleUpgrade()
    {
        if (playerStatus.ducats < candleUpgradeCost) return;

        playerStatus.ducats -= candleUpgradeCost;
        playerStatus.maxCandleWax += candleUpgradeSeconds;
        UpdateDucatsUI();
        onUpgradeBought?.Invoke();
    }

    public void BuyKingFlattery()
    {
        if (playerStatus.ducats < kingFlatteryCost || playerStatus.kingMood >= 100) return;

        playerStatus.ducats -= kingFlatteryCost;
        playerStatus.kingMood = Mathf.Clamp(playerStatus.kingMood + kingFlatteryMoodBoost, 0, 100);
        UpdateDucatsUI();
        UpdateStatusUI();
        onUpgradeBought?.Invoke();
    }

    public void BuyPeasantTribute()
    {
        if (playerStatus.ducats < peasantTributeCost || playerStatus.peasantMood >= 100) return;

        playerStatus.ducats -= peasantTributeCost;
        playerStatus.peasantMood = Mathf.Clamp(playerStatus.peasantMood + peasantTributeMoodBoost, 0, 100);
        UpdateDucatsUI();
        UpdateStatusUI();
        onUpgradeBought?.Invoke();
    }

    // Podepnij pod przycisk "Rozpocznij kolejny dzień" w ShopPanel
    public void StartNextDay()
    {
        if (shopPanel != null) shopPanel.SetActive(false);

        playerStatus._currentDayIndex++;
        playerStatus.SaveBackup();
        StartShift();
    }

    // =========================================================
    // AKTUALIZACJA UI
    // =========================================================

    private void UpdateCandleUI()
    {
        if (candleImage == null || candleStages == null || candleStages.Count == 0) return;

        float normalized = Mathf.Clamp01(playerStatus.currentCandleWax / playerStatus.maxCandleWax);
        int stageIndex;

        if (normalized <= 0f)
        {
            // Ostatni sprite (wypalona świeca) dopiero przy faktycznym zerze
            stageIndex = candleStages.Count - 1;
        }
        else
        {
            // Rozkładamy 100% -> 0.01% równomiernie na pierwsze 5 etapów (indeksy 0..4)
            int activeStages = Mathf.Max(1, candleStages.Count - 1);
            stageIndex = Mathf.Clamp(Mathf.FloorToInt((1f - normalized) * activeStages), 0, activeStages - 1);
        }

        // Zmiana etapu wysokości świecy
        if (stageIndex != _currentCandleStageIndex)
        {
            _currentCandleStageIndex = stageIndex;
            _flameFrameIndex = 0;
            _flameAnimTimer = 0f;
        }

        var currentFrames = candleStages[_currentCandleStageIndex].frames;
        if (currentFrames == null || currentFrames.Length == 0) return;

        // Obsługa animacji płomienia (jeśli etap ma > 1 klatkę)
        if (currentFrames.Length > 1)
        {
            _flameAnimTimer += Time.deltaTime;
            if (_flameAnimTimer >= 1f / flameFrameRate)
            {
                _flameAnimTimer = 0f;
                _flameFrameIndex = (_flameFrameIndex + 1) % currentFrames.Length;
            }
        }

        candleImage.sprite = currentFrames[_flameFrameIndex];
    }

    private void UpdateInkUI()
    {
        if (inkAmountSlider != null)
            inkAmountSlider.value = Mathf.Clamp01((float)playerStatus.currentInk / playerStatus.maxInk);

        if (inkAmountText != null)
            inkAmountText.text = $"{playerStatus.currentInk} / {playerStatus.maxInk}";
    }

    private void UpdateDucatsUI()
    {
        string formatted = $"Dukaty: {playerStatus.ducats}";

        if (ducatsText != null)
            ducatsText.text = formatted;

        if (shopDucatsText != null)
            shopDucatsText.text = formatted;
    }

    private void UpdateStatusUI()
    {
        if (kingMoodSlider != null)
            kingMoodSlider.value = playerStatus.kingMood / 100f;

        if (peasantMoodSlider != null)
            peasantMoodSlider.value = playerStatus.peasantMood / 100f;
    }

    private void UpdateProgressUI()
    {
        if (dayProgressText != null)
        {
            int totalDocs = days[playerStatus._currentDayIndex].documents.Count;
            dayProgressText.text = $"Dzień {playerStatus._currentDayIndex + 1}/{days.Count}  |  List {playerStatus._currentDocIndex + 1}/{totalDocs}";
        }
    }


}