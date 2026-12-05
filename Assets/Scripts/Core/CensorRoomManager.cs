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
    [SerializeField] private Slider candleTimerSlider;
    [SerializeField] private Slider inkAmountSlider;
    [SerializeField] private TextMeshProUGUI inkAmountText;
    [SerializeField] private TextMeshProUGUI ducatsText;
    [SerializeField] private TextMeshProUGUI dayProgressText; // np. "Dzień 1/5 | List 3/10"

    [Header("Panel Game Over")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TextMeshProUGUI gameOverTitleText;
    [SerializeField] private TextMeshProUGUI gameOverDescriptionText;
    [SerializeField] private TextMeshProUGUI gameOverStatsText;
    [SerializeField] private Image gameOverIllustrationImage;
    [SerializeField] private Sprite kingExecutionSprite;
    [SerializeField] private Sprite peasantRevoltSprite;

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

    [Header("Zasoby i Ekonomia")]
    public float maxCandleWax = 60f;
    public float currentCandleWax = 60f;
    public int maxInk = 3;
    public int currentInk = 3;
    public int ducats = 0;
    public int baseDailyWage = 3; // Symboliczna płaca od Króla za przetrwany dzień

    [Header("Ceny i Wartości Ulepszeń w Sklepie")]
    public int inkUpgradeCost = 5;
    public int inkUpgradeAmount = 1;

    public int candleUpgradeCost = 5;
    public float candleUpgradeSeconds = 15f;

    public int kingFlatteryCost = 4;
    public int kingFlatteryMoodBoost = 20;

    public int peasantTributeCost = 4;
    public int peasantTributeMoodBoost = 20;

    [Header("Nastroje Świata (0 - 100)")]
    [FormerlySerializedAs("kingWrath")]
    public int kingMood = 50;      // <= 0 -> Ścięcie
    public int peasantMood = 50;   // <= 0 -> Nabicie na widły

    [Header("Zdarzenia dla Grafika / Audio")]
    public UnityEvent onInkUsed;
    public UnityEvent onDocumentSealed;
    public UnityEvent onShiftEnded;
    public UnityEvent onDemoCompleted;
    public UnityEvent<string> onGameOver;

    private int _currentDayIndex = 0;
    private int _currentDocIndex = 0;
    private int _dailyBribesEarned = 0;
    private bool _isShiftActive = false;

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
        if (!_isShiftActive) return;

        currentCandleWax -= Time.deltaTime;
        if (currentCandleWax <= 0f)
        {
            currentCandleWax = 0f;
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

        currentCandleWax = maxCandleWax;
        currentInk = maxInk;
        _currentDocIndex = 0;
        _dailyBribesEarned = 0;
        _isShiftActive = true;

        UpdateCandleUI();
        UpdateInkUI();
        UpdateDucatsUI();
        UpdateStatusUI();
        LoadCurrentDocument();
    }

    private void LoadCurrentDocument()
    {
        var todayDocs = days[_currentDayIndex].documents;

        if (_currentDocIndex < todayDocs.Count)
        {
            parchmentView.LoadDocument(todayDocs[_currentDocIndex]);
            UpdateProgressUI();
        }
        else
        {
            EndShift();
        }
    }

    private bool HandleTokenClick(DocumentToken token)
    {
        if (!_isShiftActive || token.isRedacted) return false;

        if (currentInk >= token.inkCost)
        {
            currentInk -= token.inkCost;
            token.isRedacted = true;

            UpdateInkUI();
            onInkUsed?.Invoke();
            return true;
        }

        Debug.Log("Brak atramentu w kałamarzu!");
        return false;
    }

    public void SealAndSendCurrentDocument()
    {
        if (!_isShiftActive) return;

        var todayDocs = days[_currentDayIndex].documents;
        if (_currentDocIndex >= todayDocs.Count) return;

        EvaluateDocument(todayDocs[_currentDocIndex]);
        UpdateStatusUI();
        UpdateDucatsUI();
        onDocumentSealed?.Invoke();

        if (CheckGameOverConditions()) return;

        _currentDocIndex++;
        LoadCurrentDocument();
    }

    private void EvaluateDocument(DocumentData doc)
    {
        foreach (var token in doc.tokens)
        {
            if (!token.isEditable) continue;

            if (token.tags.HasFlag(WordTag.Ego) && !token.isRedacted)
                kingMood -= token.egoAngryPenalty;

            if (token.tags.HasFlag(WordTag.Info) && token.isRedacted)
                kingMood -= token.infoMissingPenalty;

            if (token.tags.HasFlag(WordTag.Peasant))
                peasantMood += token.isRedacted ? token.peasantImpact : -token.peasantImpact;

            if (token.isRedacted && token.bribeReward > 0)
            {
                ducats += token.bribeReward;
                _dailyBribesEarned += token.bribeReward;
            }
        }

        kingMood = Mathf.Clamp(kingMood, 0, 100);
        peasantMood = Mathf.Clamp(peasantMood, 0, 100);
    }

    private void OnCandleBurnedOut()
    {
        Debug.Log("Świeca zgasła! Reszta dokumentów z dzisiejszego stosu idzie bez cenzury!");
        var todayDocs = days[_currentDayIndex].documents;

        while (_currentDocIndex < todayDocs.Count)
        {
            EvaluateDocument(todayDocs[_currentDocIndex]);
            _currentDocIndex++;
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
        if (kingMood <= 0)
        {
            TriggerGameOver(
                "SENTENCE: HIGH TREASON",
                "The King's patience has run dry. Your latest parchment sealed your fate - at dawn in the courtyard, the headsman's axe separated your head from your shoulders.",
                kingExecutionSprite
            );
            return true;
        }

        if (peasantMood <= 0)
        {
            TriggerGameOver(
                "PEASANT REVOLT: STORMING THE CITADEL",
                "Driven to desperation, the mob breached the castle gates. Nobody cared for your excuses—to the common folk, you were the tyrant's quill. You met your end on a pitchfork.",
                peasantRevoltSprite
            );
            return true;
        }

        return false;
    }
    private void TriggerGameOver(string title, string description, Sprite illustration)
    {
        _isShiftActive = false;

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);

            if (gameOverTitleText != null)
                gameOverTitleText.text = title;

            if (gameOverDescriptionText != null)
                gameOverDescriptionText.text = description;

            if (gameOverStatsText != null)
                gameOverStatsText.text = $"Days Survived: {_currentDayIndex} / {days.Count}  |  Ducats Accumulated: {ducats}";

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
        _isShiftActive = false;

        // Symboliczna wypłata od Króla za przetrwany dzień
        ducats += baseDailyWage;
        UpdateDucatsUI();

        // Sprawdzenie czy to był ostatni (5.) dzień dema
        if (_currentDayIndex + 1 >= days.Count)
        {
            Debug.Log("Przetrwałeś wszystkie 5 dni! Koniec dema.");
            if (demoVictoryPanel != null) demoVictoryPanel.SetActive(true);
            onDemoCompleted?.Invoke();
            return;
        }

        if (daySummaryText != null)
        {
            daySummaryText.text =
                $"Day {_currentDayIndex + 1} completed!\n" +
                $"Royal Pay: +{baseDailyWage} ducats\n" +
                $"Bribes from Letters: +{_dailyBribesEarned} ducats\n" +
                $"Earned: {ducats} ducats";
        }

        if (shopPanel != null) shopPanel.SetActive(true);
        onShiftEnded?.Invoke();
    }

    // =========================================================
    // METODY SKLEPU (podepnij pod OnClick przycisków w ShopPanel)
    // =========================================================

    public void BuyInkUpgrade()
    {
        if (ducats < inkUpgradeCost) return;

        ducats -= inkUpgradeCost;
        maxInk += inkUpgradeAmount;
        UpdateDucatsUI();
    }

    public void BuyCandleUpgrade()
    {
        if (ducats < candleUpgradeCost) return;

        ducats -= candleUpgradeCost;
        maxCandleWax += candleUpgradeSeconds;
        UpdateDucatsUI();
    }

    public void BuyKingFlattery()
    {
        if (ducats < kingFlatteryCost || kingMood >= 100) return;

        ducats -= kingFlatteryCost;
        kingMood = Mathf.Clamp(kingMood + kingFlatteryMoodBoost, 0, 100);
        UpdateDucatsUI();
        UpdateStatusUI();
    }

    public void BuyPeasantTribute()
    {
        if (ducats < peasantTributeCost || peasantMood >= 100) return;

        ducats -= peasantTributeCost;
        peasantMood = Mathf.Clamp(peasantMood + peasantTributeMoodBoost, 0, 100);
        UpdateDucatsUI();
        UpdateStatusUI();
    }

    // Podepnij pod przycisk "Rozpocznij kolejny dzień" w ShopPanel
    public void StartNextDay()
    {
        if (shopPanel != null) shopPanel.SetActive(false);

        _currentDayIndex++;
        StartShift();
    }

    // =========================================================
    // AKTUALIZACJA UI
    // =========================================================

    private void UpdateCandleUI()
    {
        if (candleTimerSlider != null)
            candleTimerSlider.value = Mathf.Clamp01(currentCandleWax / maxCandleWax);
    }

    private void UpdateInkUI()
    {
        if (inkAmountSlider != null)
            inkAmountSlider.value = Mathf.Clamp01((float)currentInk / maxInk);

        if (inkAmountText != null)
            inkAmountText.text = $"{currentInk} / {maxInk}";
    }

    private void UpdateDucatsUI()
    {
        string formatted = $"Ducats: {ducats}";

        if (ducatsText != null)
            ducatsText.text = formatted;

        if (shopDucatsText != null)
            shopDucatsText.text = formatted;
    }

    private void UpdateStatusUI()
    {
        if (kingMoodSlider != null)
            kingMoodSlider.value = kingMood / 100f;

        if (peasantMoodSlider != null)
            peasantMoodSlider.value = peasantMood / 100f;
    }

    private void UpdateProgressUI()
    {
        if (dayProgressText != null)
        {
            int totalDocs = days[_currentDayIndex].documents.Count;
            dayProgressText.text = $"Day {_currentDayIndex + 1}/{days.Count} | Letter {_currentDocIndex + 1}/{totalDocs}";
        }
    }


}