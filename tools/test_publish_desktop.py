"""Fault-injection tests. No network, owner keys or real releases."""
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

import publish_desktop as f9


class FakeChannel:
    def __init__(self):
        self.items = {}
        self.events = []
        self.sha = "a" * 40
        self.last = 0

    def head(self):
        return self.sha

    def assets(self):
        return {k: v.copy() for k, v in self.items.items()}

    def add(self, name, size=1, digest="previous", state="uploaded"):
        self.last += 1
        self.items[name] = dict(id=self.last, size=size, digest=digest, name=name, state=state)

    def upload(self, path):
        assert path.name not in self.items and path.name not in f9.FILES
        self.events.append(("upload", path.name))
        self.add(path.name, *f9.fingerprint(path))

    def name(self, key):
        return next(n for n, item in self.items.items() if item["id"] == key)

    def rename(self, key, new):
        old = self.name(key)
        assert new not in self.items
        self.events.append(("rename", new))
        self.items[new] = dict(self.items.pop(old), name=new)

    def remove(self, key):
        name = self.name(key)
        assert name not in f9.FILES
        self.events.append(("delete", name))
        del self.items[name]


class TestPublication(unittest.TestCase):
    def setUp(self):
        self.enterContext(patch.object(f9.time, "sleep"))
        self.folder = Path(self.enterContext(tempfile.TemporaryDirectory()))
        self.api = FakeChannel()
        self.api.add("separate-release-notes.txt")
        self.commit = self.api.sha
        for name in f9.FILES:
            self.api.add(name)
            (self.folder / name).write_bytes(name.encode())
        self.before = self.api.assets()
        digests = [f9.fingerprint(self.folder / name)[1][7:] for name in f9.FILES[:-1]]
        row = ".".join(["ICU1", "37", self.commit, *digests, "stub"])
        (self.folder / "desktop.txt").write_text(row, "ascii")

    def publish(self):
        return f9.publish(self.api, self.folder, "37", self.commit)

    def check_live(self):
        self.assertEqual(self.api.items.keys(), self.before.keys())
        self.assertEqual(self.api.items["separate-release-notes.txt"], self.before["separate-release-notes.txt"])
        for name in f9.FILES:
            self.assertTrue(f9.matches(self.api.items[name], f9.fingerprint(self.folder / name)))

    def test_promotes_signed_manifest_last(self):
        self.assertTrue(self.publish())
        self.check_live()
        events = self.api.events
        self.assertEqual([op for op, _ in events[:4]], ["upload"] * 4)
        self.assertEqual([name for op, name in events if op == "rename" and name in f9.FILES], list(f9.FILES))
        self.assertEqual([op for op, _ in events[-4:]], ["delete"] * 4)

    def test_bad_manifest_does_nothing(self):
        (self.folder / "Intercept").write_bytes(b"modified")
        with self.assertRaises(ValueError):
            self.publish()
        self.assertFalse(self.api.events)

    def test_refuses_server_digest_mismatch(self):
        upload = self.api.upload

        def damaged(path):
            upload(path)
            self.api.items[path.name]["digest"] = "wrong"
        self.api.upload = damaged
        with self.assertRaises(ValueError):
            self.publish()
        self.assertEqual(self.api.items, self.before)

    def test_newer_commit_wins(self):
        self.api.sha = "b" * 40
        self.assertFalse(self.publish())
        self.assertEqual(self.api.items, self.before)

    def test_transfer_failure(self):
        upload = self.api.upload

        def fail(path):
            if path.name.endswith("source.zip"):
                raise f9.Retryable("503")
            upload(path)
        self.api.upload = fail
        with self.assertRaises(f9.Retryable):
            self.publish()
        self.assertEqual(self.api.items, self.before)
        self.assertFalse(any(op == "rename" for op, _ in self.api.events))

    def test_recover_starter_and_lost_responses(self):
        upload, rename = self.api.upload, self.api.rename

        def interrupted(path):
            if self.api.last == len(self.before):
                self.api.add(path.name, 0, None, "starter")
                raise f9.Retryable("502")
            upload(path)
            raise f9.Retryable("lost upload response")

        def lost(key, dst):
            rename(key, dst)
            raise f9.Retryable("lost rename response")
        self.api.upload, self.api.rename = interrupted, lost
        self.assertTrue(self.publish())
        self.check_live()

    def test_rollback_including_manifest(self):
        rename = self.api.rename
        for name in f9.FILES:
            with self.subTest(asset=name):
                def fail(key, dst):
                    if name == dst and key > len(self.before):
                        raise f9.Retryable("500")
                    rename(key, dst)
                self.api.rename = fail
                with self.assertRaises(f9.Retryable):
                    self.publish()
                self.assertEqual(self.api.items, self.before)

    def test_superseded_during_promotion(self):
        with patch.object(self.api, "head", side_effect=[self.commit, "new"]):
            with self.assertRaises(RuntimeError):
                self.publish()
        self.assertEqual(self.api.items, self.before)

    def test_first_publication(self):
        for name in f9.FILES:
            del self.api.items[name]
        self.assertTrue(self.publish())
        self.check_live()

    def test_cleanup_failure_keeps_new_build(self):
        with patch.object(self.api, "remove", side_effect=f9.Retryable("offline")), patch("builtins.print"):
            self.assertTrue(self.publish())
        for name in f9.FILES:
            self.assertTrue(f9.matches(self.api.items[name], f9.fingerprint(self.folder / name)))
        self.assertTrue(set(i["id"] for i in self.before.values()) <= set(i["id"] for i in self.api.items.values()))


if __name__ == "__main__":
    unittest.main()
