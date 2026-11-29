# Web console: run labs 2-5 from the browser. Start: python server.py  ->  http://localhost:8765
import json, os, subprocess, threading, uuid
from http.server import ThreadingHTTPServer, BaseHTTPRequestHandler

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
LAB5 = [
    ("Producer-Consumer", "pc"), ("PC буфер 2", "pc2"), ("PC буфер 10", "pc10"), ("PC 3x4", "pc-more"), ("PC items", "pc-items"),
    ("Deadlock", "deadlock"), ("Deadlock fix", "deadlock-fix"), ("Deadlock timeout", "deadlock-timeout"),
    ("Философы", "philosophers"), ("Философы: порядок", "philosophers-fix"), ("Философы: официант", "philosophers-waiter"),
    ("Философы: таймаут", "philosophers-timeout"), ("Mutex", "mutex"),
    ("Часть 2, зад. 1", "p2t1"), ("Часть 2, зад. 2", "p2t2"), ("Часть 2, зад. 3", "p2t3"),
    ("Часть 2, зад. 4", "p2t4"), ("Часть 2, зад. 5", "p2t5"),
]
LABS = {
    "lab2": {"title": "Лаба 2: сборка мусора", "modes": [("Все задания", ""), ("Задание 7", "task7"), ("Снимки памяти", "snapshots")]},
    "lab3": {"title": "Лаба 3: рефлексия", "modes": [("Основное", ""), ("Дополнительно", "extra")]},
    "lab4": {"title": "Лаба 4: утечки памяти", "modes": [("Основное", ""), ("Дерево вызовов", "calltree"), ("Buggy", "buggy")]},
    "lab5": {"title": "Лаба 5: потоки", "modes": LAB5},
}
RUNS = {}


def start(lab, arg):
    cwd = os.path.join(ROOT, lab, lab.capitalize())
    cmd = ["dotnet", "run", "-c", "Release", "--nologo"] + (["--", arg] if arg else [])
    proc = subprocess.Popen(cmd, cwd=cwd, stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, bufsize=0)
    run = {"proc": proc, "buf": "", "done": False, "cond": threading.Condition()}

    def pump():
        while True:
            chunk = proc.stdout.read(256)
            if not chunk:
                break
            with run["cond"]:
                run["buf"] += chunk.decode("utf-8", "replace")
                run["cond"].notify_all()
        proc.wait()
        with run["cond"]:
            run["buf"] += "\n[процесс завершён, код %s]\n" % proc.returncode
            run["done"] = True
            run["cond"].notify_all()

    threading.Thread(target=pump, daemon=True).start()
    rid = uuid.uuid4().hex[:8]
    RUNS[rid] = run
    return rid


SKIP_TESTS = {"snapshots", "task7"}  # ждут ввод или держат ~1 ГБ памяти


def start_tests(lab_names):
    """Smoke tests: each mode must exit with code 0 within 90 s with stdin closed."""
    run = {"proc": None, "buf": "", "done": False, "cond": threading.Condition()}

    def emit(s):
        with run["cond"]:
            run["buf"] += s
            run["cond"].notify_all()

    def work():
        ok = bad = 0
        for lab in lab_names:
            emit("== %s ==\n" % lab)
            cwd = os.path.join(ROOT, lab, lab.capitalize())
            for name, arg in LABS[lab]["modes"]:
                if arg in SKIP_TESTS:
                    emit("SKIP  %s\n" % name)
                    continue
                cmd = ["dotnet", "run", "-c", "Release", "--nologo"] + (["--", arg] if arg else [])
                try:
                    r = subprocess.run(cmd, cwd=cwd, stdin=subprocess.DEVNULL, capture_output=True, timeout=90)
                    passed = r.returncode == 0
                    note = "" if passed else " (код %s)" % r.returncode
                except subprocess.TimeoutExpired:
                    passed, note = False, " (таймаут 90 с)"
                ok += passed
                bad += not passed
                emit("%s  %s%s\n" % ("PASS" if passed else "FAIL", name, note))
        emit("\nИтого: %d прошло, %d упало\n" % (ok, bad))
        with run["cond"]:
            run["done"] = True
            run["cond"].notify_all()

    threading.Thread(target=work, daemon=True).start()
    rid = uuid.uuid4().hex[:8]
    RUNS[rid] = run
    return rid


PAGE = open(os.path.join(os.path.dirname(__file__), "index.html"), encoding="utf-8").read()


class H(BaseHTTPRequestHandler):
    def log_message(self, *a):
        pass

    def send(self, code, body, ctype="application/json"):
        b = body.encode()
        self.send_response(code)
        self.send_header("Content-Type", ctype + "; charset=utf-8")
        self.send_header("Content-Length", str(len(b)))
        self.end_headers()
        self.wfile.write(b)

    def do_GET(self):
        if self.path == "/":
            return self.send(200, PAGE, "text/html")
        if self.path == "/api/labs":
            return self.send(200, json.dumps({k: {"title": v["title"], "modes": v["modes"]} for k, v in LABS.items()}))
        if self.path.startswith("/api/stream/"):
            run = RUNS.get(self.path.rsplit("/", 1)[1])
            if not run:
                return self.send(404, "{}")
            self.send_response(200)
            self.send_header("Content-Type", "text/event-stream")
            self.send_header("Cache-Control", "no-cache")
            self.end_headers()
            pos = 0
            try:
                while True:
                    with run["cond"]:
                        run["cond"].wait_for(lambda: len(run["buf"]) > pos or run["done"], timeout=15)
                        text = run["buf"][pos:]
                        pos = len(run["buf"])
                        done = run["done"]
                    if text:
                        self.wfile.write(("data: " + json.dumps(text) + "\n\n").encode())
                    elif not done:
                        self.wfile.write(b": ping\n\n")
                    if done:
                        self.wfile.write(b"event: end\ndata: 1\n\n")
                        self.wfile.flush()
                        break
                    self.wfile.flush()
            except (BrokenPipeError, ConnectionResetError):
                pass
            return
        self.send(404, "{}")

    def do_POST(self):
        body = json.loads(self.rfile.read(int(self.headers.get("Content-Length", 0))) or b"{}")
        if self.path == "/api/run":
            lab, arg = body.get("lab"), body.get("arg", "")
            if lab not in LABS or arg not in [m[1] for m in LABS[lab]["modes"]]:
                return self.send(400, '{"error":"bad lab"}')
            return self.send(200, json.dumps({"id": start(lab, arg)}))
        if self.path == "/api/test":
            labs = [body["lab"]] if body.get("lab") in LABS else list(LABS)
            return self.send(200, json.dumps({"id": start_tests(labs)}))
        run = RUNS.get(body.get("id"))
        if not run or not run["proc"]:
            return self.send(404, "{}")
        if self.path == "/api/stdin":
            try:
                run["proc"].stdin.write((body.get("text", "") + "\n").encode())
                run["proc"].stdin.flush()
            except OSError:
                pass
            return self.send(200, "{}")
        if self.path == "/api/stop":
            subprocess.run(["taskkill", "/F", "/T", "/PID", str(run["proc"].pid)], capture_output=True)
            return self.send(200, "{}")
        self.send(404, "{}")


if __name__ == "__main__":
    print("Web console: http://localhost:8765")
    ThreadingHTTPServer(("127.0.0.1", 8765), H).serve_forever()
