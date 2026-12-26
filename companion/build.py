"""Build the native desktop downloads from the existing project artwork."""
from pathlib import Path
import argparse
import gzip
import hashlib
import io
import os
import shutil
import subprocess
import tarfile
import zipfile

from mac_bundle import bundle

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
BUILD = HERE / "build"


def artwork():
    yield HERE / "icon.png", "icon.png"
    for n in range(10):
        for base, name in [(ROOT / "mini/assets", f"s{n}.png"),
                           (HERE / "volume", f"v{n}.png"),
                           (ROOT / "desktop/assets", f"form-{n}.png")]:
            yield base / name, name
    for f in sorted((ROOT / "desktop/assets/sounds").glob("*.wav")):
        yield f, f"sounds/{f.name}"
    for f in sorted((HERE / "licenses").glob("*.txt")):
        yield f, f"licenses/{f.name}"


def resources(path):
    for src, name in artwork():
        dst = path / name
        dst.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(src, dst)


def compile_app(system, arch):
    binary = BUILD / f"{system}-{arch}" / "DittoCursor"
    binary.parent.mkdir(parents=True, exist_ok=True)
    env = dict(os.environ, GOOS=system, GOARCH=arch, CGO_ENABLED="0")
    subprocess.run(["go", "build", "-trimpath", "-mod=readonly", "-buildvcs=false",
                    "-ldflags=-s -w", "-o", str(binary), "."], cwd=HERE, check=True, env=env)
    return binary


def linux(archive, arch):
    binary = compile_app("linux", arch)
    resources(binary.parent / "assets")
    with archive.open("wb") as raw, gzip.GzipFile(filename="", fileobj=raw, mode="wb", mtime=0) as z:
        with tarfile.open(fileobj=z, mode="w") as out:
            files = [(binary, "DittoCursor"), (HERE / "README.md", "README.md")]
            files += [(src, "assets/" + name) for src, name in artwork()]
            for src, name in files:
                info = tarfile.TarInfo("DittoCursor/" + name)
                info.mode = 0o755 if src == binary else 0o644
                data = src.read_bytes()
                info.size = len(data)
                out.addfile(info, io.BytesIO(data))


def gnome(archive):
    with zipfile.ZipFile(archive, "w") as out:
        files = [(HERE / "gnome" / s, s) for s in ("metadata.json", "extension.js", "motion.js")]
        files += [(ROOT / f"mini/assets/s{n}.png", f"assets/s{n}.png") for n in range(10)]
        for src, name in files:
            entry = zipfile.ZipInfo(name)
            entry.create_system = 3
            entry.external_attr = 0o100644 << 16
            out.writestr(entry, src.read_bytes(), zipfile.ZIP_DEFLATED)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", type=Path, default=BUILD / "downloads")
    parser.add_argument("--assets", action="store_true", help="Only stage data for go run .")
    parser.add_argument("--target", default="all",
                        choices=["all", "macos", "linux-amd64", "linux-arm64", "gnome"])
    args = parser.parse_args()
    resources(BUILD / "assets")
    if args.assets:
        raise SystemExit()
    args.out.mkdir(parents=True, exist_ok=True)
    products = {"linux-amd64": "Linux-x86_64.tar.gz", "linux-arm64": "Linux-arm64.tar.gz",
                "macos": "macOS.zip", "gnome": "GNOME.zip"}
    for key, suffix in products.items():
        if args.target not in ("all", key):
            continue
        file = args.out / ("DittoCursor-" + suffix)
        if key == "macos":
            bundle(file, compile_app("darwin", "arm64"), compile_app("darwin", "amd64"), BUILD / "assets")
        elif key == "gnome":
            gnome(file)
        else:
            linux(file, key.split("-")[1])
        print(hashlib.sha256(file.read_bytes()).hexdigest(), file.name, flush=True)
