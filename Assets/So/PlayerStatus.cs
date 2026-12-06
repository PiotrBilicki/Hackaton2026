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

    [Header("Backupy")]
    [SerializeField] float maxCandleWax_Backup = 60f;
    [SerializeField] int maxInk_Backup = 3;
    [SerializeField] int ducats_Backup = 0;
    [SerializeField] int kingMood_Backup = 50;   
    [SerializeField] int peasantMood_Backup = 50;
    [SerializeField] int _currentDayIndex_Backup = 0;

    public void SaveBackup()
    {
        maxCandleWax_Backup = maxCandleWax;
        maxInk_Backup = maxInk;
        ducats_Backup = ducats;
        kingMood_Backup = kingMood;
        peasantMood_Backup = peasantMood;
        _currentDayIndex_Backup = _currentDayIndex;
    }

    public void LoadBackup()
    {
        maxCandleWax = maxCandleWax_Backup;
        maxInk = maxInk_Backup;
        ducats = ducats_Backup;
        kingMood = kingMood_Backup;
        peasantMood = peasantMood_Backup;
        _currentDayIndex = _currentDayIndex_Backup;
    }

    public void Copy(PlayerStatus status)
    {
        maxCandleWax = status.maxCandleWax;
        maxInk = status.maxInk;
        ducats = status.ducats;
        kingMood = status.kingMood;
        peasantMood = status.peasantMood;
        _currentDayIndex = status._currentDayIndex;
    }

    public bool IsEqual(PlayerStatus status)
    {
        return  maxCandleWax == status.maxCandleWax &&
        maxInk == status.maxInk &&
        ducats == status.ducats &&
        kingMood == status.kingMood &&
        peasantMood == status.peasantMood &&
        _currentDayIndex == status._currentDayIndex;
    }

}
