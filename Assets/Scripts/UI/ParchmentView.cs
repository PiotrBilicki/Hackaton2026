using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(TextMeshProUGUI))]
public class ParchmentView : MonoBehaviour, IPointerClickHandler
{
    [Header("Opcjonalny osobny obiekt na tytuł (zostaw puste, by wyświetlać nad tekstem)")]
    [SerializeField] private TextMeshProUGUI titleText;

    [Header("Wygląd paska cenzury")]
    [SerializeField] private Color inkBarColor = new Color32(26, 26, 26, 255);
    [SerializeField] private float verticalPadding = 2f;

    private TextMeshProUGUI _textMesh;
    private DocumentData _currentDoc;
    private readonly List<Image> _inkBars = new List<Image>();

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
            sb.AppendLine(_currentDoc.documentTitle);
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
                // Ukrywamy same litery bez zmiany ich szerokości, żeby nie ruszyć łamania wierszy
                sb.Append($"<color=#00000000>{token.text}</color>");
            }
            else
            {
                sb.Append($"<color=#5C1916><u>{token.text}</u></color>");
            }

            sb.Append("</link>");
        }

        _textMesh.text = sb.ToString();
        _textMesh.ForceMeshUpdate();
        DrawInkBars();
    }

    private void DrawInkBars()
    {
        for (int i = 0; i < _inkBars.Count; i++)
        {
            _inkBars[i].gameObject.SetActive(false);
        }

        int activeBarCount = 0;
        TMP_TextInfo textInfo = _textMesh.textInfo;

        for (int i = 0; i < textInfo.linkCount; i++)
        {
            TMP_LinkInfo linkInfo = textInfo.linkInfo[i];
            if (!int.TryParse(linkInfo.GetLinkID(), out int tokenIndex)) continue;
            if (tokenIndex < 0 || tokenIndex >= _currentDoc.tokens.Count) continue;

            DocumentToken token = _currentDoc.tokens[tokenIndex];
            if (!token.isRedacted) continue;

            int firstChar = linkInfo.linkTextfirstCharacterIndex;
            int lastChar = firstChar + linkInfo.linkTextLength - 1;

            int currentLine = -1;
            float minX = 0f;
            float maxX = 0f;
            bool hasCharsOnLine = false;

            for (int c = firstChar; c <= lastChar && c < textInfo.characterCount; c++)
            {
                TMP_CharacterInfo charInfo = textInfo.characterInfo[c];

                if (charInfo.lineNumber != currentLine)
                {
                    if (hasCharsOnLine)
                    {
                        PlaceInkBar(ref activeBarCount, currentLine, minX, maxX);
                        hasCharsOnLine = false;
                    }
                    currentLine = charInfo.lineNumber;
                }

                if (char.IsWhiteSpace(charInfo.character)) continue;

                if (!hasCharsOnLine)
                {
                    minX = charInfo.bottomLeft.x;
                    maxX = charInfo.topRight.x;
                    hasCharsOnLine = true;
                }
                else
                {
                    if (charInfo.bottomLeft.x < minX) minX = charInfo.bottomLeft.x;
                    if (charInfo.topRight.x > maxX) maxX = charInfo.topRight.x;
                }
            }

            if (hasCharsOnLine)
            {
                PlaceInkBar(ref activeBarCount, currentLine, minX, maxX);
            }
        }
    }

    private void PlaceInkBar(ref int barIndex, int lineNumber, float minX, float maxX)
    {
        if (lineNumber < 0 || lineNumber >= _textMesh.textInfo.lineCount) return;

        Image bar = GetOrCreateBar(barIndex++);
        bar.gameObject.SetActive(true);
        bar.color = inkBarColor;

        TMP_LineInfo lineInfo = _textMesh.textInfo.lineInfo[lineNumber];
        float minY = lineInfo.descender - verticalPadding;
        float maxY = lineInfo.ascender + verticalPadding;

        RectTransform parentRect = _textMesh.rectTransform;
        RectTransform barRect = bar.rectTransform;

        barRect.anchorMin = parentRect.pivot;
        barRect.anchorMax = parentRect.pivot;
        barRect.pivot = new Vector2(0.5f, 0.5f);
        barRect.anchoredPosition = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
        barRect.sizeDelta = new Vector2(maxX - minX, maxY - minY);
    }

    private Image GetOrCreateBar(int index)
    {
        while (_inkBars.Count <= index)
        {
            GameObject go = new GameObject($"InkBar_{_inkBars.Count}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_textMesh.transform, false);

            Image img = go.GetComponent<Image>();
            img.raycastTarget = false;
            _inkBars.Add(img);
        }

        return _inkBars[index];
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