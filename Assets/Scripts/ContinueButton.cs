using UnityEngine;
using UnityEngine.UI;

public class ContinueButton : MonoBehaviour
{
    [SerializeField] private Button continueButton;
    [SerializeField] private GameManager manager;

    private void Awake()
    {
        if (continueButton == null)
            continueButton = GetComponent<Button>();
    }

    private void Start()
    {
        RefreshButtonState();
    }

    private void OnEnable()
    {
        RefreshButtonState();
    }

    private void RefreshButtonState()
    {
        if (continueButton == null) return;

        GameManager activeManager = GameManager.instance != null ? GameManager.instance : manager;
        if (activeManager == null) return;

        continueButton.interactable = activeManager.ContinueCanLoad();
    }
}