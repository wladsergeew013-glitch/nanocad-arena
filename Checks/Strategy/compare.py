"""Compare two complete duel runs with the same seed. Check the additional TSV."""
import csv
import sys
from pathlib import Path


def rows(folder, name):
    with (folder / (name + ".tsv")).open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.reader(stream, delimiter="\t"))


def require(ok, message):
    if not ok:
        raise ValueError(message)


def verify(before, after):
    for name in ("strategy", "front", "economy", "fleets"):
        old, new = rows(before, name), rows(after, name)
        require(len(new) > 1 and len(old) == len(new) and old[0] == new[0], name)
        ignore = old[0].index("wall_ms") if name == "strategy" else -1
        for line, (a, b) in enumerate(zip(old, new), 1):
            require(len(a) == len(b) == len(old[0]), f"{name} width {line}")
            require(all(x == y or k == ignore for k, (x, y) in enumerate(zip(a, b))),
                    f"{name} differs on line {line}")
    games = rows(after, "strategy")[1:]
    expected = {(m, n, f) for m in ("Port", "Winter") for n in ("4", "6", "8") for f in ("T", "CT")}
    require(len(games) == 12 and {tuple(g[:3]) for g in games} == expected, "incomplete duel series")
    front, flanks = rows(after, "front"), rows(after, "flanks")
    require(len(front) == len(flanks), "phase count")
    require(flanks[0] == front[0][:7] + "owned_flanks safe_flanks safe_ticks foot_ticks low_hp_ticks plant_ticks".split(), "header")
    foot_column = front[0].index("foot")
    totals = {side: [0]*5 for side in ("W", "E")}
    keys = set()
    for line, (a, b) in enumerate(zip(front[1:], flanks[1:]), 2):
        require(len(b) == 13 and a[:7] == b[:7], f"phase {line}")
        key = tuple(b[:6])
        require(key not in keys and b[4] in totals and b[5] in ("0","180","690"), f"key {line}")
        keys.add(key)
        steps, owned, safe, ticks, foot, low, plant = map(int, b[6:])
        require(0 < steps and 0 <= ticks <= steps and ticks <= safe <= 4*ticks
                and safe <= owned <= 4*steps and 0 <= low <= foot == int(a[foot_column])
                and 0 <= plant <= (steps if b[4] == "E" else 0), f"counters {line}")
        if b[1] == "4" and b[5] == "0":
            sums = totals[b[4]]
            for i, count in enumerate([steps,ticks,foot,low,plant]):
                sums[i] += count
    require(len({k[3] for k in keys}) == 1, "mixed seeds")
    require({k[:3]+(k[4],) for k in keys if k[5]=="0"} ==
            {g+(s,) for g in expected for s in totals}, "missing faction")
    print(f"PASS {len(games)} pairs, {len(keys)} faction/phase rows")
    for side, (steps, ticks, foot, low, plant) in totals.items():
        print(f"{side} start=4 first 180s: safe {ticks}/{steps}, low HP {low}/{foot}, plant {plant}/{steps}")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit("compare.py BASELINE_DIRECTORY CANDIDATE_DIRECTORY")
    verify(Path(sys.argv[1]), Path(sys.argv[2]))
