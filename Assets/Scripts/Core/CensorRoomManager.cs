using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

public class CensorRoomManager : MonoBehaviour
{
    [Header("Referencje Pergaminu")]
    [SerializeField] private ParchmentView parchmentView;

    [Header("Elementy UI Komnaty")]
    [SerializeField] private Slider candleTimerSlider;
    [SerializeField] private Slider inkAmountSlider;
    [SerializeField] private TextMeshProUGUI inkAmountText;


    [Header("Paski Statusów (opcjonalne na start)")]
    [SerializeField] private Slider kingWrathSlider;
    [SerializeField] private Slider peasantMoodSlider;

    [Header("Dokumenty na dzisiejszą zmianę")]
    [SerializeField] private List<DocumentData> dailyDocuments;

    [Header("Zasoby Komnaty")]
    public float maxCandleWax = 60f; // Czas w sekundach na zmianę
    public float currentCandleWax = 60f;
    public int maxInk = 3;           // Dopasowane do 3 ikon PEN na scenie
    public int currentInk = 3;

    [Header("Statusy Świata (0 - 100)")]
    public int kingWrath = 20;       // >= 100 -> Ścięcie
    public int kingSuspicion = 0;    // >= 100 -> Zdrada
    public int peasantMood = 50;     // <= 0   -> Bunt chłopski

    [Header("Zdarzenia dla Grafika / Audio")]
    public UnityEvent onInkUsed;
    public UnityEvent onDocumentSealed;
    public UnityEvent onShiftEnded;
    public UnityEvent<string> onGameOver; // Przekazuje powód przegranej na ekran końcowy

    private int _currentDocIndex = 0;
    private bool _isShiftActive = false;

    private void Start()
    {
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
            UpdateRoomUI();
            OnCandleBurnedOut();
            return;
        }

        UpdateRoomUI();
    }

    public void StartShift()
    {
        currentCandleWax = maxCandleWax;
        currentInk = maxInk;
        _currentDocIndex = 0;
        _isShiftActive = true;


        UpdateRoomUI();
        UpdateStatusUI();
        LoadCurrentDocument();
        UpdateInkUI();
    }
    private void UpdateInkUI()
    {
        if (inkAmountSlider != null)
            inkAmountSlider.value = Mathf.Clamp01((float)currentInk / maxInk);

        if (inkAmountText != null)
            inkAmountText.text = $"{currentInk} / {maxInk}";
    }
    private void LoadCurrentDocument()
    {
        if (_currentDocIndex < dailyDocuments.Count)
        {
            parchmentView.LoadDocument(dailyDocuments[_currentDocIndex]);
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

            UpdateRoomUI();
            UpdateInkUI();
            onInkUsed?.Invoke();
            return true;
        }

        Debug.Log("Brak atramentu w kałamarzu!");
        return false;
    }

    // Podepnij pod przycisk "Przybij Pieczęć"
    public void SealAndSendCurrentDocument()
    {
        if (!_isShiftActive || _currentDocIndex >= dailyDocuments.Count) return;

        EvaluateDocument(dailyDocuments[_currentDocIndex]);
        UpdateStatusUI();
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

            // 1. Za mało cenzury: obraza majestatu -> Gniew Króla w górę
            if (token.tags.HasFlag(WordTag.Ego) && !token.isRedacted)
                kingWrath += token.egoAngryPenalty;

            // 2. Za dużo cenzury: ukrycie kluczowych faktów -> Gniew Króla w górę (błędne decyzje)
            if (token.tags.HasFlag(WordTag.Info) && token.isRedacted)
                kingWrath += token.infoMissingPenalty;

            // 3. Dylemat moralny: uderza w chłopów albo ich ratuje
            if (token.tags.HasFlag(WordTag.Peasant))
                peasantMood += token.isRedacted ? token.peasantImpact : -token.peasantImpact;
        }

        kingWrath = Mathf.Clamp(kingWrath, 0, 100);
        peasantMood = Mathf.Clamp(peasantMood, 0, 100);
    }

    private void OnCandleBurnedOut()
    {
        Debug.Log("Świeca zgasła! Reszta dokumentów idzie bez cenzury!");
        while (_currentDocIndex < dailyDocuments.Count)
        {
            EvaluateDocument(dailyDocuments[_currentDocIndex]);
            _currentDocIndex++;
        }

        UpdateStatusUI();
        if (!CheckGameOverConditions())
        {
            EndShift();
        }
    }

    private bool CheckGameOverConditions()
    {
        if (kingWrath >= 100)
        {
            TriggerGameOver("Król wpadł w szał przez obrazę majestatu. Zostałeś ścięty.");
            return true;
        }
        if (kingSuspicion >= 100)
        {
            TriggerGameOver("Król odkrył, że zatajasz kluczowe fakty. Powieszono Cię za zdradę.");
            return true;
        }
        if (peasantMood <= 0)
        {
            TriggerGameOver("Chłopstwo wznieciło bunt i spaliło zamek wraz ze skryptorium.");
            return true;
        }
        return false;
    }

    private void TriggerGameOver(string reason)
    {
        _isShiftActive = false;
        Debug.LogError($"GAME OVER: {reason}");
        onGameOver?.Invoke(reason);
    }

    private void EndShift()
    {
        _isShiftActive = false;
        Debug.Log("Koniec zmiany! Wszystkie dokumenty wysłane.");
        onShiftEnded?.Invoke();
    }

    private void UpdateRoomUI()
    {
        if (candleTimerSlider != null)
            candleTimerSlider.value = Mathf.Clamp01(currentCandleWax / maxCandleWax);

        if (inkAmountSlider != null)
            inkAmountSlider.value = Mathf.Clamp01((float)currentInk / maxInk);
    }

    private void UpdateStatusUI()
    {
        if (kingWrathSlider != null) kingWrathSlider.value = kingWrath / 100f;
     
        if (peasantMoodSlider != null) peasantMoodSlider.value = peasantMood / 100f;
    }
}