"""Frames -> one looping GIF with a shared palette; unchanged pixels are left transparent.

usage: build_gif.py <frames dir> <out.gif> [frame ms] [first frame] [background colours]
"""
import glob, sys
import numpy as np
from PIL import Image

TRANSPARENT = 255
TASKBAR_TOP = 392   # the drawn taskbar is the bottom 48 of the 440 rows
EXACT = 72          # palette entries that are colours of the picture as they are


def colours(pixels, count):
    strip = Image.fromarray(pixels.reshape(1, -1, 3))
    q = strip.quantize(colors=count, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    return q.getpalette()[: count * 3]


def most_used(pixels, count):
    values, counts = np.unique(pixels, axis=0, return_counts=True)
    return values[np.argsort(-counts)[:count]]


def build(src, out, frame_ms=40, first=0, bg_colours=96):
    files = sorted(glob.glob(str(src) + "/*.png"))
    background = Image.open(files[0]).convert("RGB")       # the empty desktop
    files = files[first:] + files[:first]                  # the loop starts where a still picture says the most
    images = [Image.open(f).convert("RGB") for f in files]

    # Same picture as the one before: one longer frame
    merged, durations = [], []
    for im in images:
        if merged and im.tobytes() == merged[-1].tobytes():
            durations[-1] += frame_ms
        else:
            merged.append(im)
            durations.append(frame_ms)

    # The palette: some colours for the wallpaper, the rest for whatever is drawn on it.
    # (Left to itself the quantizer spends nearly everything on the wallpaper's gradient.)
    bg = np.asarray(background)
    taskbar = bg[TASKBAR_TOP:].reshape(-1, 3)
    drawn = []
    for im in merged[:: max(1, len(merged) // 60)]:
        a = np.asarray(im)
        drawn.append(a[np.any(a != bg, axis=2)])
    drawn.append(taskbar)
    drawn = np.concatenate(drawn)

    # Of what is drawn: the flat colours it uses most go in as they are (icon tiles, panels, key caps),
    # the rest of the entries are spread over every other colour that occurs, however rarely.
    # (The taskbar is on screen all the time but counted once, so its colours are picked separately.)
    exact = np.unique(np.concatenate([most_used(drawn, EXACT - 14), most_used(taskbar, 14)]), axis=0)
    unique = np.unique(drawn, axis=0)
    keep = ~(unique[:, None, :] == exact[None, :, :]).all(axis=2).any(axis=1)
    rest = np.ascontiguousarray(unique[keep])
    table = (colours(bg.reshape(-1, 3), bg_colours) + [int(v) for v in exact.reshape(-1)]
             + colours(rest, 255 - bg_colours - len(exact)))
    used = len(table) // 3
    table += table[:3] * (256 - used)                      # unused entries repeat the first colour
    palette = Image.new("P", (1, 1))
    palette.putpalette(table)

    indexed = [np.asarray(im.quantize(palette=palette, dither=Image.Dither.NONE)).copy() for im in merged]
    for a in indexed:
        a[a >= used] = 0
    assert all(int(a.max()) < TRANSPARENT for a in indexed)

    frames = []
    for i, a in enumerate(indexed):
        if i:
            a = np.where(a == indexed[i - 1], TRANSPARENT, a).astype(np.uint8)
        frame = Image.fromarray(a, "P")
        frame.putpalette(table)
        frames.append(frame)

    frames[0].save(out, save_all=True, append_images=frames[1:], duration=durations, loop=0, optimize=False,
                   disposal=1, transparency=TRANSPARENT)

    # Read it back: every frame must come out as the picture it was made from
    check = Image.open(out)
    assert check.n_frames == len(frames), (check.n_frames, len(frames))
    worst = 0
    for i, a in enumerate(indexed):
        check.seek(i)
        got = np.asarray(check.convert("RGB")).astype(int)
        want = np.asarray(merged[i]).astype(int)
        shown = np.array(table, dtype=int).reshape(-1, 3)[a]
        assert np.array_equal(got, shown), "frame %d differs after reading back" % i
        worst = max(worst, int(np.abs(shown - want).max()))
        assert check.info.get("duration") == durations[i], (i, check.info.get("duration"), durations[i])
    print(out, "frames", len(frames), "of", len(images), "seconds", sum(durations) / 1000, "largest colour error", worst)


if __name__ == "__main__":
    if len(sys.argv) < 3:
        raise SystemExit(__doc__)
    build(sys.argv[1], sys.argv[2], *[int(v) for v in sys.argv[3:6]])
