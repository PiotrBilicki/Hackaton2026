using System;
using System.Collections.Generic;
using UnityEngine;

[Flags]
public enum WordTag
{
    None = 0,
    Ego = 1 << 0,      // Zostawienie = rośnie Gniew Króla
    Info = 1 << 1,     // Zamazanie = rosną Podejrzenia (brak danych)
    Peasant = 1 << 2   // Wpływ na nastroje chłopstwa
}

[Serializable]
public class DocumentToken
{
    [TextArea(1, 3)]
    public string text;
    public bool isEditable;
    public WordTag tags;

    [Header("Konsekwencje i koszty")]
    public int inkCost = 1;
    public int egoAngryPenalty = 25;
    public int infoMissingPenalty = 25;
    public int peasantImpact = 15;

    [NonSerialized] public bool isRedacted;
}

[CreateAssetMenu(fileName = "NewDocument", menuName = "GameJam/Document")]
public class DocumentData : ScriptableObject
{
    public string documentTitle;
    public List<DocumentToken> tokens = new List<DocumentToken>();

    public void ResetRuntimeState()
    {
        foreach (var token in tokens)
        {
            token.isRedacted = false;
        }
    }
}