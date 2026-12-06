using UnityEngine;
using UnityEngine.UI;

public class ContinueButton : MonoBehaviour
{
    [SerializeField] Button continueButton;
    private void OnEnable()
    {
        Debug.Log(GameManager.instance);
        continueButton.interactable = GameManager.instance.ContinueCanLoad();
    }

    private void OnDisable()
    {
        
    }
}
