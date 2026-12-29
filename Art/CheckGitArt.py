"""Verify the local art handoff without touching Git's index or the live build."""
import csv
import hashlib
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]


def git_files(*args):
    raw = subprocess.check_output(["git", "ls-files", "-z", *args], cwd=ROOT)
    return {s.decode("utf8") for s in raw.split(b"\0") if s}


def check(root, paths):
    def require(path):
        name = path.relative_to(root).as_posix()
        if name not in paths or not path.is_file():
            raise FileNotFoundError(name)
        return path

    build = root / "Build/ReadyShift"
    tex = build / "Textures/ReadyShift"
    cover = require(root / "About/Preview.png")
    if cover.read_bytes() != require(build / "About/Preview.png").read_bytes():
        raise ValueError("Cover copies differ")
    for xml in build.rglob("*.xml"):
        ET.parse(xml)
    for phase in range(1, 7):
        name = f"C{phase}"
        with require(root / f"Planning/{name}-Assets.csv").open(encoding="utf-8-sig") as f:
            rows = list(csv.DictReader(f))
        files = {p.stem for p in (tex / name).glob("*.png")}
        if files != {r["Name"] for r in rows} or len(files) != len(rows):
            raise ValueError(f"{name} texture list mismatch")
        for row in rows:
            path = require(tex / name / (row["Name"] + ".png"))
            data = path.read_bytes()
            if hashlib.sha256(data).hexdigest().upper() != row["Hash"]:
                raise ValueError(f"Hash mismatch: {path}")
            if row["Source"] != "SyncC1.ps1":
                src = require(root / "Art" / row["Source"])
                if src.read_bytes() != data:
                    raise ValueError(f"Source mismatch: {src}")
        print(name, len(rows), "OK")
    packs = list((tex / "Gear").glob("*.png"))
    if len(packs) != 5:
        raise ValueError("Expected five pack icons")
    for icon in packs:
        for side in ("north", "south", "east", "west"):
            require(tex / "Worn" / f"{icon.stem}_{side}.png")
    for page in [root / "Art/README.md", *root.glob("Art/V2/**/Preview.html")]:
        content = page.read_text(encoding="utf-8-sig")
        links = re.findall(r'\]\(([^)]+)\)' if page.suffix == ".md" else r'(?:src|href)="([^"]+)"', content)
        for link in links:
            if link.startswith(("#", "http", "data:")) or any(c in link for c in ("$", "'", "+")):
                continue
            target = (page.parent / link.split("#")[0]).resolve()
            if target.is_dir():
                continue
            require(target)
    print("Cover, XML, pack icons, worn views and static art links OK")


if __name__ == "__main__":
    tracked = git_files("--cached") - git_files("--deleted")
    new = git_files("--others", "--exclude-standard", "--", "Art", "Planning", "Build/ReadyShift", "About")
    paths = tracked | new
    with tempfile.TemporaryDirectory(prefix="rs-art-") as tmp:
        target = Path(tmp).resolve() / "ReadyShift"
        for name in sorted(paths):
            dest = target / name
            dest.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(ROOT / name, dest)
        check(target, paths)
        media = [target / n for n in new if n.endswith((".png", ".html"))]
        print(f"New media: {len(media)} files, {sum(p.stat().st_size for p in media)/1048576:.1f} MiB")
