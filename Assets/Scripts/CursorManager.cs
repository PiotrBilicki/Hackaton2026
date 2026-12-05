using UnityEngine;

public class CursorManager : MonoBehaviour
{
    [Header("Cursor")]
    [SerializeField] private Texture2D cursorTexture;

    [SerializeField] private Vector2 hotspot = Vector2.zero;

    private void Awake()
    {
        SetCustomCursor();
    }

    public void SetCustomCursor()
    {
        Cursor.SetCursor(
            cursorTexture,
            hotspot,
            CursorMode.Auto
        );

        Cursor.visible = true;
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
