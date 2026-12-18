"""Host-side review files matching tests/Import31.cs. No operation on a career."""
from __future__ import annotations
from contextlib import ExitStack
from collections import Counter
import csv
from pathlib import Path
import re

from .base import G31, identities, keys, read

SLOTS = ("LW", "C", "RW", "LD", "RD", "G")
SCHEMAS = {
    "position-fit": "player_id,season,as_of,LW,C,RW,LD,RD,G,shoots,catches",
    "skills-start": "player_id,season,as_of,key,value,method,confidence,source_id",
    "sources": "source_id,source_season,observed_on,precision,reference,basis",
}


def _writer(stack, path, schema):
    fh = stack.enter_context(path.open("w", newline="", encoding="utf-8"))
    rows = csv.writer(fh, lineterminator="\n")
    rows.writerow(schema.split(","))
    return rows.writerow


def _route(p, entry):
    if p["league"] == "NHL":
        return "external", "NHL"
    if not entry:
        return "external", "not_in_G31"
    if entry["action"] != "REVIEW":
        return "external", entry["action"]
    if entry["league"] != p["league"] or entry["game_position"] != p["position"]:
        return "external", "league_or_position_conflict"
    return "archive", "G31_REVIEW"


def write(path: Path, profiles):
    """Export already computed estimates. Never feed an export back into a model.

    archive = subset of G31 day-zero IDs, external = NHL or manual review only.
    An event is measured but its 1–99 transformation remains an estimate.
    """
    path = Path(path)
    roster = identities()
    fields = keys()
    holds = {(r["player_id"], r["field"]) for r in read(G31 / "archive/field-holds.csv")
             if r["import_action"] == "skip_field"}
    holds.add(("sim100168", "shoots"))
    counters = Counter()
    seen = set()
    with ExitStack() as stack:
        writers = {}
        for folder in ("archive", "external"):
            directory = path / folder
            directory.mkdir(parents=True, exist_ok=True)
            writers[folder] = {k: _writer(stack, directory / f"{k}.csv", schema)
                               for k, schema in SCHEMAS.items()}
        index = _writer(stack, path / "routes.csv", "player_id,league,position,directory,reason,fields_held")
        for p in sorted(profiles, key=lambda a: a["id"]):
            pid = p["id"]
            if pid in seen or not re.fullmatch(r"[a-zA-Z0-9][a-zA-Z0-9._:-]*", pid):
                raise ValueError(f"Duplicate or invalid ID {pid}")
            seen.add(pid)
            group, reason = _route(p, roster.get(pid))
            writers_for_player = writers[group]
            goalie = p["position"] == "G"
            if set(p["skills"]) != set(fields[goalie]):
                raise ValueError(f"Wrong skill list for {pid}")
            common = [pid, "2026/27", "2026-08-01"]
            side = "catches" if goalie else "shoots"
            hand = p.get("hand") or ""
            if hand not in ("L", "R", ""):
                raise ValueError(f"Unknown hand for {pid}")
            fit = p.get("positionFit") or "??????"
            if not re.fullmatch(r"[0123?]{6}", fit):
                raise ValueError(f"Invalid fit for {pid}")
            positions = [p.get(slot, fit[i]) for i, slot in enumerate(SLOTS)]
            positions = [None if n in (None, "?", "") else int(n) if str(n) in ("0", "1", "2", "3") else n
                         for n in positions]
            if any(n not in (0, 1, 2, 3, None, "") for n in positions):
                raise ValueError(f"Invalid position map for {pid}")
            if any(positions[:5] if goalie else positions[5:]):
                raise ValueError(f"Class conflict for {pid}")
            held = [s for s in (*SLOTS, side) if (pid, s) in holds]
            if side in held:
                hand = ""
            values = [None if s in held or n is None or n == "" else int(n) for s, n in zip(SLOTS, positions)]
            writers_for_player["position-fit"](common + values + (["", hand] if goalie else [hand, ""]))
            counters[group + "_players"] += 1
            index([pid, p["league"], p["position"], group, reason, "|".join(held)])
            for key in fields[goalie]:
                value, category, confidence = p["skills"][key]
                if not (1 <= value <= 99 and int(value) == value and 0 <= confidence <= 1
                        and category in {"A", "B", "C", "D", "E"}):
                    raise ValueError(f"Invalid {pid} {key}")
                method = "prior" if category == "E" else "estimated"
                label = "high" if confidence >= .75 else "medium" if confidence >= .45 else "low"
                src = f"v3:{pid}:{key}"
                writers_for_player["skills-start"](common + [key, int(value), method, label, src])
                # source_season is the horizon of the derived model, not the season of every raw event.
                writers_for_player["sources"]([src, "2025/26", "", "season", f"SkillEvidence.parquet#{pid}/{key}",
                                               f"G3.4 model through 2025/26, category {category}"])
                counters[group + "_skills"] += 1
    return dict(counters)
