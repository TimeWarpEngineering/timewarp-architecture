"""Exercise incident decisions without a GitHub token or network calls."""
import runpy
from pathlib import Path
from unittest.mock import patch

alert = runpy.run_path(str(Path(__file__).with_name("nightly-alert.py")))
report = alert["report"]
issue = {"number": 12, "title": alert["TITLE"], "body": "failure"}
log = """── Generate SmokeDefault ──
2026-12-24T15:26:19Z \x1b[31mfailed\x1b[m CtrlK_Should_ShowAsk (35s)
── Generate SmokeNoPostgres ──
Template smoke FAILED — SmokeDefault
failed Home_Page_Context (24ms)
Template smoke FAILED — SmokeDefault, SmokeNoPostgres, SmokeWebOnly
"""


def simulate(status, issues, jobs):
    calls = []

    def api(path, **payload):
        if payload:
            calls.append((path, payload))
        elif path.startswith("issues?"):
            return [issues]
        else:
            return [{"jobs": jobs}]

    with patch.dict(report.__globals__, api=api), patch("subprocess.check_output", return_value=log):
        report(dict(conclusion=status, id=42, run_attempt=1, html_url="https://example.org/42"))
    return calls


[(path, opened)] = simulate("failure", [], [{"name": "template-smoke", "id": 11}])
assert path == "issues" and opened["assignees"] == ["StevenTCramer"]
assert "SmokeDefault — CtrlK_Should_ShowAsk" in opened["body"]
assert "SmokeNoPostgres — Home_Page_Context" in opened["body"]
assert "SmokeWebOnly" in opened["body"] and "Run 42" in opened["body"]
for status in ("cancelled", "timed_out", "failure"):
    [(path, updated)] = simulate(status, [issue], [])
    assert path == "issues/12" and status in updated["body"]
[(path, closed)] = simulate("success", [issue], [])
assert path == "issues/12" and closed["state"] == "closed"
assert simulate("success", [], []) == []
