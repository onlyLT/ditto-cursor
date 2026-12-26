"""Build a Finder-ready Universal 2 app using only the Python standard library."""

import plistlib
import shutil
import stat
import struct
import subprocess
import sys
import tempfile
import zipfile
from pathlib import Path


EXECUTABLE = "DittoCursor"
NAME = "Ditto Cursor"
INFO = {
    "CFBundleDevelopmentRegion": "zh-Hans",
    "CFBundleDisplayName": NAME,
    "CFBundleExecutable": EXECUTABLE,
    "CFBundleIconFile": "DittoCursor.icns",
    "CFBundleIdentifier": "io.github.onlylt.ditto-cursor",
    "CFBundleInfoDictionaryVersion": "6.0",
    "CFBundleName": NAME,
    "CFBundlePackageType": "APPL",
    "CFBundleShortVersionString": "1.0.0",
    "CFBundleVersion": "1",
    "LSMinimumSystemVersion": "13.0",
    "LSUIElement": True,
    "NSHighResolutionCapable": True,
    "NSPrincipalClass": "NSApplication",
}


def _universal(arm: Path, intel: Path) -> bytes:
    """Write a fat_header and two fat_arch records (see mach-o/fat.h)."""
    # Preserve each complete Go slice, including its load commands and signature.
    slices = [(intel, 0x01000007, 12), (arm, 0x0100000C, 14)]
    fat = bytearray(8 + 20 * len(slices))
    struct.pack_into(">II", fat, 0, 0xCAFEBABE, len(slices))
    for i, (path, cpu, align) in enumerate(slices):
        thin = path.read_bytes()
        if len(thin) < 32:
            raise ValueError(f"Truncated Mach-O file: {path}")
        magic, arch, subtype, kind = struct.unpack_from("<IIII", thin)
        if (magic, arch, kind) != (0xFEEDFACF, cpu, 2):
            raise ValueError(f"Expected a thin Mach-O executable for CPU {cpu:#x}: {path}")
        fat.extend(bytes(-len(fat) % (1 << align)))
        struct.pack_into(">IIIII", fat, 8 + i * 20, arch, subtype, len(fat), len(thin), align)
        fat.extend(thin)
    return bytes(fat)


def _icon(png: bytes) -> bytes:
    """Wrap the existing 512 × 512 PNG as an ic09 entry without recompression."""
    if png[:8] != b"\x89PNG\r\n\x1a\n" or png[16:24] != struct.pack(">II", 512, 512):
        raise ValueError("Expected a 512 × 512 icon.png")
    return struct.pack(">4sI4sI", b"icns", len(png) + 16, b"ic09", len(png) + 8) + png


def bundle(out_zip: Path, arm: Path, intel: Path, resources: Path, *, sign: bool | None = None) -> None:
    """On macOS, ad-hoc sign the completed app by default for local use."""
    if sign is None:
        sign = sys.platform == "darwin"
    with tempfile.TemporaryDirectory(prefix="ditto-") as tmp:
        app = Path(tmp) / (NAME + ".app")
        contents = app / "Contents"
        binary = contents / "MacOS" / EXECUTABLE
        binary.parent.mkdir(parents=True)
        binary.write_bytes(_universal(arm, intel))
        binary.chmod(0o755)
        (contents / "Info.plist").write_bytes(plistlib.dumps(INFO))
        assets = contents / "Resources"
        shutil.copytree(resources, assets)
        (assets / INFO["CFBundleIconFile"]).write_bytes(_icon((assets / "icon.png").read_bytes()))
        if sign:
            subprocess.run(["/usr/bin/codesign", "--force", "--sign", "-", app], check=True)
            subprocess.run(["/usr/bin/codesign", "--verify", "--strict", app], check=True)

        # Windows-built ZIPs must retain the execute bit when Finder extracts them.
        out_zip.parent.mkdir(parents=True, exist_ok=True)
        with zipfile.ZipFile(out_zip, "w") as archive:
            for path in sorted(app.rglob("*")):
                if not path.is_file():
                    continue
                entry = zipfile.ZipInfo(path.relative_to(tmp).as_posix())
                entry.create_system = 3  # Unix
                mode = 0o755 if path == binary else 0o644
                entry.external_attr = (stat.S_IFREG | mode) << 16
                archive.writestr(entry, path.read_bytes(), zipfile.ZIP_DEFLATED, compresslevel=9)
