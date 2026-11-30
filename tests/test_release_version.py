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


if __name__ == "__main__":
    unittest.main()
