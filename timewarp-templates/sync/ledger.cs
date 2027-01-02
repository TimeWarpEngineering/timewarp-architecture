#region Purpose
// Record one explicitly reviewed port against a committed instance task and changed file.
#endregion

using System.Text;
using System.Text.RegularExpressions;

internal static partial class Sync
{
  sealed record LedgerRow(int Index, string[] Cells, string Id, bool Deferred);

  static string[] Cells(string line)
  {
    string text = line.Trim();
    if (text.StartsWith('|')) text = text[1..];
    if (text.EndsWith('|') && !text.EndsWith(@"\|")) text = text[..^1];
    return Regex.Split(text, @"(?<!\\)\|").Select(value => value.Trim()).ToArray();
  }

  static (string[] Columns, List<LedgerRow> Rows, int End) ReadTable(List<string> lines)
  {
    int header = lines.FindIndex(line => Cells(line).Contains("Upstream"));
    if (header < 0) return ([], [], 0);
    string[] columns = Cells(lines[header]);
    int upstream = Array.IndexOf(columns, "Upstream");
    int disposition = Array.IndexOf(columns, "Disposition");
    List<LedgerRow> rows = [];
    int end = header + 2;
    while (end < lines.Count && lines[end].Contains('|'))
    {
      string[] cells = Cells(lines[end]);
      Match task = Regex.Match(cells.ElementAtOrDefault(upstream) ?? "",
        @"^\[?(?:timewarp-architecture)?#?(\d+(?:-\d+)*)(?:\]\(.*\))?$");
      bool deferred = string.Equals(cells.ElementAtOrDefault(disposition), "deferred", StringComparison.OrdinalIgnoreCase);
      rows.Add(new(end, cells, task.Groups[1].Value, deferred));
      end++;
    }
    return (columns, rows, end);
  }

  static void Port(string id, string card, string file)
  {
    Validate(card);
    Validate(file);
    Match match = Regex.Match(card, @"^kanban/(?:done|in-progress)/(\d+(?:-\d+)*)(?:-[a-z][^/]*)?/task\.md$");
    Require(Regex.IsMatch(id, @"^\d+(-\d+)*$") && match.Success && !file.StartsWith("kanban/") &&
      Clean(card) && Clean(file) && Clean(Ledger) && File.Exists(file) && File.Exists(card), "Commit the task, evidence and ledger first.");
    string text = Encoding.UTF8.GetString(Read(Ledger) ?? []);
    List<string> lines = text.Split('\n').ToList();
    Require(lines.Count(line => Regex.IsMatch(line, @"(?i)^\s*Baseline: task \d+(?:-\d+)* / commit [0-9a-f]{7,40}\s*$")) == 1,
      $"Create and commit {Ledger} with one Baseline: task NNN / commit <sha> line first. See kanban/readme.md.");
    string evidence = Git("log", "-1", "--format=%H", "HEAD", "--", file);
    Require(Git("show", "HEAD:" + card).Split('\n').Any(line => line.Trim() == $"Upstream: timewarp-architecture#{id}")
      && evidence.Length > 0 && Hash(Exec(".", "git", "show", "HEAD:" + file)) == Hash(Read(file)),
      "Need an exact Upstream line and a reviewed file committed in this history.");
    var (columns, rows, end) = ReadTable(lines);
    Require(end > 0 && end <= lines.Count && new[] { "Upstream", "Disposition", "Instance ref", "Note" }
      .All(name => columns.Count(column => column == name) == 1), "Ledger needs unique Upstream, Disposition, Instance ref and Note columns.");
    LedgerRow? found = null;
    foreach (LedgerRow candidate in rows.Where(row => row.Id == id))
    {
      Require(found == null && candidate.Cells.Length == columns.Length && candidate.Deferred,
        $"Already decided or ambiguous upstream {id}. Review {Ledger} line {candidate.Index + 1}.");
      found = candidate;
    }
    string[] row = found?.Cells ?? new string[columns.Length];
    row[Array.IndexOf(columns, "Upstream")] = id;
    row[Array.IndexOf(columns, "Disposition")] = "ported";
    row[Array.IndexOf(columns, "Instance ref")] = Inputs(Baseline)["name"] + "#" + match.Groups[1].Value;
    row[Array.IndexOf(columns, "Note")] = evidence + " " + file.Replace("|", "%7C");
    string replacement = "| " + string.Join(" | ", row) + " |";
    if (found != null)
      lines[found.Index] = replacement + (lines[found.Index].EndsWith('\r') ? "\r" : "");
    else
    {
      string ending = lines[end - 1].EndsWith('\r') ? "\r" : "";
      lines.Insert(end, replacement + ending);
    }
    Write(Ledger, Encoding.UTF8.GetBytes(string.Join("\n", lines)));
  }
}
