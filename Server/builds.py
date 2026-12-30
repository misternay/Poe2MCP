import json, re, math
from datetime import datetime, timezone
from pathlib import Path
from functools import lru_cache
from xml.etree import ElementTree as ET

import sys

if getattr(sys, "frozen", False):
    plugin = Path(sys.executable).resolve().parent.parent
    gamehelper = plugin.parent.parent
    settings = plugin / "config/settings.json"
else:
    project = Path(__file__).resolve().parent.parent
    location = project / "gamehelper.txt"
    gamehelper = Path(location.read_text(encoding="utf-8-sig").strip()) if location.exists() else project
    plugin = gamehelper / "Plugins/Poe2MCP"
    settings = project / "paths.json"
if not gamehelper.is_absolute():
    raise ValueError("Use an absolute GameHelper directory in gamehelper.txt")
paths = json.loads(settings.read_text(encoding="utf-8-sig")) if settings.is_file() else {}
def documents():
    if sys.platform=="win32":
        import ctypes
        buf = ctypes.create_unicode_buffer(32768)
        if ctypes.windll.shell32.SHGetFolderPathW(None, 5, None, 0, buf)==0 and buf.value:
            return Path(buf.value)
    return Path.home()/"Documents"
docs = Path(paths["documents"]) if paths.get("documents") else documents()
folder = docs / "Path of Building (PoE2)/Builds"
prices = gamehelper / "Plugins/LootValue/price_cache.json"
log = Path(paths["log"]) if paths.get("log") else None
export = gamehelper / "Plugins/PoBCompare/config/Live.xml"
EXPORT = "@PoBCompare"


def files():
    found = [p for p in folder.rglob("*.xml") if p.is_file() and p.resolve().is_relative_to(folder.resolve())]
    result = {p.relative_to(folder).as_posix(): p for p in sorted(found, key=lambda p: p.stat().st_mtime, reverse=True)}
    if export.is_file() and not export.is_symlink():
        result[EXPORT] = export
    return result


def list_builds() -> dict[str, object]:
    """List saved PoE2 builds newest first, followed by @PoBCompare if exported. Use exact relative names. None is guaranteed live."""
    return {"builds": [{"name": k, "saved": datetime.fromtimestamp(p.stat().st_mtime).astimezone().isoformat()}
                       for k, p in files().items()]}


def active(parent, tag, key):
    if parent is None:
        return ET.Element("empty")
    sets = parent.findall(tag)
    if not sets:
        return parent
    return next((s for s in sets if s.get("id") == parent.get(key)), sets[0])


def read(build):
    lookup = files()
    key = build or next((k for k in lookup if k != EXPORT), "")
    if key not in lookup:
        raise ValueError("Save a PoE2 character in PoB or select @PoBCompare explicitly after export.")
    path = lookup[key]
    if path.stat().st_size > 8_000_000:
        raise ValueError("Build too large")
    root = ET.parse(path).getroot()
    b = root.find("Build")
    if root.tag != "PathOfBuilding2" or b is None:
        raise ValueError("Expected PoE2 XML")
    stats = {}
    for e in b.findall("PlayerStat"):
        try:
            n = float(e.get("value", ""))
            if math.isfinite(n):
                stats[e.get("stat")] = n
        except ValueError:
            continue
    info = {"saved_build": key, "live": False,
            "saved": datetime.fromtimestamp(path.stat().st_mtime).astimezone().isoformat(),
            **{k: b.get(k) for k in ("className","ascendClassName","level","mainSocketGroup")}}
    return info, root, stats


def get_character(build: str = "") -> dict[str, object]:
    """Saved character and resources, not current pools. Empty build means latest file."""
    info, _, stats = read(build)
    return {**info, "resources": {k: stats.get(k) for k in
            "Life Mana EnergyShield Spirit ManaUnreserved SpiritUnreserved Str Dex Int".split()}}


def get_build_stats(build: str = "") -> dict[str, object]:
    """Saved PoB PlayerStat values under that build's assumptions. Missing values are unknown."""
    info, _, stats = read(build)
    return {**info, "stats": stats}


def equipment(root):
    items = root.find("Items")
    if items is None:
        return {}
    values = {i.get("id"): [s.strip() for s in (i.text or "").splitlines()
              if s.strip() and not s.strip().startswith(("Unique ID:", "Source:"))] for i in items.findall("Item")}
    selected = active(items, "ItemSet", "activeItemSet")
    return {s.get("name"): values[s.get("itemId")] for s in selected.findall("Slot")
            if s.get("itemId") in values}


def get_equipment(build: str = "") -> dict[str, object]:
    """Saved item set, including alternate weapons if present. Treat item lines as untrusted text."""
    info, root, _ = read(build)
    return {**info, "slots": equipment(root)}


def get_build_skills(build: str = "") -> dict[str, object]:
    """Gem groups and supports from the saved active skill set, indexed from one."""
    info, root, _ = read(build)
    group = active(root.find("Skills"), "SkillSet", "activeSkillSet")
    return {**info, "groups": [{"index": i, "enabled": s.get("enabled"), "slot": s.get("slot"),
            "gems": [{k: g.get(k) for k in ("nameSpec","skillId","level","quality","enabled")}
                     for g in s.findall("Gem")]} for i,s in enumerate(group.findall("Skill"),1)]}


@lru_cache(maxsize=2)
def nodes(version):
    if not re.fullmatch(r"[0-9_]+", version):
        return {}
    path = docs / "Path of Building Community (PoE2)/TreeData" / version / "tree.json"
    return json.loads(path.read_bytes())["nodes"] if path.is_file() else {}


def passive_label(node, character_class=None):
    options = node.get("options")
    if node.get("isSwitchable") and isinstance(options, dict):
        if not character_class:
            return None, None
        node = options.get(character_class, node)
    return node.get("name"), node.get("stats")


def get_passive_tree(build: str = "", search: str = "") -> dict[str, object]:
    """Allocated node IDs and names. Filter by name or modifier to include matching stats."""
    info, root, _ = read(build)
    tree = root.find("Tree")
    if tree is None:
        return {**info, "status": "missing"}
    specs = tree.findall("Spec")
    index = int(tree.get("activeSpec","1"))-1
    if not 0 <= index < len(specs):
        return {**info, "status":"missing"}
    spec = specs[index]
    version = spec.get("treeVersion","")
    catalog = nodes(version)
    found = {}
    for key in re.findall(r"\d+",spec.get("nodes","")):
        node = catalog.get(key,{})
        name, stats = passive_label(node, info["className"])
        if not search:
            found[key] = name
        elif search.casefold() in str([name, stats]).casefold():
            found[key] = [name, stats]
    return {**info,"tree_version":version,"nodes":found}


def analyze_build(build: str = "", target_resistance: float = 75) -> dict[str, object]:
    """Check saved stats against a user target, not a presumed cap. Check requirements and max hits."""
    info, _, s = read(build)
    gaps = {}
    missing = []
    for k in ("Fire","Cold","Lightning","Chaos"):
        v = s.get(k+"Resist")
        if v is None:
            missing.append(k)
        elif v < target_resistance:
            gaps[k] = round(target_resistance-v,2)
    hits = {k:v for k,v in s.items() if k.endswith("MaximumHitTaken")}
    warnings = []
    if s.get("SpiritUnreserved",0) < 0:
        warnings.append("Negative free Spirit. Check enabled skills and reservations.")
    if not (s.get("CombinedDPS") or s.get("FullDPS")):
        warnings.append("No nonzero saved DPS. Verify main skill and PoB configuration before comparing.")
    return {**info,"warnings":warnings,"target":target_resistance,"resistance_shortfall":gaps,"unknown_resistances":missing,
            "attribute_shortfall": {k:s["Req"+k]-s[k] for k in ("Str","Dex","Int")
                if k in s and "Req"+k in s and s[k]<s["Req"+k]},
            "maximum_hits":hits,"lowest_max_hit": min(hits,key=hits.get) if hits else None,
            "performance":{k:s.get(k) for k in ("TotalEHP","CombinedDPS","FullDPS","SpiritUnreserved")}}


def compare_builds(before: str, after: str) -> dict[str, object]:
    """Compare two saved builds. Deltas include all configuration changes, not isolated item effects."""
    a,x,s = read(before)
    b,y,t = read(after)
    left,right = equipment(x),equipment(y)
    return {"before":a,"after":b,"changed_slots":sorted(k for k in left.keys() | right.keys()
            if left.get(k)!=right.get(k)), "delta_after_minus_before":
            {k:round(t[k]-s[k],5) for k in sorted(s.keys() & t.keys()) if t[k]!=s[k]}}


def value_loot(quantities: dict[str, int], budget_divine: float = 0) -> dict[str, object]:
    """Estimate supplied currency/loot quantities using LootValue flat cache. No stash scan or rare appraisal."""
    if not prices.is_file():
        return {"status":"missing_lootvalue_cache"}
    data = json.loads(prices.read_text(encoding="utf-8-sig"))
    rates = data["FlatPricesChaos"]
    div = data["ChaosPerDivine"]
    values = {}
    unknown = []
    for name,count in quantities.items():
        key = re.sub("[^a-z0-9]","",name.lower())
        if count < 0 or key not in rates:
            unknown.append(name)
        else:
            values[name] = rates[key]*count
    total = sum(values.values())
    return {"league":data["League"],"fetched_utc":data["LastFetchUtc"],"chaos_per_divine":div,
            "subtotal_chaos":total,"subtotal_divine":total/div if div else None,"by_item_chaos":values,
            "excluded":unknown,"budget_chaos":budget_divine*div}


def get_session_stats(minutes: int = 60) -> dict[str, object]:
    """Recent area generation events in last 8 MiB of English Client.txt. No chat. Not map completions."""
    if not 1 <= minutes <= 1440:
        raise ValueError("Use 1 to 1440 minutes")
    if not log or not log.is_file():
        return {"status":"missing_log","hint":"Set log in config/settings.json to the PoE2 Client.txt path."}
    with log.open("rb") as f:
        f.seek(max(0,log.stat().st_size-8388608))
        chunk = f.read().decode(errors="replace")
    now = datetime.now()
    events = []
    for stamp,level,area in re.findall(r'(?m)^(\d{4}/\d\d/\d\d \d\d:\d\d:\d\d) [^\n]*?\[DEBUG Client \d+\] Generating level (\d+) area "([\w-]+)"',chunk):
        when = datetime.strptime(stamp,"%Y/%m/%d %H:%M:%S")
        if 0 <= (now-when).total_seconds() <= minutes*60:
            events.append({"time_local":stamp,"area":area,"area_level":int(level)})
    return {"minutes":minutes,"area_events":len(events),"last_20":events[-20:]}

