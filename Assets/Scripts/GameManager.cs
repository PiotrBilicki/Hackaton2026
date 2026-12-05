using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    static GameManager instance;

    [SerializeField] GameObject twiningCanvas;
    [SerializeField] GameObject twiningImage;

    [SerializeField] VoidBroadcastSO onEnterGame;
    [SerializeField] VoidBroadcastSO onEnterMenu;
    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
        DontDestroyOnLoad(gameObject);
        DontDestroyOnLoad(twiningCanvas);

        onEnterGame.eventBroadcast += LoadGame;
        onEnterMenu.eventBroadcast += LoadMenu;
    }



    public enum SceneID
    {
        MENU = 0,
        GAME = 1,
        NIGHT= 2,
    }

    IEnumerator SwitchScene(SceneID sceneID)
    {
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
        Debug.Log(sceneName);
        //twiningCanvas.SetActive(true);
        SceneManager.LoadScene(1);


        yield return new WaitForSeconds(1);
        Debug.Log("sds");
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

    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
