using System.Collections.Generic;
using UnityEngine;

public class CensorRoomManager : MonoBehaviour
{
    [Header("Referencje UI")]
    [SerializeField] private ParchmentView parchmentView;

    [Header("Dokumenty na dzisiejszą zmianę")]
    [SerializeField] private List<DocumentData> dailyDocuments;

    [Header("Zasoby Komnaty")]
    public float maxCandleWax = 100f;
    public float currentCandleWax = 100f;
    public float waxBurnRate = 2f; // Ile wosku znika na sekundę
    public int maxInk = 8;
    public int currentInk = 8;

    [Header("Statusy Świata (0 - 100)")]
    public int kingWrath = 20;      // >= 100 -> Ścięcie
    public int kingSuspicion = 0;   // >= 100 -> Zdrada
    public int peasantMood = 50;    // <= 0   -> Bunt chłopski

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

        // Topnienie świecy w czasie rzeczywistym
        currentCandleWax -= waxBurnRate * Time.deltaTime;
        if (currentCandleWax <= 0f)
        {
            currentCandleWax = 0f;
            OnCandleBurnedOut();
        }
    }

    public void StartShift()
    {
        currentCandleWax = maxCandleWax;
        currentInk = maxInk;
        _currentDocIndex = 0;
        _isShiftActive = true;

        LoadCurrentDocument();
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

    // Wywoływane po kliknięciu słowa na pergaminie
    private bool HandleTokenClick(DocumentToken token)
    {
        if (!_isShiftActive) return false;

        // Cofnięcie cenzury (opcjonalne - np. kosztuje dodatkowy atrament albo jest zablokowane)
        if (token.isRedacted) return false;

        if (currentInk >= token.inkCost)
        {
            currentInk -= token.inkCost;
            token.isRedacted = true;
            // Tutaj odpal dźwięk skrobania/pióra!
            return true;
        }

        Debug.Log("Brak atramentu w kałamarzu!");
        return false;
    }

    // Podepnij tę metodę pod przycisk UI "Przybij Pieczęć / Wyślij"
    public void SealAndSendCurrentDocument()
    {
        if (!_isShiftActive || _currentDocIndex >= dailyDocuments.Count) return;

        EvaluateDocument(dailyDocuments[_currentDocIndex]);
        CheckGameOverConditions();

        _currentDocIndex++;
        LoadCurrentDocument();
    }

    private void EvaluateDocument(DocumentData doc)
    {
        foreach (var token in doc.tokens)
        {
            if (!token.isEditable) continue;

            if (token.tags.HasFlag(WordTag.Ego) && !token.isRedacted)
                kingWrath += token.egoAngryPenalty;

            if (token.tags.HasFlag(WordTag.Info) && token.isRedacted)
                kingSuspicion += token.infoMissingPenalty;

            if (token.tags.HasFlag(WordTag.Peasant))
                peasantMood += token.isRedacted ? token.peasantImpact : -token.peasantImpact;
        }

        kingWrath = Mathf.Clamp(kingWrath, 0, 100);
        kingSuspicion = Mathf.Clamp(kingSuspicion, 0, 100);
        peasantMood = Mathf.Clamp(peasantMood, 0, 100);

        Debug.Log($"Po dokumencie -> Gniew Króla: {kingWrath} | Podejrzenia: {kingSuspicion} | Chłopstwo: {peasantMood}");
    }

    private void OnCandleBurnedOut()
    {
        Debug.Log("Świeca zgasła! Reszta dokumentów idzie bez cenzury lub w ciemności!");
        // Tutaj możesz np. wymusić natychmiastowe wysłanie reszty stosu bez cenzury
        while (_currentDocIndex < dailyDocuments.Count)
        {
            EvaluateDocument(dailyDocuments[_currentDocIndex]);
            _currentDocIndex++;
        }
        CheckGameOverConditions();
        EndShift();
    }

    private void CheckGameOverConditions()
    {
        if (kingWrath >= 100) Debug.LogError("GAME OVER: Ścięty za obrazę majestatu!");
        if (kingSuspicion >= 100) Debug.LogError("GAME OVER: Powieszony za zdradę i zatajanie faktów!");
        if (peasantMood <= 0) Debug.LogError("GAME OVER: Chłopi spalili zamek!");
    }

    private void EndShift()
    {
        _isShiftActive = false;
        Debug.Log("Koniec dnia! Czas na podsumowanie i sklepik z ulepszeniami.");
    }
}