"""Build a self-contained, local report from two matching sets of complete duels."""
import argparse
import glob
import json
from pathlib import Path

from compare import require, rows, validate

SIDES = ("W", "E")
RESULTS = {"CORE DESTROYED": "W", "HQ DESTROYED": "E", "LIMIT": "-"}
INCOME = {1, 2, 5, 6}
SCENARIOS = {
    "engineers": ("Инженеры на флангах", "0.41.0", "Инженеры",
                  "В предварительной сборке инженеры укрепляют внешние флаги, а свободные бойцы поддерживают поздний штурм."),
    "flanks": ("Высадка на флангах", "0.41.0", "Общие фланги",
               "В эксперименте Коллектив может возвращаться на свои безопасные B, C, F и G."),
    "gate-relief": ("Подмена у ворот", "Инженеры", "Подмена",
                    "После потери ворот в поздней фазе ближайший свободный медик или механик может подменить защитника. Обе стороны следуют одному правилу."),
    "keep-gunner": ("Стрелок и «Призма»", "Инженеры", "Стрелок",
                    "В эксперименте Коллектив получает бойца с клинками после появления пятого бойца. В группе из четырёх остаётся штурмовик с винтовкой."),
}


def read_series(patterns, experiment=False):
    games = {}
    seeds = set()
    for pattern in patterns:
        folders = list(map(Path, glob.glob(pattern)))
        require(folders, f"No results matching {pattern}")
        for folder in folders:
            seed = validate(folder, experiment)
            require(seed not in seeds, f"Duplicate seed {seed}")
            seeds.add(seed)
            records = {}
            has_sites = (folder / "construction.tsv").is_file()
            for row in rows(folder, "strategy")[1:]:
                map_name, start, observer, duration, result = row[:5]
                require(result in RESULTS and 0 < float(duration) <= 1800, f"Result {row[:5]}")
                entry = {"t": float(duration), "win": RESULTS[result]}
                for side in SIDES:
                    entry[side] = dict(foot=0, low=0, heal=0, hp=0, revived=0, hull=0, rear=0,
                                       plant=0, flanks=0, crew=0, fallback=0, total=0, late=0, empty=0,
                                       bunker=0 if has_sites else None, upgrade=0 if has_sites else None)
                records[tuple(row[:3])] = entry
                games[seed, map_name, int(start), observer] = entry
            blocks = [rows(folder, file)[1:] for file in ("front", "flanks", "returns", "support")]
            if (folder / "gates.tsv").exists():
                header, *gates = rows(folder, "gates")
                for front, row in zip(blocks[0], gates):
                    runs = records[tuple(row[:3])].setdefault("gates", {"W": {}, "E": {}})
                    runs[row[4]][row[5]] = dict(zip(header[6:], map(int, row[6:])),
                                               steps=int(front[6]), unsafe=int(front[8]))
            for battle, lanes, waves, care in zip(*blocks):
                unit = records[tuple(battle[:3])][battle[4]]
                unit["foot"] += int(lanes[10])
                unit["low"] += int(lanes[11])
                unit["heal"] += int(care[6])
                unit["hp"] += sum(map(float, care[7:11]))
                unit["revived"] += int(care[11])
                unit["hull"] += int(care[12]) + int(care[13])
                for name, i in [("total", 6), ("rear", 7), ("plant", 8), ("crew", 13), ("fallback", 14)]:
                    unit[name] += int(waves[i])
                unit["flanks"] += sum(map(int, waves[9:13]))
                if battle[5] == "690":
                    unit["late"] += int(battle[8])
                    unit["empty"] += int(battle[9])
            if has_sites:
                for event in rows(folder, "construction")[1:]:
                    if event[6] in ("Bunker", "Upgrade"):
                        require(int(event[7]) in INCOME, "Unordered fortification outside an income sector")
                        records[tuple(event[:3])][event[4]][event[6].lower()] += 1
    return games


def paired(control, candidate):
    require(control.keys() == candidate.keys(), "Match the same seeds, maps, sizes and observers")
    return [dict(seed=k[0], map=k[1], bots=k[2], pov=k[3], runs=[control[k], candidate[k]])
            for k in sorted(control)]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--baseline", nargs="+", required=True, help="Folders or glob patterns")
    parser.add_argument("--candidate", nargs="+", required=True)
    group = parser.add_mutually_exclusive_group()
    group.add_argument("--collective-flanks", action="store_true", help="Allow the Q03 comparison group")
    group.add_argument("--scenario", choices=["engineers", "gate-relief", "keep-gunner"],
                       help="Label the compared rule set")
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    pairs = paired(read_series(args.baseline), read_series(args.candidate, args.collective_flanks))
    template = Path(__file__).with_name("report.html").read_text(encoding="utf-8")
    scenario = "flanks" if args.collective_flanks else args.scenario
    if scenario:
        title, before, after, description = SCENARIOS[scenario]
        if scenario in ("gate-relief", "keep-gunner"):
            require(all("gates" in run for pair in pairs for run in pair["runs"]), "Both variants need gates.tsv")
        template = (template.replace("Баланс двух армий", title).replace("Сравнение матчей", title)
                    .replace("Один и тот же старт разыгран в двух версиях.", description)
                    .replace("01   /   Контроль", "01   /   " + before)
                    .replace("02   /   Проверяемая версия", "02   /   " + after)
                    .replace(">Проверяемая</option>", ">" + after + "</option>")
                    .replace(">Контроль</option>", ">" + before + "</option>"))
    data = json.dumps(pairs, ensure_ascii=True, separators=(",", ":"), allow_nan=False).replace("<", "\\u003c")
    require(args.output.suffix.lower() == ".html" and not args.output.exists(), "Use a new HTML file")
    args.output.write_text(template.replace("/*DATA*/[]", data), encoding="utf-8")
    print(f"{len(pairs)} verified pairs -> {args.output}")


if __name__ == "__main__":
    main()
