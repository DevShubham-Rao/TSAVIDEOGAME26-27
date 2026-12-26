"""Live arena dashboard. Run: py -3 .arena/live.py  then open http://localhost:8765"""
import html, json, os, http.server, time

ARENA = os.path.dirname(os.path.abspath(__file__))


def run_dir():
    return open(os.path.join(ARENA, "LATEST")).read().strip()


def page():
    d = run_dir()
    s = json.load(open(os.path.join(d, "arena.json")))
    n = s["agents_n"]
    r0 = os.path.join(d, "r0")
    spawned = len([f for f in os.listdir(r0) if f.endswith(".md") and os.path.getsize(os.path.join(r0, f))]) if os.path.isdir(r0) else 0
    alive = sum(a["alive"] for a in s["agents"].values())
    rows = []
    for r in s["rounds"]:
        rd = os.path.join(d, "r%d" % r["n"])
        files = os.listdir(rd) if os.path.isdir(rd) else []
        m = len(r["matches"])
        att = sum(f.endswith(".attack.md") for f in files)
        dfn = sum(f.endswith(".defense.md") for f in files)
        ver = sum(f.endswith(".verdict.json") for f in files)
        done = sum(1 for x in r["matches"] if x["winner"])
        rows.append("<tr><td>Round %s</td><td>%d</td><td>%d/%d</td><td>%d/%d</td><td>%d/%d</td><td>%d/%d</td><td>%s</td></tr>" % (
            r["n"], len(r["alive"]), att, 2 * m, dfn, 2 * m, ver, m, done, m, "closed" if r["closed"] else "live"))
    elim = sorted((a for a in s["agents"].items() if not a[1]["alive"]), key=lambda a: -(a[1]["eliminated_in"] or 0))
    last = ""
    if s["rounds"]:
        cur = s["rounds"][-1]
        last = "".join("<li>%s vs %s &rarr; <b>%s</b>%s</li>" % (x["a"], x["b"], x["winner"] or "&hellip;",
                       (" &mdash; " + html.escape(x["reason"] or "")) if x["winner"] else "") for x in cur["matches"])
    champ = s["champion"]
    return """<!doctype html><meta charset=utf-8><meta http-equiv=refresh content=5><title>Arena live</title>
<style>body{font:14px system-ui;margin:24px;background:#0d1117;color:#e6edf3}table{border-collapse:collapse}td,th{padding:4px 12px;border-bottom:1px solid #30363d;text-align:left}
.bar{height:14px;background:#30363d;width:400px;border-radius:7px;overflow:hidden}.bar i{display:block;height:100%%;background:#3fb950}h1{margin:0 0 8px}small{color:#8b949e}</style>
<h1>Arena: TSA game plan</h1><small>%s &middot; seed %s &middot; refreshes every 5 s &middot; %s</small>
<h3>Spawn: %d / %d solutions written</h3><div class=bar><i style="width:%d%%"></i></div>
<h3>Alive: %d of %d %s</h3>
<table><tr><th>Round</th><th>Entered</th><th>Attacks</th><th>Defenses</th><th>Verdicts</th><th>Decided</th><th>State</th></tr>%s</table>
<h3>Current round matches</h3><ul>%s</ul>""" % (
        html.escape(os.path.basename(d)), s["seed"], time.strftime("%H:%M:%S"), spawned, n, 100 * spawned // n,
        alive, n, ("&mdash; <b>Champion: %s</b>" % champ) if champ else "", "".join(rows) or "<tr><td colspan=7>not started</td></tr>", last)


class H(http.server.BaseHTTPRequestHandler):
    def do_GET(self):
        try:
            body = page().encode()
        except Exception as e:  # state file mid-write: show the error, next refresh recovers
            body = ("<meta http-equiv=refresh content=3>reading state... %s" % html.escape(str(e))).encode()
        self.send_response(200)
        self.send_header("Content-Type", "text/html; charset=utf-8")
        self.end_headers()
        self.wfile.write(body)

    def log_message(self, *a):
        pass


if __name__ == "__main__":
    print(page()[:80])  # self-check: renders once before serving
    http.server.ThreadingHTTPServer(("127.0.0.1", 8765), H).serve_forever()
