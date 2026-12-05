using System;
using System.Collections.Generic;
using UnityEngine;

[Flags]
public enum WordTag
{
    None = 0,
    Ego = 1 << 0,      // Zostawienie = spada nastrój Króla
    Info = 1 << 1,     // Zamazanie = spada nastrój Króla (błędne decyzje)
    Peasant = 1 << 2   // Zamazanie = rośnie nastrój Chłopów, zostawienie = spada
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
    public int egoAngryPenalty = 0;
    public int infoMissingPenalty = 0;
    public int peasantImpact = 0;

    [Header("Łapówka (dukaty za zamazanie tego słowa)")]
    public int bribeReward = 0;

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