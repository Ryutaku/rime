using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

internal sealed class ManualPhraseEntry
{
    internal string Text;
    internal string Code;
    internal string Weight;
}

// File operations are independent of the UI and never access Rime's active DB.
internal static class ManualPhraseStore
{
    internal const string PhraseFileName = "custom_phrase.dict.yaml";
    internal const string DefaultWeight = "100";
    private const string DictHeaderEndMarker = "...";
    private const string BackupPrefix = "custom_phrase-";
    private const string BackupExtension = ".dict.yaml";

    // The app and the Chinese/English state the last request came from. A
    // redeployment rebuilds every input session and terminal apps come back in
    // English, so this is handed to the restore request the Lua side reads.
    internal static string OriginApp;
    internal static bool OriginAscii;

    private static List<string> CreateDefaultHeader()
    {
        return new List<string>(new string[]
        {
            "# Rime dictionary",
            "# 手工自造词：每行依次为文字、字母编码、权重，各字段用一个 Tab 分隔。",
            "# 通过 wubi86.dict.yaml 导入主词库，与主词库共享动态词频排序。",
            "---",
            "name: custom_phrase",
            "version: \"2026.12.22\"",
            "sort: by_weight",
            "columns: [text, code, weight]",
            DictHeaderEndMarker,
            ""
        });
    }

    private static int FindDataStartIndex(IList<string> lines)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].Trim() == DictHeaderEndMarker) return i + 1;
        }
        return 0;
    }

    // One request per deployment; consumed and removed by number_input.lua.
    internal static void WriteStateRestore(string root)
    {
        string app = OriginApp;
        OriginApp = null;
        if (String.IsNullOrEmpty(app)) return;
        string directory = Path.Combine(root, "extensions", "manual_phrase");
        string ready = Path.Combine(directory, "restore-ascii.ready");
        string pending = Path.Combine(directory, "restore-ascii.pending");
        long stamp = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        string body = "RIME_RESTORE_V1\t" + app + "\t" + (OriginAscii ? "1" : "0") + "\t" + stamp;
        Directory.CreateDirectory(directory);
        File.WriteAllText(pending, body, new UTF8Encoding(false));
        if (File.Exists(ready)) File.Delete(ready);
        File.Move(pending, ready);
    }

    internal static ManualPhraseEntry Parse(string line)
    {
        if (String.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("#")) return null;
        string[] fields = line.Split('\t');
        if (fields.Length < 2 || fields[0].Length == 0 || fields[1].Length == 0) return null;
        return new ManualPhraseEntry { Text = fields[0], Code = fields[1], Weight = fields.Length > 2 ? fields[2] : DefaultWeight };
    }

    internal static List<ManualPhraseEntry> Read(string root)
    {
        var result = new List<ManualPhraseEntry>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        string file = Path.Combine(root, PhraseFileName);
        if (!File.Exists(file)) return result;
        string[] lines = File.ReadAllLines(file, Encoding.UTF8);
        int start = FindDataStartIndex(lines);
        for (int i = start; i < lines.Length; i++)
        {
            ManualPhraseEntry entry = Parse(lines[i]);
            if (entry != null && seen.Add(entry.Text + "\t" + entry.Code)) result.Add(entry);
        }
        return result;
    }

    internal static void Add(string root, string text, string entryCode)
    {
        string file = Path.Combine(root, PhraseFileName);
        var result = new List<string>();
        bool found = false;
        if (File.Exists(file))
        {
            string[] lines = File.ReadAllLines(file, Encoding.UTF8);
            int start = FindDataStartIndex(lines);
            for (int i = 0; i < lines.Length; i++)
            {
                if (i < start)
                {
                    result.Add(lines[i]);
                    continue;
                }
                ManualPhraseEntry entry = Parse(lines[i]);
                if (entry != null && entry.Text == text && entry.Code == entryCode)
                {
                    if (!found) result.Add(text + "\t" + entryCode + "\t" + DefaultWeight);
                    found = true;
                }
                else result.Add(lines[i]);
            }
        }
        else
        {
            result = CreateDefaultHeader();
        }
        if (!found) result.Add(text + "\t" + entryCode + "\t" + DefaultWeight);
        Write(root, result);
    }

    internal static bool Delete(string root, ManualPhraseEntry selected)
    {
        string file = Path.Combine(root, PhraseFileName);
        if (!File.Exists(file)) return false;
        string[] lines = File.ReadAllLines(file, Encoding.UTF8);
        int start = FindDataStartIndex(lines);
        var remaining = new List<string>();
        bool removed = false;
        // Re-read at the moment of deletion, preserving words added since listing.
        for (int i = 0; i < lines.Length; i++)
        {
            if (i < start)
            {
                remaining.Add(lines[i]);
                continue;
            }
            ManualPhraseEntry entry = Parse(lines[i]);
            if (entry != null && entry.Text == selected.Text && entry.Code == selected.Code) removed = true;
            else remaining.Add(lines[i]);
        }
        if (removed) Write(root, remaining);
        return removed;
    }

    internal static bool Restore(string root, ManualPhraseEntry selected)
    {
        string file = Path.Combine(root, PhraseFileName);
        var lines = File.Exists(file) ? new List<string>(File.ReadAllLines(file, Encoding.UTF8)) : CreateDefaultHeader();
        int start = FindDataStartIndex(lines);
        for (int i = start; i < lines.Count; i++)
        {
            ManualPhraseEntry entry = Parse(lines[i]);
            if (entry != null && entry.Text == selected.Text && entry.Code == selected.Code) return false;
        }
        lines.Add(selected.Text + "\t" + selected.Code + "\t" + selected.Weight);
        Write(root, lines);
        return true;
    }

    private static void Write(string root, List<string> lines)
    {
        string file = Path.Combine(root, PhraseFileName);
        string temporary = Path.Combine(root, ".manual_phrase-" + Guid.NewGuid().ToString("N") + ".tmp");
        string backups = Path.Combine(root, "backups", "manual_phrase");
        Directory.CreateDirectory(backups);
        string backup = Path.Combine(backups, BackupPrefix + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "-" + Guid.NewGuid().ToString("N") + BackupExtension);
        try
        {
            File.WriteAllLines(temporary, lines.ToArray(), new UTF8Encoding(false));
            if (File.Exists(file)) File.Replace(temporary, file, backup);
            else File.Move(temporary, file);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
