using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class DocumentJsonImporter : EditorWindow
{
    private TextAsset jsonFile;
    private string outputFolder = "Assets/Scripts/Data/GeneratedDocs";
    private bool autoAssignToManager = true;

    [Serializable]
    private class JsonRoot
    {
        public List<JsonDay> days;
    }

    [Serializable]
    private class JsonDay
    {
        public string dayName;
        public List<JsonDocument> documents;
    }

    [Serializable]
    private class JsonDocument
    {
        public string title;
        public List<JsonToken> tokens;
    }

    [Serializable]
    private class JsonToken
    {
        public string text;
        public bool isEditable;
        public string tags;
        public int inkCost;
        public int egoAngryPenalty;
        public int infoMissingPenalty;
        public int peasantImpact;
        public int bribeReward;
    }

    [MenuItem("Tools/Importer Dokumentów")]
    public static void ShowWindow()
    {
        GetWindow<DocumentJsonImporter>("Importer Dokumentów");
    }

    private void OnGUI()
    {
        GUILayout.Label("Generator listów (JSON -> ScriptableObject)", EditorStyles.boldLabel);

        jsonFile = (TextAsset)EditorGUILayout.ObjectField("Plik JSON", jsonFile, typeof(TextAsset), false);
        outputFolder = EditorGUILayout.TextField("Folder docelowy", outputFolder);
        autoAssignToManager = EditorGUILayout.Toggle("Podepnij pod CensorRoomManager", autoAssignToManager);

        GUILayout.Space(8);

        if (GUILayout.Button("Generuj Dokumenty", GUILayout.Height(30)))
        {
            ImportDocuments();
        }
    }

    private void ImportDocuments()
    {
        if (jsonFile == null)
        {
            Debug.LogError("[Importer] Wrzuć plik JSON w pole 'Plik JSON'!");
            return;
        }

        if (string.IsNullOrWhiteSpace(outputFolder) || !outputFolder.StartsWith("Assets"))
        {
            Debug.LogError("[Importer] Folder docelowy musi zaczynać się od 'Assets/...'");
            return;
        }

        JsonRoot root = JsonUtility.FromJson<JsonRoot>(jsonFile.text);
        if (root == null || root.days == null || root.days.Count == 0)
        {
            Debug.LogError("[Importer] Nie udało się sparsować JSON-a lub lista 'days' jest pusta!");
            return;
        }

        EnsureFolderExists(outputFolder);

        var generatedDays = new List<(string dayName, List<DocumentData> docs)>();
        int totalCreated = 0;

        for (int d = 0; d < root.days.Count; d++)
        {
            var jsonDay = root.days[d];
            string dayFolderName = SanitizeFileName(string.IsNullOrWhiteSpace(jsonDay.dayName) ? $"Dzien_{d + 1}" : jsonDay.dayName);
            string dayFolderPath = $"{outputFolder.TrimEnd('/')}/{dayFolderName}";
            EnsureFolderExists(dayFolderPath);

            var dayAssets = new List<DocumentData>();

            if (jsonDay.documents != null)
            {
                for (int i = 0; i < jsonDay.documents.Count; i++)
                {
                    var jsonDoc = jsonDay.documents[i];
                    string safeTitle = SanitizeFileName(string.IsNullOrWhiteSpace(jsonDoc.title) ? $"List_{d + 1}_{i + 1}" : jsonDoc.title);
                    string assetPath = $"{dayFolderPath}/{i + 1:00}_{safeTitle}.asset";

                    // Nadpisuje istniejący asset zachowując jego GUID (bez psucia referencji w scenie)
                    DocumentData asset = AssetDatabase.LoadAssetAtPath<DocumentData>(assetPath);
                    bool isNew = asset == null;
                    if (isNew)
                    {
                        asset = CreateInstance<DocumentData>();
                    }

                    asset.documentTitle = jsonDoc.title;
                    asset.tokens = new List<DocumentToken>();

                    if (jsonDoc.tokens != null)
                    {
                        foreach (var jt in jsonDoc.tokens)
                        {
                            asset.tokens.Add(new DocumentToken
                            {
                                text = jt.text,
                                isEditable = jt.isEditable,
                                tags = ParseTags(jt.tags),
                                inkCost = jt.isEditable && jt.inkCost <= 0 ? 1 : jt.inkCost,
                                egoAngryPenalty = jt.egoAngryPenalty,
                                infoMissingPenalty = jt.infoMissingPenalty,
                                peasantImpact = jt.peasantImpact,
                                bribeReward = jt.bribeReward
                            });
                        }
                    }

                    if (isNew)
                        AssetDatabase.CreateAsset(asset, assetPath);
                    else
                        EditorUtility.SetDirty(asset);

                    dayAssets.Add(asset);
                    totalCreated++;
                }
            }

            generatedDays.Add((jsonDay.dayName, dayAssets));
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (autoAssignToManager)
        {
            AssignToSceneManager(generatedDays);
        }

        Debug.Log($"[Importer] Sukces! Wygenerowano/zaktualizowano {totalCreated} dokumentów w {generatedDays.Count} dniach.");
    }

    private static WordTag ParseTags(string rawTags)
    {
        if (string.IsNullOrWhiteSpace(rawTags))
            return WordTag.None;

        if (Enum.TryParse(rawTags, true, out WordTag parsed))
            return parsed;

        Debug.LogWarning($"[Importer] Nieznany tag '{rawTags}', ustawiono WordTag.None.");
        return WordTag.None;
    }

    private static void AssignToSceneManager(List<(string dayName, List<DocumentData> docs)> generatedDays)
    {
        var manager = FindFirstObjectByType<CensorRoomManager>();
        if (manager == null)
        {
            Debug.LogWarning("[Importer] Nie znaleziono CensorRoomManager na otwartej scenie — dokumenty wygenerowane, ale podepnij je ręcznie.");
            return;
        }

        var so = new SerializedObject(manager);
        var daysProp = so.FindProperty("days");
        daysProp.arraySize = generatedDays.Count;

        for (int i = 0; i < generatedDays.Count; i++)
        {
            var dayElem = daysProp.GetArrayElementAtIndex(i);
            dayElem.FindPropertyRelative("dayName").stringValue = generatedDays[i].dayName;

            var docsProp = dayElem.FindPropertyRelative("documents");
            docsProp.arraySize = generatedDays[i].docs.Count;

            for (int j = 0; j < generatedDays[i].docs.Count; j++)
            {
                docsProp.GetArrayElementAtIndex(j).objectReferenceValue = generatedDays[i].docs[j];
            }
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(manager);
        Debug.Log("[Importer] Automatycznie podpięto wszystkie 5 dni do CensorRoomManager! Zapisz scenę (Ctrl+S).");
    }

    private static void EnsureFolderExists(string folderPath)
    {
        folderPath = folderPath.Replace("\\", "/").TrimEnd('/');
        if (AssetDatabase.IsValidFolder(folderPath)) return;

        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }

    private static string SanitizeFileName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return name.Replace('.', '_').Trim();
    }
}