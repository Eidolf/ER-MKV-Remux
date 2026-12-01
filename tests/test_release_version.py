import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import textwrap
import unittest
from datetime import datetime, timezone, timedelta
from scripts.release_version import candidate, release_version


class ReleaseVersionTests(unittest.TestCase):
    def test_only_stable_tags_determine_candidate(self):
        now = datetime(2026, 11, 30, 23, 58, tzinfo=timezone.utc)
        tags = ["v2026.11.3", "v2026.11.1", "v2026.11.4-nightly.20261130.2358.10.1",
                "v2026.011.99", "v2026.11.0", "v2026.10.50"]
        self.assertEqual(candidate(tags, now), "2026.11.4")
        self.assertEqual(release_version("stable", tags, now), "2026.11.4")
        self.assertEqual(release_version("nightly", tags, now, "10", "1"),
                         "2026.11.4-nightly.20261130.2358.10.1")
        self.assertNotEqual(release_version("nightly", tags, now, "10", "1"),
                            release_version("nightly", tags, now, "10", "2"))

    def test_month_transition_uses_utc_and_starts_at_one(self):
        now = datetime(2026, 12, 1, 0, 30, tzinfo=timezone(timedelta(hours=1)))
        self.assertEqual(candidate(["v2026.10.9"], now), "2026.11.1")
        self.assertEqual(candidate(["v2026.11.9"], now + timedelta(hours=1)), "2026.12.1")

    def test_invalid_inputs_and_future_stable_fail(self):
        now = datetime(2026, 11, 30, tzinfo=timezone.utc)
        with self.assertRaises(ValueError):
            candidate(["v2026.12.1"], now)
        with self.assertRaises(ValueError):
            candidate([], now.replace(tzinfo=None))
        for run, attempt in [(None, "1"), ("a", "1"), ("1", "0")]:
            with self.assertRaises(ValueError):
                release_version("nightly", [], now, run, attempt)
        with self.assertRaises(ValueError):
            release_version("beta", [], now)


class ReleaseWorkflowTests(unittest.TestCase):
    @unittest.skipUnless(shutil.which("pwsh"), "PowerShell 7 is required")
    def test_release_arguments_for_stable_and_nightly(self):
        root = Path(__file__).resolve().parents[1]
        workflow = (root / ".github/workflows/release.yml").read_text(encoding="utf-8")
        step = workflow.split("      - name: GitHub Release veröffentlichen\n", 1)[1]
        script = textwrap.dedent(step.split("        run: |\n", 1)[1])

        with tempfile.TemporaryDirectory() as temp:
            for kind, version, flags in (
                ("stable", "2026.12.1", ["--latest=true"]),
                ("nightly", "2026.12.1-nightly.20261201.0044.123.1",
                 ["--prerelease", "--latest=false"]),
            ):
                with self.subTest(kind=kind):
                    capture = Path(temp) / "args.json"
                    env = os.environ.copy()
                    env.update(RUNNER_TEMP=temp, RELEASE_TYPE=kind,
                               RELEASE_VERSION=version, GH_CAPTURE=str(capture))
                    mock = (
                        "function gh { $args | ConvertTo-Json -Compress | "
                        "Set-Content -LiteralPath $env:GH_CAPTURE -Encoding utf8; "
                        "$global:LASTEXITCODE = 0 }\n"
                    )
                    subprocess.run(["pwsh", "-NoProfile", "-NonInteractive", "-Command",
                                    mock + script], env=env, check=True)
                    args = json.loads(capture.read_text(encoding="utf-8-sig"))
                    zip_path = str(Path(temp) / "release" / f"ER-MKV-Remux-{version}-win-x64.zip")
                    self.assertEqual(args[:5], ["release", "create", f"v{version}",
                                                zip_path, f"{zip_path}.sha256"])
                    self.assertEqual(args[5:9], ["--verify-tag", "--title",
                                                 f"ER-MKV-Remux {version}", "--generate-notes"])
                    self.assertEqual(args[9], "--notes")
                    self.assertIn("mkvmerge", args[10])
                    self.assertEqual(args[11:], flags)


if __name__ == "__main__":
    unittest.main()
