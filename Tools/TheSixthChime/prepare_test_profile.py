#!/usr/bin/env python3
"""Create a fresh synthetic profile before starting Unity or a player process."""
import argparse
import re
from pathlib import Path


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("round", help="Unique evidence round directory")
    parser.add_argument("case", help="Unique test case directory")
    args = parser.parse_args()
    for value in (args.round, args.case):
        if re.fullmatch(r"[A-Za-z0-9_-]+", value) is None:
            parser.error("Round and case must use letters, digits, hyphens or underscores")

    root = Path(__file__).resolve().parents[2]
    profile = root / "Logs" / "TheSixthChime" / args.round / "profiles" / args.case
    profile.mkdir(parents=True, exist_ok=False)
    marker = profile / ".sixth-chime-test-root"
    marker.write_text("The Sixth Chime isolated test profile\n", encoding="utf-8")
    print(profile)


if __name__ == "__main__":
    main()
