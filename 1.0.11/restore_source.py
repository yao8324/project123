import argparse
import hashlib
import re
import shutil
import subprocess
import tempfile
from pathlib import Path
from zipfile import ZipFile

RELEASE = Path(__file__).resolve().parent
BASE = "7cb5d4a0d7e6e5305795dbd9d39528232258b292"
BASE_SHA256 = "2a3062f32791467667a155d2d83baadef66a1f3ed74ae43404cbd0c6880cfd0a"
BASE_ROOT = "IMMonster_1.0.10"
PARTS = tuple(f"IMMonster_1.0.10_Source.zip.{part:03d}" for part in range(1, 4))


def git(*args, capture=False):
    result = subprocess.run(["git", "-C", str(RELEASE.parent), *args],
                            check=True, text=True, capture_output=capture)
    return result.stdout


def fetch_parts():
    git("fetch", "--no-tags", "origin", BASE)
    git("lfs", "fetch", "--include=1.0.10-Source/**", "--exclude=", "origin", BASE)
    media = next(line.partition("=")[2] for line in git("lfs", "env", capture=True).splitlines()
                 if line.startswith("LocalMediaDir="))
    for name in PARTS:
        pointer = git("show", f"{BASE}:1.0.10-Source/{name}", capture=True)
        match = re.search(r"^oid sha256:([0-9a-f]{64})$", pointer, re.MULTILINE)
        if not match:
            raise ValueError(f"Invalid LFS pointer for {name}")
        oid = match.group(1)
        yield Path(media) / oid[:2] / oid[2:4] / oid


def extract_base(archive, destination):
    print("Checking the 1.0.10 source archive SHA-256...", flush=True)
    digest = hashlib.sha256()
    with archive.open("rb") as file:
        for block in iter(lambda: file.read(1024 * 1024), b""):
            digest.update(block)
    if digest.hexdigest() != BASE_SHA256:
        raise ValueError("The source archive SHA-256 does not match the 1.0.10 release.")
    print("Extracting the Unity project...", flush=True)
    with ZipFile(archive) as source:
        for item in source.infolist():
            name = item.filename.rstrip("/")
            segments = name.split("/")
            if segments[0] != BASE_ROOT or any(
                part in {"", ".", ".."} or "\\" in part or ":" in part for part in segments
            ):
                raise ValueError(f"Unexpected archive path: {item.filename}")
        source.extractall(destination)


def main():
    parser = argparse.ArgumentParser(description="Restore the complete Riftwatch 1.0.11 Unity project.")
    parser.add_argument("--output", required=True, type=Path)
    source = parser.add_mutually_exclusive_group()
    source.add_argument("--base-zip", type=Path, help="Merged 1.0.10 source ZIP")
    source.add_argument("--parts-dir", type=Path, help="Folder containing the three 1.0.10 ZIP parts")
    args = parser.parse_args()
    output = args.output.expanduser().absolute()
    if output.exists() or output.is_symlink():
        parser.error(f"Output already exists: {output}")
    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="riftwatch-", dir=output.parent) as staging:
        stage = Path(staging)
        archive = args.base_zip
        if archive is None:
            parts = (args.parts_dir / name for name in PARTS) if args.parts_dir else fetch_parts()
            archive = stage / "base.zip"
            with archive.open("wb") as merged:
                for part in parts:
                    with part.open("rb") as file:
                        shutil.copyfileobj(file, merged, length=1024 * 1024)
        extract_base(archive, stage)
        project = stage / BASE_ROOT
        shutil.copytree(RELEASE / "Overlay", project, dirs_exist_ok=True)
        project.rename(output)
    print(f"Restored Riftwatch 1.0.11 to {output}")


if __name__ == "__main__":
    main()
