using UnityEngine;
using UnityEngine.UI;

public class ContinueButton : MonoBehaviour
{
    [SerializeField] Button continueButton;
    [SerializeField] GameManager manager;
    private void OnEnable()
    {
        Debug.Log(GameManager.instance);
        continueButton.interactable = manager.ContinueCanLoad();
    }

    private void OnDisable()
    {
        
    }
}
