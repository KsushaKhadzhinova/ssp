"""Имитирует нажатие Run в VS Code: для каждой конфигурации из .vscode/launch.json выполняет preLaunchTask (сборку)
и запускает program с args из cwd. Печатает код возврата и последнюю строку вывода."""
import json, os, re, subprocess, sys

root = sys.argv[1]
ws = root.replace("\\", "/")
sub = lambda s: s.replace("${workspaceFolder}", ws)
tasks = {t["label"]: t for t in json.load(open(os.path.join(root, ".vscode/tasks.json"), encoding="utf-8"))["tasks"]}
cfgs = json.load(open(os.path.join(root, ".vscode/launch.json"), encoding="utf-8"))["configurations"]
built = set()
for c in [x for x in cfgs if "вручную" not in x["name"] and "Enter" not in x["name"] and not (len(sys.argv) > 2 and not any(k in x["name"] for k in sys.argv[2:]))]:
    t = tasks[c["preLaunchTask"]]
    if t["label"] not in built:
        r = subprocess.run([t["command"]] + [sub(a) for a in t["args"]], capture_output=True, text=True, encoding="utf-8", errors="replace")
        print(f"[build {t['label']}] rc={r.returncode}")
        if r.returncode:
            print(r.stdout[-800:]); sys.exit(1)
        built.add(t["label"])
    r = subprocess.run(["dotnet", sub(c["program"])] + [sub(a) for a in c.get("args", [])], cwd=sub(c["cwd"]),
                       capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=300, input="\n")
    last = [l for l in (r.stdout + r.stderr).splitlines() if l.strip()][-1:] or [""]
    print(f"[{c['name']}] rc={r.returncode} :: {last[0][:110]}")
