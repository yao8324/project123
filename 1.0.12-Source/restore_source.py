import argparse
import hashlib
import json
import shutil
import tempfile
import zipfile
from pathlib import Path

def digest(path):
    result=hashlib.sha256()
    with path.open("rb") as source:
        for block in iter(lambda:source.read(1024*1024),b""):
            result.update(block)
    return result.hexdigest()

def main():
    folder=Path(__file__).resolve().parent
    manifest=json.loads((folder/"manifest.json").read_text(encoding="utf-8"))
    parser=argparse.ArgumentParser(description="Verify and restore the complete Riftwatch 1.0.12 Unity source project.")
    parser.add_argument("--output",type=Path,default=folder/manifest["root"])
    args=parser.parse_args()
    output=args.output.expanduser().absolute()
    if output.exists():
        parser.error("Output already exists. Choose a new folder with --output.")
    output.parent.mkdir(parents=True,exist_ok=True)
    for part in manifest["parts"]:
        source=folder/part["name"]
        print("Checking "+part["name"],flush=True)
        if not source.is_file() or source.stat().st_size!=part["size"] or digest(source)!=part["sha256"]:
            raise ValueError("Missing or damaged source part: "+part["name"])
    with tempfile.TemporaryDirectory(prefix="source112-",dir=output.parent) as scratch:
        stage=Path(scratch)
        archive=stage/"source.zip"
        with archive.open("wb") as target:
            for part in manifest["parts"]:
                with (folder/part["name"]).open("rb") as source:
                    shutil.copyfileobj(source,target,1024*1024)
        if digest(archive)!=manifest["archive_sha256"]:
            raise ValueError("Combined ZIP checksum mismatch.")
        print("Extracting verified source...",flush=True)
        with zipfile.ZipFile(archive) as source:
            for entry in source.infolist():
                segments=entry.filename.rstrip("/").split("/")
                if segments[0]!=manifest["root"] or any(s in {"",".",".."} or "\\" in s or ":" in s for s in segments):
                    raise ValueError("Unexpected source ZIP path.")
            source.extractall(stage)
        project=stage/manifest["root"]
        for line in (folder/"source-files.sha256").read_text(encoding="utf-8").splitlines():
            expected,relative=line.split("  ",1)
            if digest(project/relative)!=expected:
                raise ValueError("Restored source mismatch: "+relative)
        project.rename(output)
    print("Restored Unity 1.0.12 project to "+str(output))

if __name__=="__main__":
    main()
