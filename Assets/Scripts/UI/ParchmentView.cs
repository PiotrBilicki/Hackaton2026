using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(TextMeshProUGUI))]
public class ParchmentView : MonoBehaviour, IPointerClickHandler
{
    private TextMeshProUGUI _textMesh;
    private DocumentData _currentDoc;

    // Prosty callback do głównego kontrolera gry (sprawdza czy starczy atramentu)
    public System.Func<DocumentToken, bool> OnTokenClicked;

    private void Awake()
    {
        _textMesh = GetComponent<TextMeshProUGUI>();
    }

    public void LoadDocument(DocumentData doc)
    {
        _currentDoc = doc;
        _currentDoc.ResetRuntimeState();
        RenderText();
    }

    public void RenderText()
    {
        if (_currentDoc == null) return;

        StringBuilder sb = new StringBuilder();

        for (int i = 0; i < _currentDoc.tokens.Count; i++)
        {
            var token = _currentDoc.tokens[i];

            if (!token.isEditable)
            {
                sb.Append(token.text);
                continue;
            }

            // Owijamy klikalne słowo w tag <link="indeks">
            sb.Append($"<link=\"{i}\">");

            if (token.isRedacted)
            {
                // Wizualizacja cenzury (czarny blok / przekreślenie w kolorze atramentu)
                string blackedOut = new string('█', token.text.Length);
                sb.Append($"<color=#1A1A1A>{blackedOut}</color>");
            }
            else
            {
                // Lekkie wyróżnienie interaktywnego słowa (lub zostaw taki sam kolor dla wyższego poziomu trudności)
                sb.Append($"<color=#5C1916><u>{token.text}</u></color>");
            }

            sb.Append("</link>");
        }

        _textMesh.text = sb.ToString();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_currentDoc == null) return;

        // Uwaga: jeśli Canvas jest w trybie Screen Space - Overlay, jako kamerę podajemy null.
        // Jeśli Screen Space - Camera, podaj eventData.pressEventCamera.
        int linkIndex = TMP_TextUtilities.FindIntersectingLink(_textMesh, eventData.position, null);

        if (linkIndex != -1)
        {
            TMP_LinkInfo linkInfo = _textMesh.textInfo.linkInfo[linkIndex];
            if (int.TryParse(linkInfo.GetLinkID(), out int tokenIndex))
            {
                DocumentToken clickedToken = _currentDoc.tokens[tokenIndex];

                // Pytamy logikę gry (CensorRoomManager), czy możemy zamazać (np. czy jest atrament)
                if (OnTokenClicked != null && OnTokenClicked.Invoke(clickedToken))
                {
                    RenderText();
                }
            }
        }
    }
}