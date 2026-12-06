using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

public class GameManager : MonoBehaviour
{
    static GameManager instance;

    [SerializeField] Canvas twiningCanvas;
    [SerializeField] RectTransform twiningImage;

    [SerializeField] VoidBroadcastSO onEnterGame;
    [SerializeField] VoidBroadcastSO onEnterNewGame;

    [SerializeField] VoidBroadcastSO onEnterMenu_LB;
    [SerializeField] VoidBroadcastSO onEnterMenu_SB;
    [SerializeField] VoidBroadcastSO onEnterMenu_RS;
    [SerializeField] VoidBroadcastSO onGameClose_Save;
    // 1. Dodaj to pole pod pozostałymi zmiennymi od kurtyny (ok. linia 22):
    [SerializeField] private ParticleSystem dustParticles; // <-- DODAJ TĘ LINIJKĘ


    [SerializeField] private float curtainDuration = 0.5f;

    [SerializeField] UnityEvent onGateOpen;

    [SerializeField] private GameObject pauseCanvas;
    bool isPaused = false;
    [SerializeField] SceneID currentScene = SceneID.MENU;

    [SerializeField] UnityEvent onMenu;

    [SerializeField] UnityEvent onGame;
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
        DontDestroyOnLoad(pauseCanvas);

        twiningCanvas.overrideSorting = true;
        twiningCanvas.sortingOrder = 10000;

        onEnterGame.eventBroadcast += LoadGame;
        onEnterNewGame.eventBroadcast += LoadNewGame;

        onEnterMenu_LB.eventBroadcast += LoadMenu_LoadBackup;
        onEnterMenu_SB.eventBroadcast += LoadMenu_SaveBackup;
        onEnterMenu_RS.eventBroadcast += LoadMenu_Reset;
        onGameClose_Save.eventBroadcast += SaveAClose;


        // �adowanie danych
        float MaxCV = PlayerPrefs.GetFloat("MaxCV", playerStatusDefautl.maxCandleWax);
        int MaxIK = PlayerPrefs.GetInt("MaxIK", playerStatusDefautl.maxInk);
        int Ducats = PlayerPrefs.GetInt("Ducats", playerStatusDefautl.ducats);
        int KingM = PlayerPrefs.GetInt("KingM", playerStatusDefautl.kingMood);
        int PesM = PlayerPrefs.GetInt("PesM", playerStatusDefautl.peasantMood);
        int DayI = PlayerPrefs.GetInt("DayI", playerStatusDefautl._currentDayIndex);

        playerStatus.maxCandleWax = MaxCV;
        playerStatus.maxInk = MaxIK;
        playerStatus.ducats = Ducats;
        playerStatus.kingMood = KingM;
        playerStatus.peasantMood = PesM;
        playerStatus._currentDayIndex = DayI;
        playerStatus.SaveBackup();

        SetCustomCursor();
        if (dustParticles != null)
        {
            dustParticles.Simulate(0.1f, true, true);
            dustParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        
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

        isPaused = false;
        pauseCanvas.SetActive(isPaused);

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        while (!operation.isDone)
        {
            yield return null;
        }
        if (twiningCanvas != null) // tu nowe 
        {
            twiningCanvas.worldCamera = Camera.main;
        }

        yield return new WaitForSeconds(1);

        switch (sceneID)
        {
            case SceneID.MENU:
                onMenu?.Invoke();
                break;
            case SceneID.GAME:
                onGame?.Invoke();
                break;
            case SceneID.NIGHT:
                sceneName = "Nigh";
                break;
            default:
                break;

        }
        onGateOpen?.Invoke();

        yield return AnimateCurtain(false);

        currentScene = sceneID;
    }

    private IEnumerator AnimateCurtain(bool show)
    {
        RectTransform parent = twiningImage.parent as RectTransform;
        float screenHeight = parent.rect.height;

        Vector2 start = twiningImage.anchoredPosition;

        Vector2 target = start;

        if (show)
        {
            target.y = 0f;           
        }
        else
        {
            target.y = screenHeight; 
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

        // 2. DODAJ TEN BLOK: odpala kurz tylko wtedy, gdy kurtyna opadła (show == true)
        if (show && dustParticles != null)
        {
            dustParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            dustParticles.Play();
        }
    }

    void LoadMenu()
    {
        
        
    }

    void LoadMenu_LoadBackup()
    {
        playerStatus.LoadBackup();
        StartCoroutine(SwitchScene(SceneID.MENU));
    }

    void LoadMenu_SaveBackup()
    {
        playerStatus._currentDayIndex++;
        playerStatus.SaveBackup();
        Save();
        StartCoroutine(SwitchScene(SceneID.MENU));
    }

    void LoadMenu_Reset()
    {
        playerStatus.Copy(playerStatusDefautl);
        playerStatus.SaveBackup();
        Save();
        StartCoroutine(SwitchScene(SceneID.MENU));
    }

    void LoadGame()
    {
        StartCoroutine(SwitchScene(SceneID.GAME));
    }

    void LoadNewGame()
    {
        playerStatus.Copy(playerStatusDefautl);
        playerStatus.SaveBackup();
        Save();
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
    [SerializeField] PlayerStatus playerStatusDefautl;
    void SaveAClose()
    {
        Save();
        

        Application.Quit();
    }

    void Start()
    {
        onMenu?.Invoke();
    }

    void OnDestroy()
    {
        onEnterGame.eventBroadcast -= LoadGame;
        onEnterNewGame.eventBroadcast -= LoadNewGame;

        onEnterMenu_LB.eventBroadcast -= LoadMenu_LoadBackup;
        onEnterMenu_SB.eventBroadcast -= LoadMenu_SaveBackup;
        onEnterMenu_RS.eventBroadcast -= LoadMenu_Reset;

        if (instance == this)
        {
            instance = null;
        }
    }

    void Update()
    {
        if ((Keyboard.current != null &&  Keyboard.current.escapeKey.wasPressedThisFrame) && canPause())
        {
            PauseScreen();
        }
    }


    void PauseScreen()
    {

        isPaused = !isPaused;
        pauseCanvas.SetActive(isPaused);
    }

    bool canPause()
    {
        if (currentScene == SceneID.GAME) return true;
        return false;
    }



    [Header("Cursor")]
    [SerializeField] private Texture2D cursorTexture;

    [SerializeField] private Vector2 hotspot = Vector2.zero;


    public void SetCustomCursor()
    {
        Cursor.SetCursor(
            cursorTexture,
            hotspot,
            CursorMode.Auto
        );

        Cursor.visible = true;
    }

    public void Save() {
        PlayerPrefs.SetFloat("MaxCV", playerStatus.maxCandleWax);
        PlayerPrefs.SetFloat("MaxIK", playerStatus.maxInk);
        PlayerPrefs.SetInt("Ducats", playerStatus.ducats);
        PlayerPrefs.SetInt("KingM", playerStatus.kingMood);
        PlayerPrefs.SetInt("PesM", playerStatus.peasantMood);
        PlayerPrefs.SetInt("DayI", playerStatus._currentDayIndex);
        PlayerPrefs.Save();
    }

    public void ResetCursor()
    {
        Cursor.SetCursor(
            null,
            Vector2.zero,
            CursorMode.Auto
        );
    }


}
