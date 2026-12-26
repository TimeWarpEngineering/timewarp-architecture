"""Exercise incident decisions without a GitHub token or network calls."""
import json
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
Template smoke FAILED — Contoso.Shop
Template smoke FAILED — template UserSecretsId values
"""


def simulate(status, issues, jobs):
    calls = []

    def github(args, **kwargs):
        path = args[2].removeprefix("repos/{owner}/{repo}/")
        if "--method" in args:
            calls.append((args[args.index("--method") + 1], path, json.loads(kwargs["input"])))
            return "{}"
        if path.startswith("issues?"):
            return json.dumps([issues])
        if path.endswith("/jobs"):
            return json.dumps([{"jobs": jobs}])
        assert args[-1].endswith("/logs")
        return log

    with patch("subprocess.check_output", side_effect=github):
        report(dict(conclusion=status, id=42, run_attempt=1, html_url="https://example.org/42"))
    return calls


[(method, path, opened)] = simulate("failure", [], [{"name": "template-smoke", "id": 11}])
assert method == "POST" and path == "issues" and opened["assignees"] == ["StevenTCramer"]
assert "SmokeDefault — CtrlK_Should_ShowAsk" in opened["body"]
assert "SmokeNoPostgres — Home_Page_Context" in opened["body"]
assert "SmokeWebOnly" in opened["body"] and "Run 42" in opened["body"]
assert "Contoso.Shop" in opened["body"] and "template UserSecretsId values" in opened["body"]
for status in ("cancelled", "timed_out", "failure"):
    update, comment = simulate(status, [issue], [{"name": "template-smoke", "id": 11}])
    assert update[:2] == ("PATCH", "issues/12")
    body = update[2]["body"]
    assert status in body and "Run 42" in body and "SmokeDefault — CtrlK_Should_ShowAsk" in body
    assert comment == ("POST", "issues/12/comments", {"body": body})
_, comment = simulate("cancelled", [issue], [])
assert "cancelled" in comment[2]["body"]
[(method, path, closed)] = simulate("success", [issue], [])
assert method == "PATCH" and path == "issues/12" and closed["state"] == "closed"
assert simulate("success", [], []) == []
