# README pictures

`docs/howtouse.gif` (English) and `docs/howtouse_kor.gif` (Korean) are not screen recordings.
They are the drawn demo of the website (`docs/assets/site.js`), played through a fixed story and
photographed frame by frame in a headless browser. Make them again whenever the website's demo changes.

```
pip install -r tools/readme-gif/requirements.txt
python tools/readme-gif/make.py          # both, into docs/
python tools/readme-gif/make.py ko       # one of them
python tools/readme-gif/make.py --out some/folder --keep-frames some/frames
```

Needs Python 3.10 or later and Edge or Chrome. Set `GROUPA_BROWSER` to the browser's program file
if it is not found.

| File | What it does |
|---|---|
| `make.py` | Records and builds both pictures |
| `capture.py` | Opens the page in the browser and saves one PNG every 40 ms of the story's own clock |
| `capture.html` | The page: the website's style and script, nothing else around the stage |
| `story.js` | What happens: a click, the hotkey and a number key, the groups, a search |
| `build_gif.py` | PNG frames to one GIF, then reads the GIF back and compares every frame |

Things to know:

- `capture.py` reads names out of `site.js` (`buildStage`, `openPopup`, ...). If those are renamed,
  change `EXPORT` in `capture.py` and the calls in `story.js`.
- The loop starts at frame 55 (`FIRST_FRAME` in `make.py`), where the popup is open, so the still
  picture GitHub shows before the GIF plays says something. Check it again when the story changes.
- The palette has 255 colours: 96 for the wallpaper's gradient, the ones the drawn parts use most as
  they are, the rest spread over what remains. `TASKBAR_TOP` in `build_gif.py` is where the drawn
  taskbar starts.
- Two recordings can differ in a few anti-aliased pixels of text, so a new file is not always
  byte for byte the old one.
