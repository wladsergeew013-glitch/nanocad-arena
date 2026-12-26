"""Compare two complete duel runs with the same seed. Check the additional TSV."""
import csv
import math
import sys
from pathlib import Path


def rows(folder, name):
    with (folder / (name + ".tsv")).open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.reader(stream, delimiter="\t"))


def require(ok, message):
    if not ok:
        raise ValueError(message)


def verify_returns(front, returns, experiment=False):
    require(len(returns) == len(front), "returns phase count")
    require(returns[0] == front[0][:6] + "total rear plant B C F G crew fallback".split(), "returns header")
    for line, (a, b) in enumerate(zip(front[1:], returns[1:]), 2):
        require(len(b) == 15 and b[:6] == a[:6], f"returns phase {line}")
        values = list(map(int, b[6:]))
        require(min(values) >= 0 and values[0] == sum(values[1:]), f"returns sum {line}")
        if b[4] == "W":
            require(values[2] == 0, f"Dominion plant {line}")
        else:
            require(values[-2] == 0, f"Collective crew {line}")
            require(experiment or not any(values[3:7]), f"Collective flank {line}")


def verify_support(front, support):
    require(len(support) == len(front), "support phase count")
    base = front[0][:6] + "treated_ticks ward_hp flag_hp crate_hp relay_hp revives service_hull relay_hull".split()
    require(support[0] in (base, base + ["station_hp", "depot_hp"]), "support header")
    for line, (a, b) in enumerate(zip(front[1:], support[1:]), 2):
        require(len(b) == len(support[0]) and b[:6] == a[:6], f"support phase {line}")
        treated = int(b[6])
        ward, flag, crate, relay = map(float, b[7:11])
        revives, service, repair = map(int, b[11:14])
        extra = list(map(float, b[14:]))
        hp = ward + flag + crate + relay + sum(extra)
        require(all(math.isfinite(x) and x >= 0 for x in
                    (treated, ward, flag, crate, relay, revives, service, repair, *extra)), f"support values {line}")
        require((treated > 0) == (hp > 0) and hp <= 64 * treated, f"healing totals {line}")
        require(b[0] == "Winter" or not ward, f"hospital in port {line}")
        require(not (relay or repair) if b[4] == "W" else not crate, f"foreign supply {line}")


def verify_construction(games, events, seed):
    require(events[0] == "map start faction seed side seconds kind slot".split(), "construction header")
    bounds = {"Flag": 7, "Cover": 7, "Bunker": 7, "Upgrade": 7, "Grid": 6, "Tower": 1,
              "Station": 7, "Embrasure": 7}
    duration = {tuple(g[:3]): float(g[3]) for g in games}
    previous = {}
    for line, event in enumerate(events[1:], 2):
        require(len(event) == 8 and event[3] == seed and event[4] in ("W", "E"), f"build key {line}")
        match = tuple(event[:3])
        time, kind, slot = float(event[5]), event[6], int(event[7])
        require(match in duration and previous.get(match, 0) <= time <= duration[match] + .06, f"build time {line}")
        require(0 <= slot < bounds.get(kind, 0), f"build slot {line}")
        previous[match] = time


def verify_gates(front, gates):
    require(len(gates) == len(front), "gate phase count")
    require(gates[0] == front[0][:6] +
            "empty open_empty no_guard down crew returning elsewhere closing medic other no_goal no_foot idle_reserve".split(),
            "gate header")
    for line, (a, b) in enumerate(zip(front[1:], gates[1:]), 2):
        require(len(b) == 19 and b[:6] == a[:6], f"gate phase {line}")
        values = list(map(int, b[6:]))
        empty, opened, absent, down, crew, returning, elsewhere, closing, medic, other, no_goal, no_foot, reserve = values
        steps, captured, unsafe, uncovered, all_down, all_crew, _, aims = map(int, a[6:14])
        require(min(values) >= 0 and 0 <= captured <= unsafe <= steps and empty == uncovered <= unsafe
                and opened <= min(empty, captured) and empty - opened <= unsafe - captured, f"gate exposure {line}")
        require(empty == absent + down + crew + returning + elsewhere and closing <= returning
                and down <= all_down and crew <= all_crew, f"gate guard {line}")
        require(empty == returning + medic + other + no_goal + no_foot and reserve <= no_goal
                and returning + medic + other <= aims, f"gate relief {line}")


def verify(before, after, experiment=False):
    names = ["strategy", "front", "economy", "fleets"]
    # Keep support for comparing a pre-Q01 baseline with Q01.
    for extra in ("flanks", "returns", "support", "construction", "gates"):
        if (before / (extra + ".tsv")).exists():
            names.append(extra)
    for name in names:
        old, new = rows(before, name), rows(after, name)
        require((name == "construction" or len(new) > 1) and len(old) == len(new) and old[0] == new[0], name)
        ignore = old[0].index("wall_ms") if name == "strategy" else -1
        for line, (a, b) in enumerate(zip(old, new), 1):
            require(len(a) == len(b) == len(old[0]), f"{name} width {line}")
            require(all(x == y or k == ignore for k, (x, y) in enumerate(zip(a, b))),
                    f"{name} differs on line {line}")
    validate(after, experiment, needs_returns="flanks" in names, needs_support="returns" in names, verbose=True)


def validate(after, experiment=False, *, needs_returns=True, needs_support=True, verbose=False):
    games = rows(after, "strategy")[1:]
    expected = {(m, n, f) for m in ("Port", "Winter") for n in ("4", "6", "8") for f in ("T", "CT")}
    require(len(games) == 12 and {tuple(g[:3]) for g in games} == expected, "incomplete duel series")
    front, flanks = rows(after, "front"), rows(after, "flanks")
    if needs_returns or (after / "returns.tsv").exists():
        verify_returns(front, rows(after, "returns"), experiment)
    if needs_support or (after / "support.tsv").exists():
        verify_support(front, rows(after, "support"))
    if (after / "gates.tsv").exists():
        verify_gates(front, rows(after, "gates"))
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
    seed = next(iter(keys))[3]
    if (after / "construction.tsv").exists():
        verify_construction(games, rows(after, "construction"), seed)
    if not verbose:
        return int(seed)
    print(f"PASS {len(games)} pairs, {len(keys)} faction/phase rows")
    for side, (steps, ticks, foot, low, plant) in totals.items():
        print(f"{side} start=4 first 180s: safe {ticks}/{steps}, low HP {low}/{foot}, plant {plant}/{steps}")


if __name__ == "__main__":
    if len(sys.argv) != 3 and not (len(sys.argv) == 4 and sys.argv[3] == "--collective-flanks"):
        sys.exit("compare.py BASELINE_DIRECTORY CANDIDATE_DIRECTORY [--collective-flanks]")
    verify(Path(sys.argv[1]), Path(sys.argv[2]), len(sys.argv) == 4)
