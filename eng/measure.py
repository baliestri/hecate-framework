#!/usr/bin/env python3
"""Measures the showcases and prints the tables of the wiki. Run it from WSL, with nothing else running.

    ./eng/measure.py                    # every table
    ./eng/measure.py effects lighting   # some of them
    ./eng/measure.py --list

It publishes the showcases of the working tree, and measures one thing at a time with their --benchmark. Each number is
the median of the rounds, with the smallest and the largest one. The load of the computer is checked before the
first table and after each one, which is measured again when something else was running.
"""

import argparse
import datetime
import pathlib
import re
import statistics
import subprocess
import sys
import time
from dataclasses import dataclass

ROOT = pathlib.Path(__file__).resolve().parent.parent
MOST_CPU = 15  # Percent, of the whole computer.
MOST_GPU = 5
TRIES = 3
FRAME = "frame"

FULL, UHD = "--size 1920x1080", "--size 3840x2160"
SIZES = {"1920 × 1080": FULL, "3840 × 2160": UHD, "3840 × 2160, scene at 50%": f"{UHD} --resolution 0.5"}
EFFECTS = {
    "Ambient occlusion": "--occlusion 0.6,1.3",
    "Bloom": "--bloom 1.1,0.35",
    "Fog": "--fog 0.08,40",
    "Depth of field": "--focus 40,3,0.3",
    "Color grading": "--grading -1,0.15,-0.2,86A8FF,0.8",
}


@dataclass
class Table:
    """The options of each row and of each column. The first row is measured twice, which shows how much is noise."""

    showcase: str
    options: str
    rows: dict[str, str]
    columns: dict[str, str]
    parts: tuple[str, ...] = (FRAME,)  # What the showcase measures by itself, each one in a column.


def choose(*names: str) -> str:
    """Returns the options that turn on only these effects."""
    return " ".join(option if name in names else f"{option.split()[0]} off" for name, option in EFFECTS.items())


TABLES = {
    "effects": Table(
        "Effects",
        "--preset fog",
        {"None": choose()} | {name: choose(name) for name in EFFECTS} | {"All of them": choose(*EFFECTS)},
        SIZES,
    ),
    "resolution": Table(
        "Effects",
        f"--preset fog {UHD}",
        {name: f"--resolution {name}" for name in ("1", "0.75", "0.5", "360p,nearest")},
        {"Without effects": choose(), "With all of them": choose(*EFFECTS)},
    ),
    "tables": Table(
        "Effects",
        f"--preset fog {choose()}",
        {"No table": "", "One": "--table dusk", "Two, mixed": "--table dusk,faded,0.5"},
        SIZES,
    ),
    "shapes": Table(
        "Effects",
        f"--preset focus {UHD}",
        {"Disc": ""} | {f"{sides} sides": f"--shape {sides}" for sides in range(3, 9)},
        {"3840 × 2160": ""},
    ),
    "cameras": Table(
        "Effects",
        "--preset fog",
        {"Orbit": "--camera orbit", "Perspective": "--camera perspective"},
        SIZES,
    ),
    "images": Table(
        "Images",
        "--preset many --size 1600x900",
        {cost: f"--cost {cost}" for cost in ("plain", "mask", "light", "shadow")},
        {"": ""},
        ("recording", FRAME),
    ),
    "lighting": Table(
        "Lighting",
        "",
        {"8": "--preset night", "64": "--preset lamps", "128": "--preset lamps --lamps 128"}
        | {"256": "--preset lamps --lamps 256"},
        {"1920 × 1080": FULL, "3840 × 2160": UHD},
    ),
    "liquids": Table(
        "Liquids",
        "--preset pond --zoom 6",  # The water covers half of the screen.
        {"Without the water": "--liquids off", "With it": "--liquids on"},
        SIZES,
    ),
    "river": Table(
        "Liquids",
        "--preset river --zoom 6",  # The water covers a third of the screen, with three meshes.
        {"Without the water": "--liquids off", "With it": "--liquids on"},
        SIZES,
    ),
    "particles": Table(
        "Particles",
        "",
        {
            "many, 1920 × 1080": f"--preset many {FULL}",
            "churn, 1920 × 1080": f"--preset churn {FULL}",
            "many, 3840 × 2160": f"--preset many {UHD}",
        },
        {"": ""},
        ("simulation", "extraction", "recording", "ordering", FRAME),
    ),
    "scene": Table(
        "Scene",
        "",
        {"Orbit": "--camera orbit", "Perspective": "--camera perspective"},
        {"1920 × 1080": FULL, "3840 × 2160": UHD},
    ),
    "village": Table(
        "Hd2d",
        "--light night --rain on --turns 3 --place -4.2,3.4",  # Behind a house, which vanishes, with the fire in sight.
        {
            "Everything": "",
            "Without transparency": "--transparency off",
            "Without particles": "--particles 0",
            "Without effects": "--effects none",
            "None of them": "--transparency off --particles 0 --effects none",
        },
        {"1920 × 1080": FULL, "3840 × 2160": UHD},
        ("preparation", FRAME),
    ),
}


def run(command: list[str], **more) -> str:
    """Returns what a program writes, or ends this one with what it says about its error."""
    result = subprocess.run(command, stdin=subprocess.DEVNULL, capture_output=True, text=True, check=False, **more)
    if result.returncode != 0:
        sys.exit(f"{' '.join(command)}\n{result.stdout}{result.stderr}")

    return result.stdout.replace("\r", "")


def publish(showcase: str) -> None:
    project = ROOT / f"src/prototype/Prototype.{showcase}/Prototype.{showcase}.csproj"
    output = get_program(showcase).parent
    options = "-c Release -r win-x64 --self-contained -v quiet --nologo"
    run(["dotnet", "publish", str(project), *options.split(), "-o", str(output)])


def get_program(showcase: str) -> pathlib.Path:
    return ROOT / f"artifacts/prototype-{showcase.lower()}/Prototype.{showcase}.exe"


def query_gpu(fields: str) -> list[str]:
    return run(["nvidia-smi.exe", f"--query-gpu={fields}", "--format=csv,noheader,nounits"]).strip().split(", ")


def read_load() -> tuple[float, float]:
    """Returns the percents of the CPU and of the GPU that are in use while nothing is measured."""
    time.sleep(1)  # What was just measured is still in the counters.
    cpu, gpu = [], []
    for _ in range(3):
        # Each one is an instant, where a game can seem to rest, so the largest one counts.
        gpu.append(float(query_gpu("utilization.gpu")[0]))
        counters = run(["typeperf.exe", r"\Processor(_Total)\% Processor Time", "-sc", "1"], cwd="/mnt/c")
        cpu += [float(value) for value in re.findall(r'^"[^"]+","([\d.]+)"$', counters, re.MULTILINE)]

    return statistics.mean(cpu), max(gpu)


def is_free() -> bool:
    cpu, gpu = read_load()
    if cpu <= MOST_CPU and gpu <= MOST_GPU:
        return True

    print(f"  something else is running: {cpu:.0f}% of the CPU and {gpu:.0f}% of the GPU", file=sys.stderr)
    return False


def measure(table: Table, options: str, seconds: int) -> list[float]:
    """Returns the 50th percentile of each part, in milliseconds."""
    arguments = f"{table.options} {options} --benchmark {seconds}".split()
    text = run([str(get_program(table.showcase)), *arguments])
    named = {name: float(value) for name, value in re.findall(r"^(\w+)\s+p50=([\d.]+)", text, re.MULTILINE)}
    if not named:
        named[FRAME] = float(re.search(r"p50=([\d.]+)", text)[1])

    return [named[part] for part in table.parts]


def wait_until_free() -> None:
    for _ in range(TRIES):
        if is_free():
            return

        time.sleep(5)

    sys.exit("The computer is not free. Close what is running and try again.")


def measure_round(table: Table, runs: list[tuple[str, str, str]], seconds: int) -> dict:
    """Measures a table once, on a computer that is free. What another program disturbed is thrown away."""
    for _ in range(TRIES):
        found = {(row, column): measure(table, options, seconds) for row, column, options in runs}
        if is_free():
            return found

        wait_until_free()

    sys.exit("Something else runs from time to time. Close it and try again.")


def format_table(table: Table, rows: list[str], rounds: list[dict]) -> str:
    titles = [
        " ".join(filter(None, (column, part if len(table.parts) > 1 else "")))
        for column in table.columns
        for part in table.parts
    ]
    lines = ["| " + " | ".join(["", *titles]) + " |", "| --- " * (len(titles) + 1) + "|"]
    for row in rows:
        cells = [row]
        for column in table.columns:
            for values in zip(*(found[row, column] for found in rounds), strict=True):
                cells.append(f"{statistics.median(values):.2f} ms ({min(values):.2f} to {max(values):.2f})")

        lines.append("| " + " | ".join(cells) + " |")

    return "\n".join(lines)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("tables", nargs="*", metavar="TABLE", help="which tables to measure, or all of them")
    parser.add_argument("--rounds", type=int, default=3, help="how many times to measure everything (default: 3)")
    parser.add_argument("--seconds", type=int, default=3, help="how long each measure takes (default: 3)")
    parser.add_argument("--list", action="store_true", help="show the names of the tables")
    options = parser.parse_args()
    if options.list:
        print("\n".join(TABLES))
        return

    if unknown := set(options.tables) - set(TABLES):
        parser.error(f"no table is called {', '.join(sorted(unknown))}")

    if options.rounds < 1 or options.seconds < 1:
        parser.error("--rounds and --seconds start at 1")

    chosen = {name: TABLES[name] for name in options.tables or TABLES}
    for showcase in {table.showcase: None for table in chosen.values()}:
        print(f"publishing {showcase}", file=sys.stderr)
        publish(showcase)

    results = {name: [] for name in chosen}
    rows = {
        name: [first := next(iter(table.rows)), f"{first}, again", *list(table.rows)[1:]]
        for name, table in chosen.items()
    }
    wait_until_free()
    for number in range(options.rounds):
        for name, table in chosen.items():
            print(f"round {number + 1} of {options.rounds}: {name}", file=sys.stderr)
            runs = [
                (row, column, f"{table.rows[row.removesuffix(', again')]} {more}")
                for row in rows[name]
                for column, more in table.columns.items()
            ]
            # The other way around in every second round, so that a computer that gets warmer does not choose a side.
            results[name].append(measure_round(table, runs[:: -1 if number % 2 else 1], options.seconds))

    gpu, driver = query_gpu("name,driver_version")
    cpu = re.search(r"model name\s*: (.+)", pathlib.Path("/proc/cpuinfo").read_text())[1]
    commit = run(["git", "-C", str(ROOT), "describe", "--always", "--dirty"]).strip()
    print(f"{cpu}, {gpu}, driver {driver}, {datetime.date.today()}, commit {commit}.")
    print(f"Median of {options.rounds} rounds of {options.seconds} seconds, with the smallest and the largest one.")
    for name, table in chosen.items():
        print(f"\n## {name}\n\nPrototype.{table.showcase} {table.options}\n")
        print(format_table(table, rows[name], results[name]))


if __name__ == "__main__":
    main()
