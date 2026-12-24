"""Собирает уроки tutorial/NN-*.md из шаблонов src/*.in: блоки @@sql запускаются на чистой базе shop_ref
(контейнер learn-postgres), результат подставляется в текст. Запуск из корня репозитория:
  py -3.13 postgresql/tutorial/build.py [фильтр по имени, например 04 07]

Директивы (отдельная строка):
  @@sql          SQL + результат (ошибка в выводе = ошибка сборки)
  @@sql nores    только SQL; запускается для проверки, вывод не показывается
  @@sql err      SQL + результат, ошибки допустимы (показываются как есть)
  @@end          конец блока
"""
import re
import subprocess
import sys
from pathlib import Path

DB = "shop_ref"
MAX_LINES = 30
import re as _re
NOISE = _re.compile(r"(BEGIN|COMMIT|ROLLBACK|SAVEPOINT|RELEASE|SET|RESET|CREATE [A-Z ]+|ALTER [A-Z ]+|DROP [A-Z ]+|TRUNCATE TABLE)")


def run_sql(sql):
    p = subprocess.run(
        ["docker", "exec", "-i", "learn-postgres", "sh", "-c", f"psql -U admin -d {DB} -X -v ON_ERROR_STOP=0 2>&1"],
        input=sql.encode("utf-8"),
        capture_output=True,
        timeout=300,
    )
    out = p.stdout.decode("utf-8", "replace")
    out = "\n".join(l for l in out.split("\n") if not NOISE.fullmatch(l.strip()))
    err = p.stderr.decode("utf-8", "replace")
    return out, err


def trim(text):
    lines = [l.rstrip() for l in text.strip("\n").split("\n")]
    if len(lines) > MAX_LINES:
        # оставляем начало и итоговую строку вида "(N rows)" если она есть
        tail = [lines[-1]] if re.fullmatch(r"\(\d+ rows?\)", lines[-1]) else []
        lines = lines[: MAX_LINES - 3] + ["..."] + tail
    return "\n".join(lines)


def build(src, dst):
    out_lines = []
    lines = src.read_text(encoding="utf-8").split("\n")
    i = 0
    failed = False
    while i < len(lines):
        line = lines[i]
        m = re.fullmatch(r"@@sql(?: (nores|err))?", line.strip())
        if not m:
            out_lines.append(line)
            i += 1
            continue
        mode = m.group(1)
        j = i + 1
        block = []
        while lines[j].strip() != "@@end":
            block.append(lines[j])
            j += 1
        sql = "\n".join(block)
        stdout, stderr = run_sql(sql)
        if mode != "err" and ("ERROR" in stderr or "ERROR" in stdout):
            print(f"!! {src.name}:{i + 1}: ошибка\n{sql}\n{stderr}{stdout}", file=sys.stderr)
            failed = True
        out_lines.append("```sql")
        out_lines.extend(block)
        out_lines.append("```")
        if mode != "nores":
            shown = stdout
            if stderr.strip():
                shown = (stdout.rstrip("\n") + "\n" + stderr.strip()) if stdout.strip() else stderr.strip()
            shown = trim(shown)
            if shown:
                out_lines.append("")
                out_lines.append("Результат:")
                out_lines.append("")
                out_lines.append("```text")
                out_lines.append(shown)
                out_lines.append("```")
        i = j + 1
    dst.write_text("\n".join(out_lines), encoding="utf-8", newline="\n")
    return not failed


if __name__ == "__main__":
    here = Path(__file__).resolve().parent
    only = sys.argv[1:]
    ok = True
    for f in sorted((here / "src").glob("*.in")):
        if only and not any(o in f.name for o in only):
            continue
        print("build", f.stem + ".md")
        ok &= build(f, here / (f.stem + ".md"))
    sys.exit(0 if ok else 1)
