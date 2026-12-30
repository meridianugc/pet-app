#!/usr/bin/env python3
"""Makes a folder of test pictures light enough to commit: every PNG becomes a JPEG next to its report, same size in dots.

lighter.py <folder> [quality]

The repository is close to GitHub's size limit, and pictures can't be packed any smaller once they are in it. The PNGs
themselves are kept as a workflow artifact. A picture that is smaller as a PNG (a map, a few flat colors) stays one.
"""
import os
import sys
from concurrent.futures import ThreadPoolExecutor

from PIL import Image


def lighter(path, quality):
    out = path[:-4] + ".jpg"
    Image.open(path).convert("RGB").save(out, quality=quality, subsampling=0 if quality > 90 else 2, optimize=True)
    before, after = os.path.getsize(path), os.path.getsize(out)
    os.remove(path if after < before else out)
    return before, min(before, after)


def main():
    folder, quality = sys.argv[1], int(sys.argv[2]) if len(sys.argv) > 2 else 84
    files = [os.path.join(folder, f) for f in sorted(os.listdir(folder)) if f.endswith(".png")]
    with ThreadPoolExecutor() as pool:
        sizes = list(pool.map(lambda f: lighter(f, quality), files))
    print(f"{len(files)} pictures: {sum(b for b, _ in sizes) / 1e6:.1f} MB became {sum(a for _, a in sizes) / 1e6:.1f} MB")


if __name__ == "__main__":
    main()
