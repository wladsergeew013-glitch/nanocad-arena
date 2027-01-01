"""Summarise one synthetic duel series. Input and generated tables contain no player data."""
import csv
import sys
from pathlib import Path
from compare import validate


def read(folder, name):
    with (folder / (name + ".tsv")).open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream, delimiter="\t"))


def table(folder):
    seed = validate(folder)
    matches = read(folder, "strategy")
    trips = [r for r in read(folder, "relief") if r["period"] == "end"]
    economy = read(folder, "economy")
    assets = [r for r in economy if r["period"] == "end"]
    maps = {"Winter": "Белый квартал", "Port": "Порт 17"}
    armies = {"W": "Доминион", "E": "Коллектив"}
    print(f"## Контрольная серия · {len(matches)} боёв · {seed}")
    print()
    print("| Карта | Победы Доминиона | Победы Коллектива | Лимит времени |")
    print("|---|---:|---:|---:|")
    for key, label in maps.items():
        games = [r for r in matches if r["map"] == key]
        limit = sum(g["final"] == "LIMIT" for g in games)
        win = [sum(g["final"] != "LIMIT" and int(g[hp]) == 0 for g in games)
               for hp in ("east_hp", "west_hp")]
        if sum(win) + limit != len(games):
            raise ValueError(f"Unknown result for {key}")
        print(f"| {label} | {win[0]} | {win[1]} | {limit} |")
    print()
    print("### Первые 180 секунд")
    print()
    print("| Карта | Сторона | Боёв со срезом | Точки под контролем | Пехота в строю | Пилоты | Машины в строю | Поступило энергии |")
    print("|---|---|---:|---:|---:|---:|---:|---:|")
    for key, label in maps.items():
        for side, army in armies.items():
            items = [r for r in economy if r["map"] == key and r["side"] == side and r["period"] == "180"]
            if not items:
                continue
            fields = ("flag_avg", "foot_avg", "pilot_avg", "live_avg", "produced")
            means = [sum(float(r[name]) for r in items) / len(items) for name in fields]
            print(f"| {label} | {army} | {len(items)} | " + " | ".join(f"{n:.2f}".replace(".", ",") for n in means) + " |")
    print()
    print("Численность и контроль точек усреднены по времени и боям. Пилоты учитываются отдельно от пехоты. Энергия приведена в среднем за три минуты на одну команду без стартового запаса.")
    print()
    print("### Отход к станции")
    print()
    print("| Карта | Сторона | Выбрали станцию | Дошли | Восстановились после прибытия | Снова атаковали | Выбыли по пути за ≤2 с | Выбыли позже | Другой исход до прибытия | Ещё в пути |")
    print("|---|---|---:|---:|---:|---:|---:|---:|---:|---:|")
    for key, label in maps.items():
        for side, army in armies.items():
            items = [r for r in trips if r["map"] == key and r["side"] == side]
            columns = ("station_target station_reached station_recovered station_attacked before_station_early_down "
                       "before_station_late_down before_station_other before_station_active")
            values = [str(sum(int(r[name]) for r in items)) for name in columns.split()]
            print(f"| {label} | {army} | " + " | ".join(values) + " |")
    print()
    print("### Расходы за все бои")
    print()
    print("| Сторона | Полевые работы, влияние | Энергия | Металл | Пехота, влияние | Техника, влияние | Энергия техники | Платные машины | Заводской резерв |")
    print("|---|---:|---:|---:|---:|---:|---:|---:|---:|")
    for side, army in armies.items():
        columns = "builder_cash builder_energy builder_metal infantry_cash hull_cash hull_energy paid_hulls"
        values = [sum(float(r[name]) for r in trips if r["side"] == side) for name in columns.split()]
        values.append(sum(int(r["reserve_built"]) for r in assets if r["side"] == side))
        print(f"| {army} | " + " | ".join(f"{n:.10g}" for n in values) + " |")


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("field_report.py DUEL_DIRECTORY")
    sys.stdout.reconfigure(encoding="utf-8")
    table(Path(sys.argv[1]))
