using System.Collections.Generic;
using UnityEngine;

// Excel 导出的三列以制表符分隔。同一时段按 rank 排序，一段可跨多页。
public static class WorkdayStory
{
    private const int LineLength = 28;
    private const int LinesPerPage = 4;
    private const string EndMarks = "。！？；";
    private const string ClosingMarks = "，。！？；：、”’）》】……";

    public static List<string> ReadPages(string time)
    {
        var pages = new List<string>();
        TextAsset table = Resources.Load<TextAsset>("WorkdayStory");
        if (table == null)
        {
            Debug.LogWarning("找不到 Resources/WorkdayStory.txt");
            return pages;
        }

        var paragraphs = new SortedDictionary<int, string>();
        foreach (string row in table.text.Split('\n'))
        {
            string[] cells = row.TrimEnd('\r').Split('\t');
            if (cells.Length != 3 || cells[0] != time) continue;
            if (int.TryParse(cells[1], out int rank)) paragraphs[rank] = cells[2];
        }

        foreach (string paragraph in paragraphs.Values)
            SplitParagraph(paragraph, pages);
        return pages;
    }

    // 先确定整页的断行，再开始打字。这样已有的字不会跟着新字移动。
    private static void SplitParagraph(string paragraph, List<string> pages)
    {
        int start = 0;
        while (start < paragraph.Length)
        {
            int end = start;
            for (int line = 0; line < LinesPerPage && end < paragraph.Length; line++)
                end = NextLine(paragraph, end, paragraph.Length);

            // 页尾优先停在完整句子后，避免为了一个很早的句号留下大块空白。
            if (end < paragraph.Length)
            {
                int lastBreak = Mathf.Min(end, paragraph.Length - LineLength);
                for (int i = lastBreak - 1; i >= start + LineLength * 2; i--)
                {
                    if (!EndMarks.Contains(paragraph[i])) continue;
                    if (ClosingMarks.Contains(paragraph[i + 1])) continue;
                    end = i + 1;
                    break;
                }
            }

            string page = "";
            while (start < end)
            {
                int next = NextLine(paragraph, start, end);
                if (page.Length > 0) page += "\n";
                page += paragraph.Substring(start, next - start);
                start = next;
            }
            pages.Add(page);
        }
    }

    private static int NextLine(string text, int start, int limit)
    {
        int end = start + LineLength;
        if (end >= limit) return limit;
        // 最后一行只剩几个字时，把倒数第二行的部分文字一起移下来。
        if (limit - end <= 6) end = start + (limit - start + 1) / 2;
        // 句尾标点不挂在下一行，年份也尽量保持完整。
        while (end > start + 1)
        {
            bool splitsNumber = char.IsDigit(text[end - 1]) && (char.IsDigit(text[end]) || text[end] == 'X');
            if (!splitsNumber && !ClosingMarks.Contains(text[end]) && !"“‘（《【".Contains(text[end - 1])) break;
            end--;
        }
        return end;
    }
}
