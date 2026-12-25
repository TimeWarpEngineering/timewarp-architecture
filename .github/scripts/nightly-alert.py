"""Track a scheduled template smoke incident until the next green run."""
import json
import os
import re
import subprocess
from pathlib import Path

TITLE = "Nightly template tests failed"
ASSIGNEE = "StevenTCramer"


def api(path, **payload):
    args = ["gh", "api", "repos/{owner}/{repo}/" + path]
    if payload:
        args.extend(["--method", "PATCH" if re.fullmatch(r"issues/\d+", path) else "POST", "--input", "-"])
    else:
        args.extend(["--paginate", "--slurp"])
    return json.loads(subprocess.check_output(args, input=json.dumps(payload).encode() if payload else None))


def failures(log):
    variants = {}
    current = "Before generation"
    for line in re.sub(r"\x1b\[[0-9;]*m", "", log).splitlines():
        if match := re.search(r"── Generate (Smoke\w+) ──", line):
            current = match[1]
        elif match := re.search(r"\bfailed (\w+) \(", line):
            variants.setdefault(current, set()).add(match[1])
        elif "Template smoke FAILED — " in line:
            reason = line.partition("Template smoke FAILED — ")[2].strip()
            for name in re.findall(r"\bSmoke\w+", reason) or [reason]:
                variants.setdefault(name, set())
    return "\n".join(f"- {name} — " + (", ".join(sorted(tests)) or "no test name reported")
                     for name, tests in variants.items())


def report(run):
    pages = api("issues?state=open&creator=github-actions%5Bbot%5D&per_page=100")
    issue = next((item for page in pages for item in page if item["title"] == TITLE), None)
    status = run["conclusion"]
    link = f"[Run {run['id']}]({run['html_url']})"
    if status == "success":
        if issue:
            api(f"issues/{issue['number']}", state="closed", body=issue["body"] + f"\n\nRecovered in {link}.")
        return

    details = ""
    try:
        jobs = api(f"actions/runs/{run['id']}/attempts/{run['run_attempt']}/jobs")
        for page in jobs:
            for job in page["jobs"]:
                if job["name"] == "template-smoke":
                    log = subprocess.check_output(
                        ["gh", "api", "--allow-escape-sequences", f"repos/{{owner}}/{{repo}}/actions/jobs/{job['id']}/logs"],
                        text=True, errors="replace")
                    details = failures(log)
    except subprocess.CalledProcessError:
        # Cancelled jobs can finish without an accessible log. Still notify the owner.
        pass
    body = f"{link} ended with **{status}**.\n\n" + (details or "No variant or test failures reported in the available logs.")
    path = f"issues/{issue['number']}" if issue else "issues"
    api(path, title=TITLE, body=body, assignees=[ASSIGNEE])
    if issue:
        api(f"{path}/comments", body=body)


if __name__ == "__main__":
    report(json.loads(Path(os.environ["GITHUB_EVENT_PATH"]).read_text())["workflow_run"])
