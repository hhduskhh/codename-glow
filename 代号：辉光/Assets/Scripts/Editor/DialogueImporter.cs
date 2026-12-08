using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class DialogueImporter
{
    private const string DataFolder = "Assets/StageThree/Dialogue/";
    private const string DatabasePath = DataFolder + "CheckpointDialogue.asset";

    [MenuItem("Tools/辉光/导入督察对话")]
    public static void Import()
    {
        List<string[]> bindings = ReadTable("Bindings.csv", "triggerId", "dialogueId");
        List<string[]> lines = ReadTable("Lines.csv", "dialogueId", "speaker", "text", "condition");
        Dictionary<string, List<DialogueLine>> linesByDialogue = new Dictionary<string, List<DialogueLine>>();
        foreach (string[] row in lines)
        {
            if (row[0].Length == 0 || row[1].Length == 0 || row[2].Length == 0)
                throw new FormatException("台词的对话 ID、发言人和正文必须填写。");
            if (!Enum.TryParse(row[3], false, out DialogueCondition condition) || condition.ToString() != row[3])
                throw new FormatException($"未知的对话条件：{row[3]}");

            if (!linesByDialogue.TryGetValue(row[0], out List<DialogueLine> dialogueLines))
            {
                dialogueLines = new List<DialogueLine>();
                linesByDialogue.Add(row[0], dialogueLines);
            }

            dialogueLines.Add(new DialogueLine { speaker = row[1], text = row[2], condition = condition });
        }

        HashSet<string> triggerIds = new HashSet<string>();
        List<DialogueSequence> sequences = new List<DialogueSequence>();
        foreach (string[] row in bindings)
        {
            if (row[0].Length == 0 || !triggerIds.Add(row[0]))
                throw new FormatException($"空白或重复的对话触发 ID：{row[0]}");
            if (!linesByDialogue.TryGetValue(row[1], out List<DialogueLine> dialogueLines))
                throw new FormatException($"绑定的对话没有台词：{row[1]}");

            sequences.Add(new DialogueSequence { triggerId = row[0], lines = dialogueLines.ToArray() });
        }

        DialogueDatabase database = AssetDatabase.LoadAssetAtPath<DialogueDatabase>(DatabasePath);
        if (database == null)
        {
            database = ScriptableObject.CreateInstance<DialogueDatabase>();
            AssetDatabase.CreateAsset(database, DatabasePath);
        }

        database.ReplaceSequences(sequences.ToArray());
        EditorUtility.SetDirty(database);
        AssetDatabase.SaveAssetIfDirty(database);
        Debug.Log($"已导入 {sequences.Count} 组督察对话。");
    }

    private static List<string[]> ReadTable(string filename, params string[] header)
    {
        string text = File.ReadAllText(DataFolder + filename, Encoding.UTF8);
        // Excel 导出的字段可能含逗号、换行和双引号。引号内的分隔符属于正文。
        List<string[]> rows = new List<string[]>();
        List<string> fields = new List<string>();
        StringBuilder field = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < text.Length; i++)
        {
            char character = text[i];
            if (character == '"')
            {
                if (quoted && i + 1 < text.Length && text[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else
                {
                    quoted = !quoted;
                }
            }
            else if (!quoted && character == ',')
            {
                fields.Add(field.ToString().Trim());
                field.Clear();
            }
            else if (!quoted && (character == '\r' || character == '\n'))
            {
                AddRow(rows, fields, field);
                if (character == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
            }
            else
            {
                field.Append(character);
            }
        }

        if (quoted) throw new FormatException($"{filename} 有未闭合的引号。");
        AddRow(rows, fields, field);
        if (rows.Count < 2) throw new FormatException($"{filename} 缺少表头或数据。");
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Length != header.Length)
                throw new FormatException($"{filename} 第 {i + 1} 行列数不正确。");
        }
        for (int i = 0; i < header.Length; i++)
        {
            if (rows[0][i] != header[i]) throw new FormatException($"{filename} 的表头不正确。");
        }

        rows.RemoveAt(0);
        return rows;
    }

    private static void AddRow(List<string[]> rows, List<string> fields, StringBuilder field)
    {
        string value = field.ToString().Trim();
        if (fields.Count > 0 || value.Length > 0)
        {
            fields.Add(value);
            rows.Add(fields.ToArray());
        }

        fields.Clear();
        field.Clear();
    }
}
