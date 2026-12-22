using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class DialogueImporter
{
    private const string DataFolder = ProjectPaths.DialogueFolder;
    private const string DatabasePath = ProjectPaths.Dialogue;

    [MenuItem("Tools/辉光/导入检查站对话")]
    public static void Import()
    {
        string[] header = { "character", "type", "group", "random",
            "occasion", "reason", "sequence", "text", "nextGroup", "isPause", "isBranch" };
        List<string> mainHeader = new List<string>(header);
        mainHeader.Add("usingTool");
        List<string[]> rows = ReadTable("Dialog.csv", mainHeader.ToArray());
        rows.AddRange(ReadTable("Supplement.csv", header));
        Dictionary<string, List<DialogueLine>> groups = new Dictionary<string, List<DialogueLine>>();
        foreach (string[] row in rows)
        {
            string group = row[2];
            if (group == "" || row[0] == "" || row[7] == "")
                throw new FormatException("组名、角色和台词不能为空。");
            if (!groups.ContainsKey(group)) groups.Add(group, new List<DialogueLine>());
            DialogueLine line = new DialogueLine();
            line.speaker = row[0];
            line.type = row[1];
            // 以角色列为准，避免把检查员的内心独白显示在访客一侧。
            if (line.speaker == "Player") line.type = "player";
            if (row[3] != "") line.weight = float.Parse(row[3], CultureInfo.InvariantCulture);
            if (row[4] != "") line.occasion = int.Parse(row[4]);
            if (row[5] != "") line.reason = int.Parse(row[5]);
            line.sequence = int.Parse(row[6]);
            line.text = row[7];
            line.nextGroup = row[8];
            line.isPause = ReadFlag(row[9]);
            line.isBranch = ReadFlag(row[10]);
            if (row.Length == 12 && ReadFlag(row[11]))
            {
                // 红外旁白显示在核验阶段，玩家看完后仍能直接处置。
                line.isPause = true;
            }
            if (line.isPause) line.condition = DialogueCondition.Decide;
            // 相同序号保留表中先后次序，尤其是两种缺证原因和两种随机回应。
            List<DialogueLine> groupLines = groups[group];
            int index = groupLines.Count;
            while (index > 0 && groupLines[index - 1].sequence > line.sequence) index--;
            groupLines.Insert(index, line);
        }

        // 家庭对白共用递证开场。拼好后再校验，每条路线只递交一次证件。
        JoinStoryOpening(groups, "Fm", "FmDA", "FmDN");
        JoinStoryOpening(groups, "FfF", "FfFMADA", "FfFN");
        JoinStoryOpening(groups, "Ff", "FfMADA", "FfMNDA", "FfN");

        // 女方公共开场末尾也标了暂停。先接上进城结果，只在分支末尾交给玩家处置。
        DialogueLine last = groups["Lf"][groups["Lf"].Count - 1];
        last.isPause = false;
        last.condition = DialogueCondition.Continue;
        JoinStoryOpening(groups, "Lf", "LfY", "LfN");

        // 两段拒绝回应沿用了上一组的序号，其中一段在倒数第二句提前标了 END。
        NormalizeReply(groups["FfMNDAJF"]);
        NormalizeReply(groups["FfNJF"]);

        foreach (string required in new[] { "P", "N", "PJT", "PJF", "Report", "D1S", "D1SJT", "D1SJF", "D2S" })
        {
            if (!groups.ContainsKey(required)) throw new FormatException("缺少对话组 " + required);
        }

        // 教学操作单独配置，补充表沿用原来的 11 列。按序号绑定，避免改台词后失效。
        foreach (string[] step in ReadTable("TutorialSteps.csv", "group", "sequence", "condition"))
        {
            DialogueCondition action = (DialogueCondition)Enum.Parse(typeof(DialogueCondition), step[2]);
            int index = int.Parse(step[1]);
            bool found = false;
            foreach (DialogueLine line in groups[step[0]])
            {
                if (line.sequence != index) continue;
                if (line.condition != DialogueCondition.Continue || found)
                    throw new FormatException("重复或冲突的教学步骤 " + step[0] + index);
                line.condition = action;
                found = true;
            }
            if (!found) throw new FormatException("教学步骤找不到对应台词 " + step[0] + index);
        }

        List<DialogueSequence> sequences = new List<DialogueSequence>();
        foreach (string group in groups.Keys)
        {
            List<DialogueLine> lines = groups[group];
            Validate(group, lines, groups);
            sequences.Add(new DialogueSequence { triggerId = group, lines = lines.ToArray() });
        }
        // 验证通过才写回原资产，场景里的引用保持不变。
        DialogueDatabase database = AssetDatabase.LoadAssetAtPath<DialogueDatabase>(DatabasePath);
        if (database == null)
        {
            database = ScriptableObject.CreateInstance<DialogueDatabase>();
            AssetDatabase.CreateAsset(database, DatabasePath);
        }

        database.ReplaceSequences(sequences.ToArray());
        EditorUtility.SetDirty(database);
        AssetDatabase.SaveAssetIfDirty(database);
        Debug.Log($"已导入 {sequences.Count} 组检查站对话，{rows.Count} 条台词。");
    }

    private static void JoinStoryOpening(Dictionary<string, List<DialogueLine>> groups,
        string opening, params string[] branches)
    {
        List<DialogueLine> prefix = groups[opening];
        prefix[prefix.Count - 1].isBranch = false;
        foreach (string branch in branches)
        {
            List<DialogueLine> lines = groups[branch];
            lines.InsertRange(0, prefix);
            for (int i = 0; i < lines.Count; i++) lines[i].sequence = i + 1;
        }
        groups.Remove(opening);
    }

    private static void NormalizeReply(List<DialogueLine> lines)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            lines[i].sequence = i + 1;
            lines[i].nextGroup = "";
        }
        lines[lines.Count - 1].nextGroup = "END";
    }

    private static bool ReadFlag(string value)
    {
        if (value == "YES") return true;
        if (value == "" || value == "NO") return false;
        throw new FormatException("对话标记应为 YES、NO 或空白 " + value);
    }

    private static void Validate(string group, List<DialogueLine> lines,
        Dictionary<string, List<DialogueLine>> groups)
    {
        HashSet<int> keys = new HashSet<int>();
        foreach (DialogueLine line in lines)
        {
            if (line.nextGroup != "" && line.nextGroup != "END" && !groups.ContainsKey(line.nextGroup))
                throw new FormatException(group + " 跳转目标不存在 " + line.nextGroup);
            if (line.sequence < 1 || line.sequence > lines.Count)
                throw new FormatException(group + " 对话序号无效");
            if (group == "PJF") continue;
            if (line.isBranch != (line.nextGroup == "N") || (line.isBranch && line.isPause))
                throw new FormatException(group + " 递证分支应标记 isBranch，不能同时等待玩家处置");
            if (line.weight != 0 || line.reason >= 0) throw new FormatException(group + " 多余的概率或原因");
            int key = line.sequence;
            if (group == "N")
            {
                key = line.occasion;
                if (!line.isPause || line.sequence != 1) throw new FormatException("递证后应暂停核验");
            }
            if (!keys.Add(key)) throw new FormatException(group + " 重复条件或序号 " + key);
        }
        if (group == "N" && (!keys.Contains(DialogueOccasion.WithDocuments) ||
            !keys.Contains(DialogueOccasion.WithoutDocuments)))
            throw new FormatException("缺少有证或无证回应");
        if (group == "PJF") ValidateRejection(lines);
        DialogueLine last = lines[lines.Count - 1];
        if (!last.isPause && last.nextGroup == "") throw new FormatException(group + " 缺少跳转目标或 END");
    }

    private static void ValidateRejection(List<DialogueLine> lines)
    {
        // 新证件直接使用核验时的理由，补充表只需校验原有证件的台词。
        int[] reasons = new int[(int)InspectionReason.PermitType + 1];
        float total = 0;
        int replies = 0;
        HashSet<int> regular = new HashSet<int>();
        HashSet<int> mistaken = new HashSet<int>();
        foreach (DialogueLine line in lines)
        {
            if (line.isPause) throw new FormatException("拒绝后不能再次等待处置");
            if (line.isBranch != (line.reason >= 0))
                throw new FormatException("拒绝原因句应标记 isBranch，由电脑选择后续回应");
            if (line.occasion == DialogueOccasion.Reaction)
            {
                if (line.sequence != 3 || line.reason >= 0 || !(line.weight > 0 && line.weight <= 1))
                    throw new FormatException("拒绝回应的序号或概率无效");
                total += line.weight;
                replies++;
                continue;
            }
            if (line.weight != 0) throw new FormatException("只有访客的随机回应可以设置概率");
            if (line.occasion == DialogueOccasion.WrongRejection)
            {
                if (!mistaken.Add(line.sequence) || line.reason >= 0 ||
                    (line.sequence == 3) != (line.nextGroup == "END"))
                    throw new FormatException("误拒回应重复或结束位置不正确");
                continue;
            }
            if (line.occasion != DialogueOccasion.Reject) throw new FormatException("拒绝对话时机错误");
            if (line.sequence == 2)
            {
                if (line.reason <= 0 || line.reason >= reasons.Length || line.nextGroup != "")
                    throw new FormatException("无效的拒绝原因 " + line.reason);
                reasons[line.reason]++;
            }
            else if (!regular.Add(line.sequence) || line.reason >= 0 ||
                (line.sequence == 4) != (line.nextGroup == "END"))
                throw new FormatException("拒绝对话重复或结束位置不正确");
        }
        if (!regular.SetEquals(new[] { 1, 4 }) || !mistaken.SetEquals(new[] { 2, 3 }))
            throw new FormatException("缺少拒绝或误拒台词");
        if (replies != 2 || !Mathf.Approximately(total, 1f))
            throw new FormatException("需要两条随机回应，概率之和应为 1");
        for (int i = 1; i < reasons.Length; i++)
        {
            int expected = 1;
            if (i == (int)InspectionReason.MissingCard) expected = 2;
            if (reasons[i] != expected) throw new FormatException("拒绝原因缺失或重复 " + i);
        }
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
