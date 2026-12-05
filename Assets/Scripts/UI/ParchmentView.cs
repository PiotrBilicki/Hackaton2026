using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(TextMeshProUGUI))]
public class ParchmentView : MonoBehaviour, IPointerClickHandler
{
    [Header("Opcjonalny osobny obiekt na tytuł (zostaw puste, by wyświetlać nad tekstem)")]
    [SerializeField] private TextMeshProUGUI titleText;

    private TextMeshProUGUI _textMesh;
    private DocumentData _currentDoc;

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

        if (titleText != null)
        {
            titleText.text = _currentDoc.documentTitle;
        }
        else if (!string.IsNullOrEmpty(_currentDoc.documentTitle))
        {
            sb.AppendLine($"<size=130%><b>{_currentDoc.documentTitle}</b></size>");
            sb.AppendLine();
        }

        for (int i = 0; i < _currentDoc.tokens.Count; i++)
        {
            var token = _currentDoc.tokens[i];

            if (!token.isEditable)
            {
                sb.Append(token.text);
                continue;
            }

            sb.Append($"<link=\"{i}\">");

            if (token.isRedacted)
            {
                string blackedOut = new string('█', token.text.Length);
                sb.Append($"<color=#1A1A1A>{blackedOut}</color>");
            }
            else
            {
                sb.Append($"<color=#5C1916><u>{token.text}</u></color>");
            }

            sb.Append("</link>");
        }

        _textMesh.text = sb.ToString();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_currentDoc == null) return;

        int linkIndex = TMP_TextUtilities.FindIntersectingLink(_textMesh, eventData.position, eventData.pressEventCamera);

        if (linkIndex != -1)
        {
            TMP_LinkInfo linkInfo = _textMesh.textInfo.linkInfo[linkIndex];
            if (int.TryParse(linkInfo.GetLinkID(), out int tokenIndex))
            {
                DocumentToken clickedToken = _currentDoc.tokens[tokenIndex];

                if (OnTokenClicked != null && OnTokenClicked.Invoke(clickedToken))
                {
                    RenderText();
                }
            }
        }
    }
}