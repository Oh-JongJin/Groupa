"""Records the README demo frame by frame from a headless Edge or Chrome.

The demo is the drawn one of the website (docs/assets/site.js), played by story.js on a clock
this script moves by hand: one screenshot per step, however long the browser takes over it.

usage: capture.py <lang> <frames dir> [frame ms]
"""
import base64, json, os, pathlib, shutil, socket, subprocess, sys, tempfile, time, urllib.request
from websockets.sync.client import connect

HERE = pathlib.Path(__file__).resolve().parent
ASSETS = HERE.parents[1] / "docs" / "assets"
WIDTH, HEIGHT = 860, 440

# What story.js needs from site.js, which keeps everything to itself
EXPORT = ("window.__G = { TEXT: TEXT, APPS: APPS, GROUPS: GROUPS, buildStage: buildStage, rows: rows, openPopup: openPopup, "
          "openWindow: openWindow, showKeys: showKeys, pointAt: pointAt, moveCursor: moveCursor, setSearch: setSearch, "
          "showGroup: showGroup, setTheme: setTheme, click: click };\n})();")


def browser():
    """GROUPA_BROWSER if set, else the first Edge or Chrome found."""
    places = [os.environ.get("GROUPA_BROWSER")]
    for root in (os.environ.get("ProgramFiles(x86)"), os.environ.get("ProgramFiles"), os.environ.get("LocalAppData")):
        if root:
            places += [os.path.join(root, "Microsoft", "Edge", "Application", "msedge.exe"),
                       os.path.join(root, "Google", "Chrome", "Application", "chrome.exe")]
    places += ["/Applications/Microsoft Edge.app/Contents/MacOS/Microsoft Edge",
               "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"]
    places += [shutil.which(name) for name in ("msedge", "microsoft-edge", "google-chrome", "chromium", "chromium-browser")]
    for place in places:
        if place and os.path.isfile(place):
            return place
    raise SystemExit("No Edge or Chrome found. Set GROUPA_BROWSER to the browser's program file.")


def page(folder):
    """The page that is recorded: the website's script and style, and the story on top."""
    text = (ASSETS / "site.js").read_text(encoding="utf-8")
    head = 'var ASSETS = script && script.src ? script.src.replace(/[^/]*$/, "") : "assets/";'
    assert head in text and text.rstrip().endswith("})();"), "site.js changed: see EXPORT and head in capture.py"
    text = text.replace(head, 'var ASSETS = "%s/";' % ASSETS.as_uri())
    text = text.rstrip()[: -len("})();")] + EXPORT + "\n"
    (folder / "site.capture.js").write_text(text, encoding="utf-8", newline="\n")
    shutil.copyfile(HERE / "story.js", folder / "story.js")
    html = (HERE / "capture.html").read_text(encoding="utf-8").replace("{{ASSETS}}", ASSETS.as_uri())
    (folder / "capture.html").write_text(html, encoding="utf-8", newline="\n")
    return (folder / "capture.html").as_uri()


def free_port():
    with socket.socket() as s:
        s.bind(("127.0.0.1", 0))
        return s.getsockname()[1]


def capture(lang, out, frame_ms=40):
    out = pathlib.Path(out)
    out.mkdir(parents=True, exist_ok=True)
    for old in out.glob("*.png"):
        old.unlink()

    with tempfile.TemporaryDirectory(prefix="groupa-gif-", ignore_cleanup_errors=True) as work:
        work = pathlib.Path(work)
        url = page(work) + "?lang=" + lang
        port = free_port()
        edge = subprocess.Popen([browser(), "--headless=new", "--remote-debugging-port=%d" % port,
                                 "--user-data-dir=%s" % (work / "profile"), "--no-first-run", "--hide-scrollbars",
                                 "--disable-gpu", "--window-size=%d,%d" % (WIDTH, HEIGHT), "about:blank"],
                                stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        try:
            target = None
            for _ in range(60):
                try:
                    pages = json.load(urllib.request.urlopen("http://127.0.0.1:%d/json/list" % port, timeout=2))
                    target = next(p for p in pages if p["type"] == "page")
                    break
                except Exception:
                    time.sleep(0.25)
            assert target, "the browser did not start"

            with connect(target["webSocketDebuggerUrl"], max_size=None) as ws:
                counter = [0]

                def call(method, **params):
                    counter[0] += 1
                    ws.send(json.dumps({"id": counter[0], "method": method, "params": params}))
                    while True:
                        message = json.loads(ws.recv())
                        if message.get("id") == counter[0]:
                            assert "error" not in message, message
                            return message["result"]

                def evaluate(expression):
                    result = call("Runtime.evaluate", expression=expression, awaitPromise=True, returnByValue=True)
                    assert "exceptionDetails" not in result, result
                    return result["result"].get("value")

                call("Page.enable")
                call("Emulation.setDeviceMetricsOverride", width=WIDTH, height=HEIGHT, deviceScaleFactor=1, mobile=False)
                call("Page.navigate", url=url)
                for _ in range(100):
                    time.sleep(0.1)
                    if evaluate("document.readyState === 'complete' && typeof window.__advance === 'function'"):
                        break
                else:
                    raise SystemExit("the page did not load")
                evaluate("document.fonts.ready.then(function () { return true; })")

                index = 0
                done = evaluate("window.__advance(0)")
                while True:
                    shot = call("Page.captureScreenshot", format="png",
                                clip={"x": 0, "y": 0, "width": WIDTH, "height": HEIGHT, "scale": 1})
                    (out / ("%04d.png" % index)).write_bytes(base64.b64decode(shot["data"]))
                    index += 1
                    if done:
                        break
                    assert index < 1500, "the story did not end"
                    done = evaluate("window.__advance(%d)" % frame_ms)
                print(lang, "frames:", index, "=", index * frame_ms / 1000, "s")
                return index
        finally:
            edge.terminate()
            try:
                edge.wait(timeout=10)
            except subprocess.TimeoutExpired:
                edge.kill()


if __name__ == "__main__":
    if len(sys.argv) < 3:
        raise SystemExit(__doc__)
    capture(sys.argv[1], sys.argv[2], int(sys.argv[3]) if len(sys.argv) > 3 else 40)
