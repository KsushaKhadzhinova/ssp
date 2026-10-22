# Web view of a lab: source files, notes, search and a runner. Start: python server.py
import json, os, subprocess, threading, uuid
from http.server import ThreadingHTTPServer, BaseHTTPRequestHandler

HERE = os.path.dirname(os.path.abspath(__file__))
LAB = os.path.abspath(os.path.join(HERE, ".."))
N = os.path.basename(LAB)[3:]  # "lab4" -> "4"
NAME = "Lab" + N
PORT = 8100 + int(N)
PROJECT = os.path.join(LAB, NAME)
ALL_MODES = {
    "2": [("Все задания", ""), ("Задание 7 (около 1 ГБ памяти)", "task7"), ("Снимки памяти (ждёт Enter)", "snapshots")],
    "3": [("Основное", ""), ("Дополнительно (extra)", "extra")],
    "4": [("Основное (задания 1-3)", ""), ("Задание 4: поиск утечек", "buggy"), ("Call Tree и свой код", "calltree")],
    "5": [(n, a) for n, a in [("Producer-Consumer", "pc"), ("PC буфер 2", "pc2"), ("PC буфер 10", "pc10"), ("PC 3x4", "pc-more"),
          ("PC items", "pc-items"), ("Deadlock", "deadlock"), ("Deadlock fix", "deadlock-fix"), ("Deadlock timeout", "deadlock-timeout"),
          ("Философы", "philosophers"), ("Философы: порядок", "philosophers-fix"), ("Философы: официант", "philosophers-waiter"),
          ("Философы: таймаут", "philosophers-timeout"), ("Mutex (запускать два раза)", "mutex"), ("Часть 2, зад. 1", "p2t1"),
          ("Часть 2, зад. 2", "p2t2"), ("Часть 2, зад. 3", "p2t3"), ("Часть 2, зад. 4", "p2t4"), ("Часть 2, зад. 5", "p2t5")]],
}
MODES = ALL_MODES[N]
RUNS = {}
OUT = os.path.join(HERE, ".build")  # отдельная папка сборки: запуск не конфликтует с другими запусками Lab4


def build():
    r = subprocess.run(["dotnet", "build", PROJECT, "-c", "Release", "--nologo", "-v", "q", "-o", OUT], capture_output=True)
    return r.returncode == 0


def files():
    out = []
    for folder, ext in ((NAME, ".cs"), ("docs", ".md")):
        d = os.path.join(LAB, folder)
        out += [folder + "/" + f for f in sorted(os.listdir(d)) if f.endswith(ext)]
    return out


def start(arg):
    cmd = ["dotnet", os.path.join(OUT, NAME + ".dll")] + ([arg] if arg else [])
    proc = subprocess.Popen(cmd, cwd=PROJECT, stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, bufsize=0)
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
            run["buf"] += "\n[завершено, код %s]\n" % proc.returncode
            run["done"] = True
            run["cond"].notify_all()

    threading.Thread(target=pump, daemon=True).start()
    rid = uuid.uuid4().hex[:8]
    RUNS[rid] = run
    return rid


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
        path, _, query = self.path.partition("?")
        if path == "/":
            return self.send(200, open(os.path.join(HERE, "index.html"), encoding="utf-8").read(), "text/html")
        if path == "/api/info":
            return self.send(200, json.dumps({"lab": N, "modes": MODES, "files": files()}))
        if path == "/api/search":
            from urllib.parse import unquote_plus
            q = unquote_plus(query[len("q="):]).lower()
            hits = []
            if len(q) >= 2:
                for name in files():
                    for i, line in enumerate(open(os.path.join(LAB, name), encoding="utf-8", errors="replace").read().splitlines(), 1):
                        if q in line.lower():
                            hits.append([name, i, line.strip()[:160]])
                            if len(hits) >= 300:
                                break
            return self.send(200, json.dumps(hits))
        if path == "/api/file":
            from urllib.parse import unquote
            name = unquote(query[len("name="):])
            if name not in files():
                return self.send(404, "")
            return self.send(200, open(os.path.join(LAB, name), encoding="utf-8").read(), "text/plain")
        if path.startswith("/api/stream/"):
            run = RUNS.get(path.rsplit("/", 1)[1])
            if not run:
                return self.send(404, "")
            self.send_response(200)
            self.send_header("Content-Type", "text/event-stream")
            self.send_header("Cache-Control", "no-cache")
            self.end_headers()
            pos = 0
            try:
                while True:
                    with run["cond"]:
                        run["cond"].wait_for(lambda: len(run["buf"]) > pos or run["done"], timeout=15)
                        text, pos, done = run["buf"][pos:], len(run["buf"]), run["done"]
                    if text:
                        self.wfile.write(("data: " + json.dumps(text) + "\n\n").encode())
                    if done:
                        self.wfile.write(b"event: end\ndata: 1\n\n")
                        self.wfile.flush()
                        break
                    self.wfile.flush()
            except (BrokenPipeError, ConnectionResetError):
                pass
            return
        self.send(404, "")

    def do_POST(self):
        body = json.loads(self.rfile.read(int(self.headers.get("Content-Length", 0))) or b"{}")
        if self.path == "/api/rebuild":
            return self.send(200, json.dumps({"ok": build()}))
        if self.path == "/api/run":
            arg = body.get("arg", "")
            if arg not in [m[1] for m in MODES]:
                return self.send(400, "{}")
            return self.send(200, json.dumps({"id": start(arg)}))
        run = RUNS.get(body.get("id"))
        if not run:
            return self.send(404, "{}")
        if self.path == "/api/stdin":
            try:
                run["proc"].stdin.write((body.get("text", "") + "\n").encode())
                run["proc"].stdin.flush()
            except OSError:
                pass
        elif self.path == "/api/stop":
            subprocess.run(["taskkill", "/F", "/T", "/PID", str(run["proc"].pid)], capture_output=True)
        self.send(200, "{}")


if __name__ == "__main__":
    print("Сборка " + NAME + "...")
    print("OK" if build() else "Ошибка сборки (запуск возьмёт прошлую сборку, если она есть)")
    print("Лаба %s: http://localhost:%d" % (N, PORT))
    ThreadingHTTPServer(("127.0.0.1", PORT), H).serve_forever()
