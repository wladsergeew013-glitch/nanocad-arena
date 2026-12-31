"""Stage the four public F9 files, verify them and publish the manifest last.

GitHub has no group rename. Keep the old assets by id until the new set is
confirmed. Retrying a failed request must also handle a lost success response.
"""
from hashlib import file_digest
import json
import os
from pathlib import Path
import secrets
import shutil
import subprocess
import tempfile
import time

TAG = "desktop-current"
FILES = ("InterceptDemo.exe", "Intercept", "source.zip", "desktop.txt")


class Retryable(Exception):
    pass


def retry(call):
    for delay in (1, 3, 8, None):
        try:
            return call()
        except Retryable:
            if delay is None:
                raise
            time.sleep(delay)


def gh(*args):
    try:
        return subprocess.check_output(["gh", *args], timeout=180, text=True)
    except (subprocess.CalledProcessError, subprocess.TimeoutExpired) as exc:
        raise Retryable("GitHub request failed") from exc


class Channel:
    def __init__(self, repo):
        self.repo = repo
        self.base = f"repos/{repo}"

    def head(self):
        return gh("api", f"{self.base}/commits/main", "--jq", ".sha").strip()

    def assets(self):
        data = gh("api", f"{self.base}/releases/tags/{TAG}", "--jq", ".assets")
        return {a["name"]: a for a in json.loads(data)}

    def upload(self, path):
        gh("release", "upload", TAG, str(path), "--repo", self.repo)

    def rename(self, key, name):
        data = gh("api", "--method", "PATCH", f"{self.base}/releases/assets/{key}", "-f", f"name={name}")
        if json.loads(data)["name"] != name:
            raise Retryable("Asset name did not change")

    def remove(self, key):
        gh("api", "--method", "DELETE", f"{self.base}/releases/assets/{key}")


def fingerprint(path):
    with path.open("rb") as stream:
        return path.stat().st_size, "sha256:" + file_digest(stream, "sha256").hexdigest()


def matches(asset, expected):
    return (asset is not None and asset["state"] == "uploaded"
            and (asset["size"], asset.get("digest")) == expected)


def stage(api, path, expected):
    def attempt():
        item = api.assets().get(path.name)
        if item and item["state"] == "starter" and item["size"] == 0:
            # GitHub can leave an empty starter after an interrupted upload.
            # This name is unique to this invocation and never a public alias.
            api.remove(item["id"])
            item = None
        if not item:
            api.upload(path)
            item = api.assets().get(path.name)
        if not item or item["state"] != "uploaded":
            raise Retryable("Upload not yet visible")
        if not matches(item, expected):
            raise ValueError(f"Digest or length mismatch for {path.name}")
        return item["id"]
    return retry(attempt)


def move(api, key, src, dst):
    def attempt():
        assets = api.assets()
        if assets.get(dst, {}).get("id") == key:
            return  # The previous PATCH succeeded but the response was lost.
        if dst in assets or assets.get(src, {}).get("id") != key:
            raise RuntimeError(f"Unexpected channel change for {src}")
        api.rename(key, dst)
    retry(attempt)


def discard(api, name, key):
    def attempt():
        if api.assets().get(name, {}).get("id") == key:
            api.remove(key)
    try:
        retry(attempt)
    except Exception as exc:
        # Cleanup failure must never roll back an already verified publication.
        print(f"::warning::Retained {name} ({key}): {exc}")


def publish(api, folder, number, commit):
    hashes = {name: fingerprint(folder / name) for name in FILES}
    token = (folder / "desktop.txt").read_text("ascii").strip().split(".")
    if len(token) != 7 or token[:6] != ["ICU1", number, commit, *(hashes[n][1][7:] for n in FILES[:-1])]:
        raise ValueError("Signed release does not describe this build")

    before = retry(api.assets)
    old = {name: before[name]["id"] for name in FILES if name in before}
    tag = f"f9-{number}-{secrets.token_hex(8)}-"
    pending, backups, moves = {}, {}, []
    published = False

    def promote(key, src, dst):
        moves.append((key, src, dst))
        move(api, key, src, dst)

    def verify(names, live):
        current = retry(api.assets)
        for name in names:
            alias = name if live else tag + name
            item = current.get(alias)
            if not matches(item, hashes[name]) or item["id"] != pending[name]:
                raise RuntimeError(f"Publication mismatch for {alias}")

    try:
        # Never pass --clobber. A failed transfer must leave every live file in place.
        with tempfile.TemporaryDirectory(dir=folder) as temp:
            for name in FILES:
                path = Path(temp) / (tag + name)
                shutil.copyfile(folder / name, path)
                pending[name] = stage(api, path, hashes[name])
        verify(FILES, False)
        if retry(api.head) != commit:
            print("A newer commit is on main. Keeping the current release.")
            return False

        for name in FILES:
            if name == "desktop.txt":
                verify(FILES[:-1], True)
                if retry(api.head) != commit:
                    raise RuntimeError("Branch changed during promotion")
            if name in old:
                backup = tag + "previous-" + name
                promote(old[name], name, backup)
                backups[backup] = old[name]
            promote(pending[name], tag + name, name)
        verify(FILES, True)
        published = True
    except BaseException:
        for key, src, dst in reversed(moves):
            try:
                move(api, key, dst, src)
            except Exception:
                print(f"::error::Could not restore {src} (asset {key}). Inspect {dst}.")
        raise
    finally:
        if not published:
            # Remove incomplete staging files by the exact unique names only.
            try:
                leftovers = retry(api.assets)
                for name in FILES:
                    if tag + name in leftovers:
                        discard(api, tag + name, leftovers[tag + name]["id"])
            except Exception:
                print(f"::warning::Inspect staged assets with prefix {tag}")

    for backup, key in backups.items():
        discard(api, backup, key)
    return True


if __name__ == "__main__":
    repo, number, commit = (os.environ[k] for k in ("GITHUB_REPOSITORY", "NUMBER", "GITHUB_SHA"))
    if publish(Channel(repo), Path("upload"), number, commit):
        notes = (f"Сборка {number} из {commit}. Для Linux выполните chmod +x Intercept. "
                 f"[Активация и обновления](https://github.com/{repo}/blob/{commit}/Desktop/README.md). "
                 "Исходники этой сборки в source.zip.")
        retry(lambda: gh("release", "edit", TAG, "--repo", repo, "--title",
                         f"Перехват • Desktop №{number}", "--notes", notes))
