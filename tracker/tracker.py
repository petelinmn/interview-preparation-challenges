"""Трекер повторения: что тренировал, получилось ли и когда повторить.

py -3.13 tracker/tracker.py done dotnet/158 --minutes 25 --result ok
py -3.13 tracker/tracker.py due
py -3.13 tracker/tracker.py stats
"""
import argparse
import json
import sys
from datetime import date, timedelta
from pathlib import Path

LOG = Path(__file__).with_name("log.json")

# Дни до повторения после 1-го, 2-го, ... успеха подряд.
INTERVALS = [3, 7, 21, 60]


def load(path):
    return json.loads(path.read_text(encoding="utf-8")) if path.exists() else []


def save(path, log):
    path.write_text(json.dumps(log, ensure_ascii=False, indent=2), encoding="utf-8")


def schedule(log):
    """Для каждой темы — дата следующего повторения.

    ok двигает на следующий интервал, hard повторяет через тот же интервал,
    fail начинает сначала (повторить завтра).
    """
    streaks, due = {}, {}
    for entry in sorted(log, key=lambda e: e["date"]):
        item, result = entry["item"], entry["result"]
        streak = streaks.get(item, 0)
        if result == "ok":
            streak += 1
        elif result == "fail":
            streak = 0
        streaks[item] = streak
        days = 1 if result == "fail" else INTERVALS[min(max(streak, 1), len(INTERVALS)) - 1]
        due[item] = date.fromisoformat(entry["date"]) + timedelta(days=days)
    return due


def overdue(log, today):
    """Темы, которые пора повторить: самые просроченные первыми."""
    return sorted((when, item) for item, when in schedule(log).items() if when <= today)


def stats(log):
    """По разделам (часть до «/»): попыток, успешных, минут."""
    result = {}
    for entry in log:
        section = entry["item"].split("/")[0]
        row = result.setdefault(section, {"total": 0, "ok": 0, "minutes": 0})
        row["total"] += 1
        row["ok"] += entry["result"] == "ok"
        row["minutes"] += entry.get("minutes") or 0
    return result


def main(argv=None, path=LOG, today=None):
    today = today or date.today()
    parser = argparse.ArgumentParser(description="Трекер повторения")
    commands = parser.add_subparsers(dest="command", required=True)
    done = commands.add_parser("done", help="записать попытку")
    done.add_argument("item", help="раздел/тема, например dotnet/158 или theory/async")
    done.add_argument("--result", choices=["ok", "hard", "fail"], required=True)
    done.add_argument("--minutes", type=int)
    commands.add_parser("due", help="что повторить сегодня")
    commands.add_parser("stats", help="сводка по разделам")
    args = parser.parse_args(argv)

    log = load(path)
    if args.command == "done":
        log.append({"item": args.item, "result": args.result,
                    "minutes": args.minutes, "date": today.isoformat()})
        save(path, log)
        print(f"Записано. Повторить {schedule(log)[args.item]:%d.%m.%Y}")
    elif args.command == "due":
        rows = overdue(log, today)
        for when, item in rows:
            print(f"{item}  (с {when:%d.%m.%Y})")
        if not rows:
            print("На сегодня повторять нечего.")
    else:
        for section, row in sorted(stats(log).items()):
            print(f"{section}: попыток {row['total']}, успешных {row['ok']}, минут {row['minutes']}")


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    main()
