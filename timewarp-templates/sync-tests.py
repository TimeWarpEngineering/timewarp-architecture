"""Exercise the shipped launcher and tool offline using two small releases from the real pack."""
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import zipfile

prefix = "content/templates/TimeWarp.Architecture/"
old, new, future = "2.0.0-beta.41", "2.0.0-beta.46", "2.0.0-beta.47"


def release(version):
    with zipfile.ZipFile(feed / f"TimeWarp.Architecture.{version}.nupkg", "w") as package:
        for path in source.namelist():
            if path.startswith(prefix + ".sync/") or path == prefix + ".template.config/template.json":
                content = source.read(path)
                if path.endswith("template.json") and version == old:
                    definition = json.loads(content)
                    del definition["guids"]
                    del definition["symbols"]["tenancy"]
                    content = json.dumps(definition).encode()
                if path.endswith("template.json") and version == future:
                    definition = json.loads(content)
                    definition["symbols"]["futureOption"] = {"type": "parameter", "datatype": "bool", "defaultValue": "false"}
                    content = json.dumps(definition).encode()
                if path.endswith("baseline.json"):
                    if version == old:
                        inputs = json.loads(content)
                        del inputs["tenancy"]
                        content = json.dumps(inputs).encode()
                    content = re.sub(b'"version": "[^"]+"', f'"version": "{version}"'.encode(), content)
                package.writestr(path, content)
            if path.endswith(".nuspec") and "/" not in path:
                package.writestr(path, re.sub(b"<version>[^<]+", b"<version>" + version.encode(), source.read(path)))
        files = {"feature.txt": "one\ntwo\nthree\nfour\nfive\n", "port.txt": "old", "overlap": "old",
                 "appsettings.json": "{}", "obsolete": "obsolete", "delete": "delete", "move": "move",
                 "collide": "collide", "data/rows": "data"}
        files["data-protection/service.cs"] = "void Run(CancellationToken token = default) {}"
        files["credentials.cs"] = 'string password = "PRIVATE_VALUE";'
        files["settings.json"] = "{}"
        if version == new:
            files["data-protection/service.cs"] = "void Run(CancellationToken cancellationToken = default) {}"
            files["credentials.cs"] = 'string password = "changed";'
            files["settings.json"] = '{"ported":true}'
            files.update({"feature.txt": "one\ntwo\nthree\nfour\nupstream\n", "port.txt": "ported",
                          "added": "added", "overlap": "upstream", "appsettings.json": '{"key":1}',
                          "data/rows": "new", "moved": files.pop("move"), "collision": files.pop("collide")})
            del files["obsolete"], files["delete"]
        for name, content in files.items():
            package.writestr(prefix + name, content)


def run(*args, fail=False):
    result = subprocess.run(args, cwd=app, text=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    assert "PRIVATE_VALUE" not in result.stdout
    assert (result.returncode != 0) == fail, (args, result.stdout)
    return result.stdout


def sync(*args, **options):
    return run("sh", ".sync/dev", "sync", *args, **options)


def commit():
    run("git", "add", "-A")
    run("git", "-c", "user.name=Fixture", "-c", "user.email=fixture@example.org", "commit", "-qm", "fixture")


def put(path, content):
    (app / path).parent.mkdir(parents=True, exist_ok=True)
    (app / path).write_text(content)


def token(text, label="preview"):
    return re.search("^" + label + r" ([0-9A-F]{64})$", text, re.M)[1]


with tempfile.TemporaryDirectory() as temp, zipfile.ZipFile(sys.argv[1]) as source:
    feed = Path(temp)
    app = feed / "instance"
    app.mkdir()
    os.environ.update(SYNC_FEED=temp, DOTNET_CLI_HOME=temp, NUGET_PACKAGES=str(feed / "cache"),
                      DOTNET_NOLOGO="1", DOTNET_CLI_TELEMETRY_OPTOUT="1")
    os.environ["PATH"] = os.pathsep.join(p for p in os.get_exec_path() if not (Path(p) / "ganda").exists())
    assert not shutil.which("ganda")
    release(old)
    release(new)
    release(future)
    run("dotnet", "new", "install", str(feed / f"TimeWarp.Architecture.{old}.nupkg"))
    run("dotnet", "new", "timewarp-architecture", "--no-update-check", "-n", "Fixture.App", "--api", "false", "-o", ".")
    run("git", "init", "-q")
    put("Directory.Build.props", "<broken")
    put("NuGet.Config", "<broken")
    put("broken.csproj", "<broken")
    commit()
    baseline = app / ".sync/baseline.json"
    assert json.loads(baseline.read_text())["api"].lower() == "false"
    installed = Path("bin/dev").resolve()
    cli = str(installed) if installed.exists() else shutil.which("dev")
    assert cli and "Baseline " + old in run(cli, "sync", "status")
    assert "local " not in sync("status")
    assert "SYNC_FEED" in sync("diff", "2.0.0-beta.45", fail=True)
    assert "newer TimeWarp.Sync" in sync("diff", future, fail=True)
    baseline.rename(feed / "inputs.json")
    assert "rebaseline" in sync("status", fail=True)
    preview = sync("rebaseline", "../inputs.json")
    sync("rebaseline", "../inputs.json", token(preview))
    put("feature.txt", "local\ntwo\nthree\nfour\nfive\n")
    put("port.txt", "ported")
    card = "kanban/done/072-port/task.md"
    put(card, "Upstream: timewarp-architecture#215\n")
    ledger_path = "kanban/upstream/timewarp-architecture.md"
    unrelated = ("| 631 | Conditional | n/a | | #if (api || grpc) |\n"
                 "| 719 | Previous | ported | Fixture.App#071 | previously deferred |\n")
    table = ("| Upstream | Title | Disposition | Instance ref | Note |\n|---|---|---|---|---|\n"
             + unrelated + "| 215 | API \\| RPC | deferred | | review |\n| 216 | Later | deferred | | later |\n")
    put("settings.json", '{"ported":true}')
    put("delete", "local")
    put("collision", "ours")
    put("overlap", "ours")
    put("appsettings.json", '{"secret":"PRIVATE_VALUE"}')
    commit()
    evidence = run("git", "rev-parse", "HEAD").strip()
    assert "Baseline: task" in sync("port", "215", card, "port.txt", fail=True)
    assert not (app / ledger_path).exists()
    put(ledger_path, table)
    commit()
    assert "Baseline: task" in sync("port", "215", card, "port.txt", fail=True)
    assert (app / ledger_path).read_text() == table
    ledger_start = "Baseline: task 214 / commit 1a2b3c4d\n\n"
    ambiguous = ledger_start + table.replace("review |", "review | extra |")
    put(ledger_path, ambiguous)
    commit()
    assert "line 7" in sync("port", "215", card, "port.txt", fail=True)
    assert (app / ledger_path).read_text() == ambiguous
    put(ledger_path, ledger_start + table)
    commit()
    sync("port", "215", card, "missing", fail=True)
    sync("port", "215", card, "port.txt")
    ledger = (app / "kanban/upstream/timewarp-architecture.md").read_text()
    assert evidence + " port.txt" in ledger
    assert unrelated.encode() in (app / ledger_path).read_bytes()
    assert r"| 215 | API \| RPC | ported | Fixture.App#072 |" in ledger
    assert "216 | Later | deferred" in ledger
    before = run("git", "status", "--porcelain")
    report = sync("diff", new, fail=True)
    for output in [sync("status"), report]:
        assert re.findall(r"^deferred upstream .*$", output, re.M) == ["deferred upstream 216"], output
    for expected in ["conflict D delete", "conflict rename collide", "conflict M overlap", "protected decision M appsettings", "protected decision M data", "already M port.txt",
                     "already M settings.json", "protected decision M credentials.cs"]:
        assert expected in report, report
    assert before == run("git", "status", "--porcelain")
    put(".sync/keep", "credentials.cs\nappsettings.json\ndata/rows\ncollide\ndelete\noverlap\n")
    commit()
    put("unrelated", "staged")
    run("git", "add", "unrelated")
    put("unrelated", "unstaged")
    put("untracked", "first")
    preview = token(sync("diff", new))
    put("untracked", "second")
    assert "Stale" in sync("apply", new, preview, fail=True)
    preview = token(sync("diff", new))
    result = token(sync("apply", new, preview), "result")
    assert (app / "feature.txt").read_text() == "local\ntwo\nthree\nfour\nupstream\n"
    assert "cancellationToken = default" in (app / "data-protection/service.cs").read_text()
    assert "PRIVATE_VALUE" in (app / "credentials.cs").read_text()
    assert (app / "moved").read_text() == "move" and not (app / "move").exists()
    assert not (app / "obsolete").exists() and (app / "added").exists()
    assert (app / "data/rows").read_text() == "data" and "PRIVATE_VALUE" in (app / "appsettings.json").read_text()
    assert run("git", "show", ":unrelated") == "staged" and (app / "unrelated").read_text() == "unstaged"
    assert (app / "untracked").read_text() == "second"
    sync("apply", new, preview, fail=True)
    sync("verify", new, result, fail=True)
    assert old in baseline.read_text()
    commit()
    sync("verify", new, result)
    assert new in baseline.read_text() and (app / "kanban/upstream/timewarp-architecture.md").read_text() == ledger
    assert json.loads(baseline.read_text())["tenancy"].lower() == "false"
    run("dotnet", "new", "install", str(feed / f"TimeWarp.Architecture.{new}.nupkg"), "--force")
    app = feed / "tenant"
    app.mkdir()
    run("dotnet", "new", "timewarp-architecture", "--no-update-check", "-n", "Tenant.App", "--tenancy", "true", "-o", ".")
    run("git", "init", "-q")
    commit()
    baseline = app / ".sync/baseline.json"
    inputs = json.loads(baseline.read_text())
    assert inputs.pop("tenancy").lower() == "true"
    assert "local " not in sync("status")
    baseline.write_text(json.dumps(inputs))
    sync("status", fail=True)
    print("Portable sync passed")
