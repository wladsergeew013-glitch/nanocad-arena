"""Rebuild the static prototype in a temporary directory, then check the saved GLB."""
import json
from pathlib import Path
import subprocess
import sys
import tempfile

folder = Path(__file__).resolve().parent
sculta = sys.argv[1] if len(sys.argv) > 1 else "sculta"
with tempfile.TemporaryDirectory() as temp:
    model = Path(temp) / "Iney.glb"
    report = json.loads(subprocess.check_output([
        sculta, "eval", "--strict", "--no-fs", "--scene", "--json", "--critique",
        "--report-disjoint", str(folder / "Iney.sculta"), "--out", str(model)
    ]))
    if model.read_bytes() != (folder / model.name).read_bytes():
        raise ValueError("Rebuilt GLB differs from saved prototype")

parts = report["parts"]
lint = report["lint"]
if not report["ok"] or not lint["clean"]:
    raise ValueError(lint["findings"])
if not 22 <= len(parts) <= 36:
    raise ValueError("Part count")
for name, part in parts.items():
    if not part["consistent_winding"] or part["components"] != 1 or any(part[k] for k in (
            "boundary_edges", "non_manifold_edges", "non_manifold_verts", "nan_verts", "degenerate_faces")):
        raise ValueError(name)
connected = {"base_octagon"}
for _ in range(len(parts)):
    for pair in lint["contacts"]:
        ends = {pair["a"], pair["b"]}
        if pair["kind"] == "FlushContact" and ends & connected:
            connected.update(ends)
if connected != set(parts):
    raise ValueError(f"Detached parts: {set(parts)-connected}")
counts = {k:sum(p[k] for p in parts.values()) for k in ("verts", "faces", "tris")}
if counts["verts"] > 1024 or counts["faces"] > 460:
    raise ValueError(counts)
print("PASS",len(parts),"connected parts",counts)
