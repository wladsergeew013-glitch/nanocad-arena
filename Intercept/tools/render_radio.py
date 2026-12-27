"""Pack or extract the *finished* mono takes in the offline radio bank."""
import argparse
import hashlib
import io
import json
from pathlib import Path
import wave
import zipfile


def entry(side, line):
    return f"{side}-" + hashlib.sha256(line.encode()).hexdigest().upper()


def names(lines):
    if len(lines) != 2:
        raise ValueError("Both factions are required")
    for side, phrases in enumerate(lines):
        for cue, text in sorted(phrases.items()):
            if not cue.isalnum() or not text:
                raise ValueError(cue)
            yield f"{side}-{cue}.wav", entry(side, text)


def render(folder, archive):
    script = (folder/"lines.json").read_bytes()
    buffer = io.BytesIO()
    with zipfile.ZipFile(buffer, "w") as pack:
        def add(key, data):
            info = zipfile.ZipInfo(key)
            info.create_system = 0
            pack.writestr(info, data, compress_type=zipfile.ZIP_DEFLATED)
        add("lines.json", script)
        for file, key in names(json.loads(script)):
            with wave.open(str(folder/file)) as take:
                if take.getparams()[:3] != (1, 2, 22050) or not 6400 < take.getnframes() < 66150:
                    raise ValueError(file)
                data = take.readframes(take.getnframes())
                if key in pack.namelist():
                    raise ValueError("Duplicate line " + file)
                add(key, data)
    archive.write_bytes(buffer.getvalue())


def extract(folder, archive):
    folder.mkdir(parents=True, exist_ok=False)
    with zipfile.ZipFile(archive) as pack:
        script = pack.read("lines.json")
        (folder/"lines.json").write_bytes(script)
        for file, key in names(json.loads(script)):
            with wave.open(str(folder/file), "wb") as take:
                take.setparams((1, 2, 22050, 0, "NONE", "NONE"))
                take.writeframes(pack.read(key))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--extract", action="store_true")
    parser.add_argument("--archive", type=Path, default=Path(__file__).resolve().parents[1]/"assets"/"voices-ru.bin")
    args = parser.parse_args()
    (extract if args.extract else render)(args.folder, args.archive)
