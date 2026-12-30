import asyncio, json, sys, tempfile, time
from pathlib import Path
from unittest.mock import patch
from mcp import ClientSession, StdioServerParameters
from mcp.client.stdio import stdio_client
import server
import builds
import loadout as live_loadout


def test_class_dependent_passives():
    catalog = {
        "59915": {
            "name": "Projectile Damage",
            "stats": ["10% increased Projectile Damage"],
            "isSwitchable": True,
            "options": {"Duelist": {"name": "Attack Damage", "stats": ["10% increased Attack Damage"]}},
        }
    }
    node = catalog["59915"]
    assert builds.passive_label(node, "Duelist") == ("Attack Damage", ["10% increased Attack Damage"])
    assert builds.passive_label(node, "Mercenary") == ("Projectile Damage", ["10% increased Projectile Damage"])
    assert builds.passive_label(node) == (None, None)

    tree = {"status": "recent", "sections": {"Passive": {"hashes": [59915]}}}
    with patch.object(live_loadout, "read", return_value=tree), patch.object(builds, "nodes", return_value=catalog):
        result = live_loadout.query(Path("unused"), "Passive", "Projectile")
    assert result["class_dependent_passive_ids"] == [59915]
    assert result["node_labels"] == {}
    assert result["data"]["hashes"] == [59915]

async def test():
    test_class_dependent_passives()
    with tempfile.TemporaryDirectory() as folder:
        server.snapshot = Path(folder) / 'hover.json'
        assert server.get_hovered_item()['status'] == 'waiting'
        server.snapshot.write_text('{')
        assert server.get_skills()['status'] == 'invalid_or_unavailable'
        sample = dict(captured=0, Skills=[
            dict(source='verified', UsedSupportSockets=1, SupportSockets=3),
            dict(source='skill_level_estimate', UsedSupportSockets=None, SupportSockets=4)])
        server.snapshot.write_text(json.dumps(sample))
        assert server.get_skills()['status'] == 'expired'
        sample['captured'] = int(time.time()*1000)
        server.snapshot.write_text(json.dumps(sample))
        root = Path(folder)
        saved = root / "Builds"
        saved.mkdir()
        xml = '<PathOfBuilding2><Build level="42"><PlayerStat stat="FireResist" value="55"/></Build><Items><Item id="1">Test Ring</Item><Slot name="Ring 1" itemId="1"/></Items></PathOfBuilding2>'
        (saved/"test.xml").write_text(xml)
        exported = root/"Live.xml"
        exported.write_text(xml)
        prices = root/"prices.json"
        prices.write_text(json.dumps({"League":"Test","LastFetchUtc":"2026-01-01T00:00:00Z",
                                      "FlatPricesChaos":{"divineorb":25},"ChaosPerDivine":25}))
        log = root/"Client.txt"
        log.write_text("")
        params = StdioServerParameters(command=sys.executable, args=['-c',
            f'import server; server.snapshot=server.Path({str(server.snapshot)!r}); server.builds.folder=server.Path({str(saved)!r}); server.builds.export=server.Path({str(exported)!r}); server.builds.prices=server.Path({str(prices)!r}); server.builds.log=server.Path({str(log)!r}); server.builds.plugin=server.Path({str(root)!r}); server.server.run()'],
            cwd=str(Path(__file__).resolve().parent))
        async with stdio_client(params) as streams, ClientSession(*streams) as client:
            await client.initialize()
            assert len((await client.list_tools()).tools) == 20
            for name in ['get_hovered_item','get_skills']:
                result = await client.call_tool(name,{})
                assert not result.isError and result.structuredContent['status']=='last_capture'
            a,b = result.structuredContent['skills']
            assert a['free_sockets']==2 and 'free_sockets' not in b
            live = server.snapshot.with_name("character.json")
            live.write_text(json.dumps({"captured":int(time.time()*1000),"level":42}))
            result = await client.call_tool("get_live_character",{})
            assert result.structuredContent["character"]["level"] == 42
            details = root/"details.json"
            details.write_text(json.dumps({"captured":int(time.time()*1000),"skills":{"active":["Spark"]}}))
            async def overview():
                r=await client.call_tool("analyze_current_character",{})
                return r.structuredContent
            loadout=root/"loadout.json"
            async def gear(section):
                return (await client.call_tool("get_live_loadout",{"section":section})).structuredContent
            assert (await gear("Gear"))["status"]=="waiting"
            sample={"captured":int(time.time()*1000),"sections":{"Gear":{"Ring 1":json.dumps({"name":"Test"}),"Ring 2":None},
              "Skill":{"groups":[{"gemId":"test"}]},"Passive":{"hashes":[1],"complete":True}}}
            loadout.write_text(json.dumps(sample))
            assert (await gear("Gear"))["data"]["Ring 1"]["name"]=="Test"
            assert (await gear("summary"))["slots"]["Gear"]==["Ring 1"]
            assert (await gear("Passive"))["data"]["complete"]
            assert (await gear("Skill"))["data"]["groups"][0]["gemId"]=="test"
            assert (await gear("Jewel"))["status"]=="section_unavailable"
            async def companion():
                return (await client.call_tool("get_live_squire",{})).structuredContent
            assert (await companion())["status"]=="reader_unavailable"
            sample["companion"]={"equipment":{"Weapon":{"status":"read","item":json.dumps({"name":"Staff"})}},
                                 "unit":{"status":"unconfirmed","health":{"Current":999}}}
            loadout.write_text(json.dumps(sample))
            assert (await companion())["status"]=="squire_skill_unconfirmed"
            sample["sections"]["Skill"]["groups"][0]["gemId"]="Metadata/Items/Gems/SkillGemAscendancySquireCompanion"
            loadout.write_text(json.dumps(sample))
            sq=await companion()
            assert sq["equipment"]["Weapon"]["status"]=="unverified_slot" and "health" not in sq["unit"]
            sample["companion"]["mapped"]={"88":"Weapon"}
            sample["companion"]["manual"]={"Weapon":{"captured":int(time.time()*1000),"item":json.dumps({"name":"Other"})},"Boots":{"captured":1}}
            sample["companion"]["unit"]["status"]="owned_match"
            sample["companion"]["unit"]["skillStats"]=[{
                "skillId":"BladeOfNight","averageHit":123.5,"attacksPerSecond":3.25,
                "dps":401.375,"cooldownSeconds":None,"status":"reported"}]
            sample["companion"]["unit"].update(areaLevel=65,playerWeaponIndex=1,type="Squire",buffState=[
                {"id":"flame_link_target","stage":1,"charges":0,"effectiveness":0}])
            sample["sectionReads"]={"Jewel":{"checkedAt":int(time.time()*1000),"status":"verified_current"}}
            sample["sections"]["Jewel"]={"0":json.dumps({"name":"Dusk Splinter"})}
            loadout.write_text(json.dumps(sample))
            async def compare_damage(action):
                return (await client.call_tool("compare_squire_damage",{"action":action})).structuredContent
            assert (await compare_damage("compare"))["status"]=="baseline_missing"
            sample["sections"]["Jewel"]={"0":json.dumps({"name":"From Nothing"})}
            sample["sections"]["GearJewels"]={"Gloves socket 2":json.dumps({"name":"Dusk Splinter"})}
            sample["sectionReads"]["GearJewels"]={"checkedAt":int(time.time()*1000),"status":"verified_current"}
            loadout.write_text(json.dumps(sample))
            assert (await gear("GearJewels"))["data"]["Gloves socket 2"]["name"]=="Dusk Splinter"
            baseline=(await compare_damage("save"))["baseline"]
            assert baseline["verified_jewels"]==["From Nothing"] and baseline["verified_glove_jewels"]==["Dusk Splinter"]
            sample["companion"]["unit"]["skillStats"][0]["dps"]=441.5125
            loadout.write_text(json.dumps(sample))
            compare=await compare_damage("compare")
            assert compare["status"]=="compared" and compare["deltas"]["dps"]["percent"]==10
            sample["companion"]["unit"]["buffState"][0]["charges"]=10
            loadout.write_text(json.dumps(sample))
            compare=await compare_damage("compare")
            assert compare["status"]=="different_context" and compare["changed"]==["buffState"] and "deltas" not in compare
            sq=await companion()
            assert sq["unit"]["health"]["Current"]==999
            skill=sq["unit"]["skillStats"][0]
            assert skill["skillId"]=="BladeOfNight" and skill["averageHit"]==123.5
            assert skill["attacksPerSecond"]==3.25 and skill["cooldownSeconds"] is None
            assert sq["equipment"]["Weapon"]["item"]["name"]=="Staff"
            assert sq["manual_captures"]["Weapon"]["item"]["name"]=="Other"
            assert "Boots" not in sq["manual_captures"]
            panel={"fresh":True,"last":{"captured":int(time.time()*1000),"equipment":{
                "Helmet":{"item":json.dumps({"name":"Test Crown"})}}}}
            sample["companion"]["panel"]=panel
            loadout.write_text(json.dumps(sample))
            sq=await companion()
            assert sq["panel_status"]=="visible" and sq["equipment"]["Helmet"]["item"]["name"]=="Test Crown"
            panel["fresh"]=False
            loadout.write_text(json.dumps(sample))
            sq=await companion()
            assert sq["panel_status"]=="last_seen" and "Helmet" not in sq["equipment"]
            panel["last"]["captured"]=1
            loadout.write_text(json.dumps(sample))
            assert "panel_equipment" not in (await companion())
            sample["captured"]=1
            loadout.write_text(json.dumps(sample))
            assert (await gear("Gear"))["status"]=="expired"
            assert (await companion())["status"]=="expired"
            check=await overview()
            assert check["active_skills"]==["Spark"] and check["pob_estimates"]["resistance_shortfall"]=={"Fire":20}
            exported.write_text(xml.replace('level="42"', 'level="41"'))
            assert (await overview())["export_status"]=="level_mismatch_or_unknown"
            import os
            os.utime(exported,(time.time()-180, time.time()-180))
            assert (await overview())["export_status"]=="stale"
            live.write_text('{"captured":0}')
            assert (await client.call_tool("get_live_character",{})).structuredContent["status"]=="expired"
            for tool in (await client.list_tools()).tools:
                if tool.name in ("get_live_character","get_skills","get_hovered_item"): continue
                args = {"compare_items":{"slot":"Ring 1","candidate_text":"New Ring"},"value_loot":{"quantities":{"Divine Orb":1}},
                        "compare_builds":{"before":"","after":""}}.get(tool.name,{})
                r = await client.call_tool(tool.name,args)
                assert not r.isError and r.structuredContent, (tool.name,r.content)
                if tool.name=="compare_builds": assert not r.structuredContent["changed_slots"]
                if tool.name=="value_loot": assert r.structuredContent["subtotal_divine"]==1
            exported.unlink()
            assert (await overview())["export_status"]=="missing"
        print("PASS")

asyncio.run(test())


