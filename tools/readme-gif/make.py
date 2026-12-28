"""Makes the two README pictures again: docs/howtouse.gif (English) and docs/howtouse_kor.gif (Korean).

usage: make.py [--out <folder>] [--keep-frames <folder>] [en] [ko]
"""
import argparse, pathlib, tempfile

from build_gif import build
from capture import capture

DOCS = pathlib.Path(__file__).resolve().parents[1].parent / "docs"
NAMES = {"en": "howtouse.gif", "ko": "howtouse_kor.gif"}
FRAME_MS = 40
FIRST_FRAME = 55    # the loop starts with the popup open and the pointer on the taskbar button


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("langs", nargs="*", metavar="lang", help="en, ko (both when left out)")
    parser.add_argument("--out", type=pathlib.Path, default=DOCS, help="where the GIFs go (docs/ when left out)")
    parser.add_argument("--keep-frames", type=pathlib.Path, help="keep the recorded PNG frames in this folder")
    args = parser.parse_args()
    for lang in args.langs:
        if lang not in NAMES:
            parser.error("no such picture: %s (en, ko)" % lang)

    args.out.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="groupa-frames-") as temp:
        frames = args.keep_frames or pathlib.Path(temp)
        for lang in args.langs or list(NAMES):
            capture(lang, frames / lang, FRAME_MS)
            build(frames / lang, args.out / NAMES[lang], FRAME_MS, FIRST_FRAME)


if __name__ == "__main__":
    main()
