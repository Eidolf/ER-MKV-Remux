"""Calculate the ER CalVer candidate from stable Git tags."""

import argparse
import re
import subprocess
from datetime import datetime, timezone


def candidate(tags, now):
    if now.tzinfo is None:
        raise ValueError("A timezone-aware timestamp is required")
    now = now.astimezone(timezone.utc)
    highest = (0, 0, 0)
    for tag in tags:
        match = re.fullmatch(r"v([1-9][0-9]{3})\.([1-9]|1[0-2])\.([1-9][0-9]*)", tag)
        if match:
            highest = max(highest, tuple(map(int, match.groups())))
    period = (now.year, now.month)
    if highest[:2] > period:
        raise ValueError("A stable tag is in a future UTC month")
    patch = highest[2] + 1 if highest[:2] == period else 1
    return f"{period[0]}.{period[1]}.{patch}"


def release_version(kind, tags, now, run_id=None, attempt=None):
    base = candidate(tags, now)
    if kind == "stable":
        return base
    if kind != "nightly":
        raise ValueError("Unknown release type")
    if not run_id or not run_id.isascii() or not run_id.isdigit():
        raise ValueError("Nightly requires a numeric run ID")
    if not attempt or not attempt.isascii() or not attempt.isdigit() or int(attempt) < 1:
        raise ValueError("Nightly requires a positive run attempt")
    stamp = now.astimezone(timezone.utc).strftime("%Y%m%d.%H%M")
    return f"{base}-nightly.{stamp}.{run_id}.{attempt}"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--type", choices=("stable", "nightly"), required=True)
    parser.add_argument("--run-id")
    parser.add_argument("--attempt")
    args = parser.parse_args()
    result = subprocess.run(
        ["git", "tag", "--list"], check=True, capture_output=True, text=True
    )
    print(release_version(args.type, result.stdout.splitlines(), datetime.now(timezone.utc),
                          args.run_id, args.attempt))


if __name__ == "__main__":
    main()
