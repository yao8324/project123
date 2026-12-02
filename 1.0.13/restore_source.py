import argparse
import hashlib
import json
import shutil
import subprocess
import tempfile
from pathlib import Path
from zipfile import ZipFile

RELEASE = Path(__file__).resolve().parent
OVERLAY = RELEASE / "Overlay"
BASE = "c20761dffb583f796b6313719faaa8fc0fabe7eb"
BASE_DIR = "1.0.12-Source"


def git(*args, capture=False):
    return subprocess.run(["git", "-C", str(RELEASE.parent), *args],
                          check=True, text=True, capture_output=capture).stdout


def fetch_parts(parts):
    git("fetch", "--no-tags", "origin", BASE)
    git("lfs", "fetch", f"--include={BASE_DIR}/*.zip.*", "--exclude=", "origin", BASE)
    media = next(line.partition("=")[2] for line in git("lfs", "env", capture=True).splitlines()
                 if line.startswith("LocalMediaDir="))
    for part in parts:
        oid = part["sha256"]
        yield Path(media) / oid[:2] / oid[2:4] / oid


def digest(path):
    checksum = hashlib.sha256()
    with path.open("rb") as source:
        for block in iter(lambda: source.read(1024 * 1024), b""):
            checksum.update(block)
    return checksum.hexdigest()


def merge_parts(archive, manifest, parts_dir):
    parts = manifest["parts"]
    files = (parts_dir / part["name"] for part in parts) if parts_dir else fetch_parts(parts)
    with archive.open("wb") as merged:
        for file, part in zip(files, parts):
            if file.stat().st_size != part["size"] or digest(file) != part["sha256"]:
                raise ValueError(f"Missing or damaged source part: {part['name']}")
            with file.open("rb") as source:
                shutil.copyfileobj(source, merged, 1024 * 1024)


def extract_base(archive, stage, manifest):
    if digest(archive) != manifest["archive_sha256"]:
        raise ValueError("The archive SHA-256 does not match the 1.0.12 release.")
    root = manifest["root"]
    with ZipFile(archive) as source:
        for entry in source.infolist():
            segments = entry.filename.rstrip("/").split("/")
            if segments[0] != root or any(
                part in {"", ".", ".."} or "\\" in part or ":" in part for part in segments
            ):
                raise ValueError(f"Unexpected archive path: {entry.filename}")
        source.extractall(stage)
    return stage / root


def restore_files(source, project, checksums):
    for name, expected in checksums.items():
        replacement = OVERLAY / name
        if replacement.is_file():
            original = replacement
        else:
            original = source / name
        destination = project / name
        if original != destination:
            destination.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(original, destination)
        if digest(destination) != expected:
            raise ValueError(f"SHA-256 mismatch: {name}")


def main():
    parser = argparse.ArgumentParser(description="Restore and verify the Riftwatch 1.0.13 Unity project.")
    parser.add_argument("--output", required=True, type=Path)
    source = parser.add_mutually_exclusive_group()
    source.add_argument("--base-project", type=Path, help="Restored 1.0.12 Unity project")
    source.add_argument("--base-zip", type=Path, help="Merged 1.0.12 source ZIP")
    source.add_argument("--parts-dir", type=Path, help="Folder with the three 1.0.12 ZIP parts")
    args = parser.parse_args()
    output = args.output.expanduser().absolute()
    if output.exists() or output.is_symlink():
        parser.error(f"Output already exists: {output}")
    manifest = json.loads((RELEASE / "base-manifest.json").read_text(encoding="utf-8"))
    checksums = {}
    for line in (RELEASE / "source-files.sha256").read_text(encoding="utf-8").splitlines():
        expected, name = line.split("  ", 1)
        checksums[name] = expected
    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="riftwatch-113-", dir=output.parent) as temporary:
        stage = Path(temporary)
        if args.base_project:
            base = args.base_project.expanduser().resolve()
            project = stage / "project"
        else:
            archive = args.base_zip
            if archive is None:
                archive = stage / "base.zip"
                merge_parts(archive, manifest, args.parts_dir)
            project = base = extract_base(archive, stage, manifest)
        print(f"Verifying {len(checksums)} source files...", flush=True)
        restore_files(base, project, checksums)
        actual = {file.relative_to(project).as_posix() for file in project.rglob("*") if file.is_file()}
        if actual != set(checksums):
            raise ValueError("The restored project does not match the published source file list.")
        project.rename(output)
    print(f"Restored Riftwatch 1.0.13 to {output}")


if __name__ == "__main__":
    main()
