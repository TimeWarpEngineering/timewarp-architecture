#region Purpose
// Record one explicitly reviewed port against a committed instance task and changed file.
#endregion

using System.Text;
using System.Text.RegularExpressions;

internal static partial class Sync
{
  static void Port(string id, string card, string file)
  {
    Validate(card);
    Validate(file);
    Match match = Regex.Match(card, @"^kanban/(?:done|in-progress)/(\d+(?:-\d+)*)(?:-[a-z][^/]*)?/task\.md$");
    Require(Regex.IsMatch(id, @"^\d+(-\d+)*$") && match.Success && !file.StartsWith("kanban/") &&
      Clean(card) && Clean(file) && Clean(Ledger) && File.Exists(file) && File.Exists(card), "Commit the task, evidence and ledger first.");
    List<string> lines = File.Exists(Ledger) ? File.ReadAllLines(Ledger).ToList() : [];
    Require(lines.Count(line => Regex.IsMatch(line, @"(?i)^\s*Baseline: task \d+(?:-\d+)* / commit [0-9a-f]{7,40}\s*$")) == 1,
      $"Create and commit {Ledger} with one Baseline: task NNN / commit <sha> line first. See kanban/readme.md.");
    string evidence = Git("log", "-1", "--format=%H", "HEAD", "--", file);
    Require(Git("show", "HEAD:" + card).Split('\n').Any(line => line.Trim() == $"Upstream: timewarp-architecture#{id}")
      && evidence.Length > 0 && Hash(Exec(".", "git", "show", "HEAD:" + file)) == Hash(Read(file)),
      "Need an exact Upstream line and a reviewed file committed in this history.");
    static string[] Cells(string row) => row.Trim().Trim('|').Split('|', StringSplitOptions.TrimEntries);
    int header = lines.FindIndex(x => Cells(x).Contains("Upstream"));
    Require(header >= 0, "Review ledger header.");
    string[] columns = Cells(lines[header]);
    Require(new[] { "Upstream", "Disposition", "Instance ref", "Note" }.All(columns.Contains), "Ledger needs Upstream, Disposition, Instance ref and Note.");
    int end = header + 2;
    int found = -1;
    while (end < lines.Count && lines[end].Contains('|'))
    {
      string[] cells = Cells(lines[end]);
      Require(cells.Length == columns.Length, "Review ambiguous ledger row.");
      string upstream = cells[Array.IndexOf(columns, "Upstream")];
      if (Regex.IsMatch(upstream, $@"^\[?(?:timewarp-architecture)?#?{id}(?:\]\(.*\))?$"))
      {
        Require(found == -1 && cells[Array.IndexOf(columns, "Disposition")] == "deferred", "Already decided or ambiguous. Review ledger.");
        found = end;
      }
      end++;
    }
    string[] row = found == -1 ? new string[columns.Length] : Cells(lines[found]);
    row[Array.IndexOf(columns, "Upstream")] = id;
    row[Array.IndexOf(columns, "Disposition")] = "ported";
    row[Array.IndexOf(columns, "Instance ref")] = Inputs(Baseline)["name"] + "#" + match.Groups[1].Value;
    row[Array.IndexOf(columns, "Note")] = evidence + " " + file.Replace("|", "%7C");
    if (found >= 0) lines.RemoveAt(found);
    lines.Insert(found == -1 ? end : found, "| " + string.Join(" | ", row) + " |");
    Write(Ledger, Encoding.UTF8.GetBytes(string.Join("\n", lines) + "\n"));
  }
}
