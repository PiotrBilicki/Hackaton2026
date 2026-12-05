using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "PlayerStatus", menuName = "Scriptable Objects/PlayerStatus")]
public class PlayerStatus : ScriptableObject
{
    [Header("Zasoby i Ekonomia")]
    public float maxCandleWax = 60f;
    public float currentCandleWax = 60f;
    public int maxInk = 3;
    public int currentInk = 3;
    public int ducats = 0;
    public int baseDailyWage = 3; // Symboliczna p³aca od Króla za przetrwany dzieñ


    [Header("Nastroje Œwiata (0 - 100)")]
    [FormerlySerializedAs("kingWrath")]
    public int kingMood = 50;      // <= 0 -> Œciêcie
    public int peasantMood = 50;   // <= 0 -> Nabicie na wid³y

    public int _currentDayIndex = 0;
    public int _currentDocIndex = 0;
    public int _dailyBribesEarned = 0;
    public bool _isShiftActive = false;
}
