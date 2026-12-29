"""Save and compare a live Squire snapshot without mixing reported buff states."""
import json
import math
import os
import tempfile

import loadout


_METRICS = ("averageHit", "attacksPerSecond", "castsPerSecond", "dps")


def _sample(path, skill_id):
    data = loadout.read(path, companion=True)
    if data.get("status") != "recent":
        return data, None
    companion = data.get("companion")
    unit = companion.get("unit", {}) if isinstance(companion, dict) else {}
    if unit.get("status") != "owned_match":
        return {"status": "squire_unconfirmed"}, None
    skills = unit.get("skillStats") or []
    match = next((row for row in skills
                  if str(row.get("skillId", "")).casefold() == skill_id.casefold()), None)
    if not match or match.get("status") != "reported":
        return {"status": "skill_unavailable", "skills": [s.get("skillId") for s in skills]}, None
    if not isinstance(unit.get("buffState"), list) or not isinstance(unit.get("playerWeaponIndex"), int):
        return {"status": "context_unavailable", "hint": "Reload the updated Poe2MCP plugin."}, None
    context = {name: unit.get(name) for name in ("areaLevel", "playerWeaponIndex", "buffState", "type")}
    if data.get("section_freshness", {}).get("Jewel", {}).get("status") == "verified_current":
        jewels = [x.get("name") for x in loadout.describe(data["sections"].get("Jewel", {})).values()
                  if isinstance(x, dict) and x.get("name")]
    else:
        jewels = None
    glove_jewels = None
    if data.get("section_freshness", {}).get("GearJewels", {}).get("status") == "verified_current":
        glove_jewels = [x["name"] for x in loadout.describe(data["sections"].get("GearJewels", {})).values()
                        if isinstance(x, dict) and x.get("name")]
    sample = {"captured": unit.get("captured", data["captured"]), "skill": match, "context": context,
              "verified_jewels": jewels, "verified_glove_jewels": glove_jewels}
    return {"status": "ready"}, sample


def _save(path, sample):
    path.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.NamedTemporaryFile("w", encoding="utf-8", dir=path.parent, delete=False) as stream:
        temporary = stream.name
        json.dump(sample, stream, ensure_ascii=False)
    try:
        os.replace(temporary, path)
    finally:
        if os.path.exists(temporary):
            os.unlink(temporary)


def run(live, baseline, action, skill_id):
    if action not in ("save", "compare"):
        return {"status": "invalid_action", "hint": "Use save or compare."}
    result, current = _sample(live, skill_id)
    if current is None:
        return result
    if action == "save":
        try:
            _save(baseline, current)
        except OSError:
            return {"status": "baseline_not_saved"}
        return {"status": "saved", "baseline": current}

    try:
        with baseline.open("rb") as stream:
            before = json.loads(stream.read(131073))
        if not isinstance(before.get("context"), dict) or not isinstance(before.get("skill"), dict):
            raise ValueError
    except FileNotFoundError:
        return {"status": "baseline_missing", "hint": "Save a baseline before changing gear."}
    except (OSError, ValueError, AttributeError):
        return {"status": "invalid_baseline", "hint": "Save the baseline again."}

    out = {"baseline": before, "current": current}
    if before["skill"].get("skillId") != current["skill"]["skillId"]:
        return {"status": "different_skill", **out}
    changed = [key for key in current["context"] if before["context"].get(key) != current["context"][key]]
    if changed:
        return {"status": "different_context", "changed": changed, **out}

    deltas = {}
    for key in _METRICS:
        a, b = before["skill"].get(key), current["skill"].get(key)
        if isinstance(a, (int, float)) and isinstance(b, (int, float)) and math.isfinite(a) and math.isfinite(b):
            deltas[key] = {"difference": round(b - a, 4), "percent": round((b / a - 1) * 100, 2) if a else None}
    return {"status": "compared", "deltas": deltas, **out,
            "note": "Reported buff IDs, stage, charges, effectiveness, area level and weapon set match. Change one item at a time. This is not a boss simulation."}
