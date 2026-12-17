#!/usr/bin/env python3
"""Selektor kolejnego zadania GR8B dla pętli run-gr8b-queue.sh.

Czyta GitHub wyłącznie przez REST (`gh api`), bez GraphQL. Niczego nie zmienia na GitHubie.

Zasady wyboru:
  * kandydat: otwarte zgłoszenie z etykietą type:task,
  * kolejność: release (r0..r4, brak = na końcu), potem numer TSK, potem numer zgłoszenia,
  * pomijane: zgłoszenia z otwartym PR (odwołanie #N, TSK-NNN w tytule/treści/gałęzi PR),
    zgłoszenia z --skip oraz te, których zależności nie są spełnione:
      - task / inne zgłoszenie: musi być zamknięte,
      - story: zamknięte albo wszystkie jego taski (Parent -> story) są zamknięte.
    zgłoszenia wstrzymane przez agenta: ostatni komentarz zawiera znacznik BLOCKED_MARKER
    (albo starszy format "Claude Code: wstrzymuję ..."). Każdy późniejszy komentarz,
    np. odpowiedź właściciela, przywraca zadanie do kolejki.

Użycie:
  tools/next_task.py                 # numer, TSK i tytuł pierwszego gotowego zadania (TSV) lub nic
  tools/next_task.py --report        # podsumowanie całej kolejki z powodami pominięcia
  tools/next_task.py --skip 72 --skip 111
Kod wyjścia: 0 gdy wybrano zadanie (lub --report), 3 gdy brak gotowych zadań, 1 przy błędzie.
"""
from __future__ import annotations

import argparse
import json
import re
import subprocess
import sys

REPO_DEFAULT = "webistapl/GR8B"
ISSUE_LINK = re.compile(r"github\.com/[^/\s]+/[^/\s]+/issues/(\d+)")
BACKLOG_ID = re.compile(r"\b(TSK|US|FT|EP)-(\d{3})\b")
BLOCKED_MARKER = "<!-- gr8b-queue:blocked -->"
LEGACY_BLOCKED = re.compile(r"\AClaude Code:\s*wstrzymuj", re.I)
RELEASE_BODY = re.compile(r"\*\*Release:\*\*\s*R(\d)", re.I)


def gh_paginated(path: str) -> list[dict]:
    """Pobiera wszystkie strony z REST API. --slurp zwraca listę stron."""
    out = subprocess.run(
        ["gh", "api", "--paginate", "--slurp", path],
        check=True, capture_output=True, text=True,
    ).stdout
    pages = json.loads(out)
    return [item for page in pages for item in page]


def agent_blocked(repo: str, number: int) -> bool:
    """True, gdy ostatni komentarz zgłoszenia to wstrzymanie przez agenta kolejki."""
    comments = gh_paginated(f"repos/{repo}/issues/{number}/comments?per_page=100")
    if not comments:
        return False
    body = (comments[-1].get("body") or "").strip()
    return BLOCKED_MARKER in body or bool(LEGACY_BLOCKED.search(body))


def section(body: str, title: str) -> str:
    m = re.search(rf"^##\s+{re.escape(title)}\s*$(.*?)(?=^##\s|\Z)", body, re.M | re.S | re.I)
    return m.group(1) if m else ""


def labels(issue: dict) -> set[str]:
    return {l["name"] for l in issue.get("labels", [])}


def kind(issue: dict) -> str:
    for l in labels(issue):
        if l.startswith("type:"):
            return l[5:]
    return "unknown"


def release(issue: dict) -> int:
    for l in labels(issue):
        m = re.fullmatch(r"release:r(\d)", l)
        if m:
            return int(m.group(1))
    m = RELEASE_BODY.search(issue.get("body") or "")
    return int(m.group(1)) if m else 99


def backlog_id(issue: dict) -> str:
    m = BACKLOG_ID.search(issue.get("title") or "") or BACKLOG_ID.search(issue.get("body") or "")
    return f"{m.group(1)}-{m.group(2)}" if m else ""


def parent_of(issue: dict) -> int | None:
    m = re.search(r"\*\*Parent:\*\*\s*\[[^\]]*\]\(([^)]*)\)", issue.get("body") or "")
    if not m:
        return None
    link = ISSUE_LINK.search(m.group(1))
    return int(link.group(1)) if link else None


def dependencies(issue: dict) -> list[int]:
    # Tylko pozycje listy "- [ID](link)"; zdanie o kryteriach rodzica nie jest zależnością.
    deps = section(issue.get("body") or "", "Dependencies")
    items = re.findall(r"^\s*[-*]\s*\[[^\]]*\]\(([^)]*)\)", deps, re.M)
    return sorted({int(m.group(1)) for link in items if (m := ISSUE_LINK.search(link))})


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--repo", default=REPO_DEFAULT)
    ap.add_argument("--skip", action="append", default=[], help="numer zgłoszenia do pominięcia (można powtarzać, także listy rozdzielone spacją/przecinkiem)")
    ap.add_argument("--report", action="store_true", help="wypisz podsumowanie kolejki zamiast jednego zadania")
    args = ap.parse_args()

    skip: set[int] = set()
    for s in args.skip:
        skip.update(int(x) for x in re.split(r"[\s,]+", s) if x.strip())

    try:
        items = gh_paginated(f"repos/{args.repo}/issues?state=all&per_page=100")
        prs = gh_paginated(f"repos/{args.repo}/pulls?state=open&per_page=100")
    except subprocess.CalledProcessError as e:
        print(f"next_task: błąd gh api: {e.stderr.strip()}", file=sys.stderr)
        return 1

    issues = {i["number"]: i for i in items if "pull_request" not in i}

    # Taski każdego story (po polu Parent).
    children: dict[int, list[int]] = {}
    for n, i in issues.items():
        p = parent_of(i)
        if p is not None and kind(i) == "task":
            children.setdefault(p, []).append(n)

    # Zgłoszenia, do których odwołuje się otwarty PR.
    id_to_issue = {backlog_id(i): n for n, i in issues.items() if backlog_id(i)}
    pr_for: dict[int, list[int]] = {}
    for pr in prs:
        # Zgłoszenie PR-a: TSK/US w tytule lub nazwie gałęzi oraz jawne "Refs/Closes/Fixes #N" w treści.
        # Zwykłe wzmianki "#N" w opisie (kontekst, inne PR-y) nie blokują zadania.
        head = " ".join([pr.get("title") or "", pr["head"]["ref"]]).upper()
        refs = {id_to_issue[f"{a}-{b}"] for a, b in BACKLOG_ID.findall(head) if f"{a}-{b}" in id_to_issue}
        for group in re.findall(r"\b(?:refs?|closes?|closed|fix(?:es|ed)?|resolves?|resolved)\b((?:[\s,:]*(?:i|and)?\s*#\d+)+)", pr.get("body") or "", re.I):
            refs |= {int(n) for n in re.findall(r"#(\d+)", group)}
        for r in refs:
            pr_for.setdefault(r, []).append(pr["number"])

    def dep_ok(n: int) -> tuple[bool, str]:
        d = issues.get(n)
        if d is None:
            return False, f"#{n} nieznane"
        if d["state"] == "closed":
            return True, ""
        if kind(d) == "story":
            tasks = children.get(n, [])
            open_tasks = [t for t in tasks if issues[t]["state"] != "closed"]
            if tasks and not open_tasks:
                return True, ""
            return False, f"#{n} {backlog_id(d)} (otwarte taski: {', '.join('#%d' % t for t in open_tasks) or 'brak tasków'})"
        return False, f"#{n} {backlog_id(d)} otwarte"

    def tsk_num(i: dict) -> int:
        m = re.search(r"TSK-(\d+)", backlog_id(i))
        return int(m.group(1)) if m else 9999

    candidates = sorted(
        (i for i in issues.values() if i["state"] == "open" and kind(i) == "task"),
        key=lambda i: (release(i), tsk_num(i), i["number"]),
    )

    ready, with_pr, blocked, skipped, held = [], [], [], [], []
    for i in candidates:
        n = i["number"]
        if n in skip:
            skipped.append((i, "pominięte (--skip)"))
            continue
        if n in pr_for:
            with_pr.append((i, "otwarty PR: " + ", ".join(f"#{p}" for p in sorted(set(pr_for[n])))))
            continue
        unmet = [why for ok, why in (dep_ok(d) for d in dependencies(i)) if not ok]
        if unmet:
            blocked.append((i, "czeka na: " + "; ".join(unmet)))
            continue
        # Komentarze pobieramy tylko dla zadań, które poza tym byłyby gotowe.
        try:
            if agent_blocked(args.repo, n):
                held.append((i, "wstrzymane przez agenta (BLOCKED) — czeka na odpowiedź w zgłoszeniu"))
                continue
        except subprocess.CalledProcessError as e:
            print(f"next_task: błąd odczytu komentarzy #{n}: {e.stderr.strip()}", file=sys.stderr)
            return 1
        ready.append((i, ""))

    if args.report:
        def line(i: dict, why: str) -> str:
            r = release(i)
            return f"  #{i['number']:<4} {backlog_id(i):<8} R{r if r != 99 else '?'}  {i['title'][:70]}" + (f"\n         {why}" if why else "")
        print(f"Otwarte taski: {len(candidates)}  | z otwartym PR: {len(with_pr)}  | czekają na zależności: {len(blocked)}  | wstrzymane przez agenta: {len(held)}  | pominięte: {len(skipped)}  | gotowe: {len(ready)}")
        print(f"Otwarte PR-y w repozytorium: {len(prs)}")
        for title, group in (("Gotowe do pracy", ready), ("Wstrzymane przez agenta", held), ("Pominięte", skipped), ("Z otwartym PR", with_pr), ("Czekają na zależności", blocked)):
            print(f"\n{title}:")
            print("\n".join(line(i, w) for i, w in group) or "  (brak)")
        return 0

    if not ready:
        return 3
    i = ready[0][0]
    print(f"{i['number']}\t{backlog_id(i)}\t{i['title']}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
