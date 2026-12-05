using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

public class GameManager : MonoBehaviour
{
    static GameManager instance;

    [SerializeField] Canvas twiningCanvas;
    [SerializeField] RectTransform twiningImage;

    [SerializeField] VoidBroadcastSO onEnterGame;
    [SerializeField] VoidBroadcastSO onEnterMenu;
    [SerializeField] VoidBroadcastSO onGameClose_Save;

    [SerializeField] private float curtainDuration = 0.5f;

    [SerializeField] UnityEvent onGateOpen;
    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(gameObject);
        DontDestroyOnLoad(twiningCanvas);

        twiningCanvas.overrideSorting = true;
        twiningCanvas.sortingOrder = 10000;

        onEnterGame.eventBroadcast += LoadGame;
        onEnterMenu.eventBroadcast += LoadMenu;
        onGameClose_Save.eventBroadcast += SaveAClose;


        // £adowanie danych
        float MaxCV = PlayerPrefs.GetFloat("MaxCV", 60f);
        int MaxIK = PlayerPrefs.GetInt("MaxIK", 3);
        int Ducats = PlayerPrefs.GetInt("Ducats", 0);
        int KingM = PlayerPrefs.GetInt("KingM", 50);
        int PesM = PlayerPrefs.GetInt("PesM", 50);
        int DayI = PlayerPrefs.GetInt("DayI", 0);

        playerStatus.maxCandleWax = MaxCV;
        playerStatus.maxInk = MaxIK;
        playerStatus.ducats = Ducats;
        playerStatus.kingMood = KingM;
        playerStatus.peasantMood = PesM;
        playerStatus._currentDayIndex = DayI;

    }

    public enum SceneID
    {
        MENU = 0,
        GAME = 1,
        NIGHT= 2,
    }


    IEnumerator SwitchScene(SceneID sceneID)
    {

        Debug.Log("2");
        string sceneName = "";
        switch (sceneID)
        {
            case SceneID.MENU:
                sceneName = "Menu";
                break;
            case SceneID.GAME:
                sceneName = "Game";
                break;
            case SceneID.NIGHT:
                sceneName = "Nigh";
                break;
            default:
                break;

        }

        onGateOpen?.Invoke();
        yield return AnimateCurtain(true);

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        while (!operation.isDone)
        {
            yield return null;
        }

        yield return new WaitForSeconds(1);
        onGateOpen?.Invoke();

        yield return AnimateCurtain(false);
    }

    private IEnumerator AnimateCurtain(bool show)
    {
        RectTransform parent = twiningImage.parent as RectTransform;
        float screenHeight = parent.rect.height;

        Vector2 start = twiningImage.anchoredPosition;

        Vector2 target = start;

        if (show)
        {
            target.y = 0f;           // Opuszczamy kurtynê
        }
        else
        {
            target.y = screenHeight; // Podnosimy kurtynê
        }

        float elapsed = 0f;

        while (elapsed < curtainDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / curtainDuration);

            // SmoothStep
            t = t * t * (3f - 2f * t);

            twiningImage.anchoredPosition =
                Vector2.Lerp(start, target, t);

            yield return null;
        }

        twiningImage.anchoredPosition = target;
    }

    void LoadMenu()
    {
        StartCoroutine(SwitchScene(SceneID.MENU));
        
    }

    void LoadGame()
    {
        StartCoroutine(SwitchScene(SceneID.GAME));
    }

    void LoadEndgame()
    {
        StartCoroutine(SwitchScene(SceneID.GAME));
    }

    void LoadNight()
    {
        StartCoroutine(SwitchScene(SceneID.GAME));
    }


    [SerializeField] PlayerStatus playerStatus;
    void SaveAClose()
    {
        Debug.Log("ss");
        PlayerPrefs.SetFloat("MaxCV", playerStatus.maxCandleWax);
        PlayerPrefs.SetFloat("MaxIK", playerStatus.maxInk);
        PlayerPrefs.SetInt("Ducats", playerStatus.ducats);
        PlayerPrefs.SetInt("KingM", playerStatus.kingMood);
        PlayerPrefs.SetInt("PesM", playerStatus.peasantMood);
        PlayerPrefs.SetInt("DayI", playerStatus._currentDayIndex);
        PlayerPrefs.Save();
    }

    void Start()
    {
        
    }

    void OnDestroy()
    {
        onEnterGame.eventBroadcast -= LoadGame;
        onEnterMenu.eventBroadcast -= LoadMenu;

        if (instance == this)
        {
            instance = null;
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
