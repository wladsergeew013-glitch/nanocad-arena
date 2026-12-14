"""Owner CLI. Private PEMs live outside the checkout or in Actions secrets."""
import base64
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile

OWNER_ID = 224397801
REPO = "wladsergeew013-glitch/nanocad-arena"


def sign(kind, message):
    secret = os.environ.get("INTERCEPT_" + kind.upper() + "_KEY")
    public = Path(__file__).resolve().parents[1] / "Desktop" / (kind + ".pub")
    with tempfile.TemporaryDirectory() as work:
        key = Path.home() / ".config" / "Intercept-owner" / (kind + ".pem")
        if secret:
            key = Path(work) / "key.pem"
            key.write_text(secret + "\n")
        actual = subprocess.check_output(["openssl", "pkey", "-in", key, "-pubout"])
        if actual.strip() != public.read_bytes().strip():
            raise ValueError("Unexpected signing key")
        signature = subprocess.check_output(["openssl", "dgst", "-sha256", "-sign", key],
                                            input=message.encode("ascii"))
        return message + "." + base64.b64encode(signature).decode("ascii")


def license_for(code):
    if not re.fullmatch("[A-F0-9]{32}", code):
        raise ValueError("Expected 32 uppercase hexadecimal characters")
    return sign("license", "IC1." + code)


def approved(event):
    issue, comment = event["issue"], event["comment"]
    match = re.fullmatch(r"/approve ([0-9A-F]{32})", comment["body"].strip())
    if (event["repository"]["full_name"] != REPO or event["action"] != "created"
            or "pull_request" in issue or event["sender"]["id"] != OWNER_ID
            or comment["user"]["id"] != OWNER_ID or not match
            or issue["title"] != "[Intercept] " + match[1]):
        raise ValueError("Expected the owner's /approve command and exact request code")
    return match[1]


def reply(event):
    token = license_for(approved(event))
    number = int(event["issue"]["number"])
    message = ("Разрешаю личное использование настольной игры «Перехват» на указанном устройстве. "
               "Введите номер этой заявки в игре или вставьте лицензию.\n\n`" + token + "`")
    subprocess.run(["gh", "api", "--method", "POST", f"repos/{REPO}/issues/{number}/comments",
                    "--silent", "--input", "-"], input=json.dumps({"body": message}).encode(), check=True)


def manifest(folder, sequence, commit):
    if not re.fullmatch("[0-9a-f]{40}", commit) or not re.fullmatch("[1-9][0-9]{0,15}", sequence):
        raise ValueError("Invalid release metadata")
    digests = []
    for name in ("InterceptDemo.exe", "Intercept", "source.zip"):
        with (folder / name).open("rb") as stream:
            digests.append(hashlib.file_digest(stream, "sha256").hexdigest())
    token = sign("update", ".".join(["ICU1", sequence, commit] + digests))
    (folder / "desktop.txt").write_text(token + "\n")


if __name__ == "__main__":
    match sys.argv[1:]:
        case ["license", code]:
            print(license_for(code))
        case ["reply"]:
            reply(json.loads(Path(os.environ["GITHUB_EVENT_PATH"]).read_text()))
        case ["manifest", path, sequence, commit]:
            manifest(Path(path), sequence, commit)
        case _:
            sys.exit("desktop_sign.py license CODE | reply | manifest DIR NUMBER SHA")
