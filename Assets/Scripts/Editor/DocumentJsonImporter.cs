using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class DocumentJsonImporter : EditorWindow
{
    private TextAsset _jsonFile;
    private string _outputFolder = "Assets/Data/Documents";

    [MenuItem("Tools/Importuj Dokumenty z JSON")]
    public static void ShowWindow()
    {
        GetWindow<DocumentJsonImporter>("Importer Dokumentów");
    }

    private void OnGUI()
    {
        GUILayout.Label("Generator listów (JSON -> ScriptableObject)", EditorStyles.boldLabel);
        _jsonFile = (TextAsset)EditorGUILayout.ObjectField("Plik JSON", _jsonFile, typeof(TextAsset), false);
        _outputFolder = EditorGUILayout.TextField("Folder docelowy", _outputFolder);

        if (GUILayout.Button("Generuj Dokumenty") && _jsonFile != null)
        {
            ImportDocuments(_jsonFile.text, _outputFolder);
        }
    }

    private static void ImportDocuments(string json, string folderPath)
    {
        var batch = JsonUtility.FromJson<DocumentBatchDto>(json);
        if (batch == null || batch.documents == null)
        {
            Debug.LogError("Błędny format pliku JSON!");
            return;
        }

        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            Directory.CreateDirectory(folderPath);
            AssetDatabase.Refresh();
        }

        foreach (var docDto in batch.documents)
        {
            string assetPath = $"{folderPath}/{docDto.fileName}.asset";
            DocumentData asset = AssetDatabase.LoadAssetAtPath<DocumentData>(assetPath);
            bool isNew = asset == null;

            if (isNew)
            {
                asset = ScriptableObject.CreateInstance<DocumentData>();
            }

            asset.documentTitle = docDto.documentTitle;
            asset.tokens = new List<DocumentToken>();

            foreach (var t in docDto.tokens)
            {
                asset.tokens.Add(new DocumentToken
                {
                    bribeReward = t.bribeReward,
                    text = t.text,
                    isEditable = t.isEditable,
                    tags = ParseTags(t.tags),
                    inkCost = t.inkCost,
                    egoAngryPenalty = t.egoAngryPenalty,
                    infoMissingPenalty = t.infoMissingPenalty,
                    peasantImpact = t.peasantImpact
                });
            }

            if (isNew)
            {
                AssetDatabase.CreateAsset(asset, assetPath);
            }
            else
            {
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssetIfDirty(asset);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Wygenerowano {batch.documents.Count} dokumentów w folderze {folderPath}!");
    }

    private static WordTag ParseTags(List<string> tagNames)
    {
        WordTag result = WordTag.None;
        if (tagNames == null) return result;

        foreach (var tag in tagNames)
        {
            if (Enum.TryParse(tag, true, out WordTag parsed))
                result |= parsed;
        }
        return result;
    }

    [Serializable]
    private class DocumentBatchDto
    {
        public List<DocumentDto> documents;
    }

    [Serializable]
    private class DocumentDto
    {
        public string fileName;
        public string documentTitle;
        public List<TokenDto> tokens;
    }

    [Serializable]
    private class TokenDto
    {
        public string text;
        public bool isEditable;
        public List<string> tags;
        public int bribeReward = 0;
        public int inkCost = 1;
        public int egoAngryPenalty = 0;
        public int infoMissingPenalty = 0;
        public int peasantImpact = 0;
    }
}