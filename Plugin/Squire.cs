using ImGuiNET;
using GameHelper;
using GameHelper.RemoteEnums;
using GameHelper.RemoteObjects.Components;
using GameOffsets.Natives;
using GameOffsets.Objects.States.InGameState;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Poe2MCP;

internal sealed class Squire
{
    private static readonly Dictionary<int,string> Slots = new()
    {
        [(int)InventoryName.MercenaryCompanionBodyArmour1]="Body Armour",
        [(int)InventoryName.MercenaryCompanionHelm1]="Helmet",
        [(int)InventoryName.MercenaryCompanionGloves1]="Gloves",
        [(int)InventoryName.MercenaryCompanionBoots1]="Boots",
        [(int)InventoryName.MercenaryCompanionWeapon1]="Weapon",
        [(int)InventoryName.MercenaryCompanionOffhand1]="Offhand"
    };

    private readonly Dictionary<int,string> mapped = new();
    private readonly Dictionary<string,object> manual = new();
    private readonly Dictionary<IntPtr,int> candidates = new();
    private static readonly string[] SlotNames=Slots.Values.ToArray();
    private int selectedSlot;
    private SquirePanel panel=new();
    private string? pending;
    private long until;
    private string message = "Select a slot, then hover its Squire item within 20s";
    internal void Settings()
    {
        ImGui.Spacing();
        ImGui.TextColored(new System.Numerics.Vector4(.97f,.77f,.45f,1),"SQUIRE    /    AUTO");
        ImGui.TextWrapped(panel.Status);
        foreach(var (slot,name) in panel.Items)
        {
            ImGui.TextDisabled(slot);
            ImGui.SameLine();
            ImGui.TextUnformatted(name);
        }
        if(!ImGui.CollapsingHeader("Manual capture")) return;
        ImGui.TextWrapped(message);
        ImGui.SetNextItemWidth(-1);
        ImGui.Combo("##SquireSlot",ref selectedSlot,SlotNames,SlotNames.Length);
        if(ImGui.Button("Capture"))
        {
            pending=SlotNames[selectedSlot];
            until=Environment.TickCount64+20000;
            message="Hover Squire "+pending+" now";
        }
        ImGui.SameLine();
        if(ImGui.Button("Clear")) Reset();
    }
    internal void Reset()
    {
        panel=new();
        mapped.Clear(); manual.Clear(); candidates.Clear();
        pending=null;
        message="Select a slot, then hover its Squire item within 20s";
    }
    internal void Capture(Type gear)
    {
        if(pending==null) return;
        if(Environment.TickCount64>until){ pending=null; message="Timed out. Select slot again"; return; }
        if(!Core.Process.Foreground) return;
        var reader=new ItemSkillSocketCheck.HoverTooltipReader();
        reader.TryReadHovered(false,true,out _);
        var snap=reader.LastDebugSnapshot;
        if(snap==null || snap.TileEntityAddress==0) return;
        var item=snap.TileEntityAddress;
        var describe=gear.GetMethod("TryDescribe",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public)!;
        object?[] parts={item,null,null,null};
        bool ok=describe.Invoke(null,parts) is true;
        if(!ok && (snap.Lines.Count<3 || !snap.Components.Any(c=>c.Contains("Mods")))) return;
        foreach(var key in mapped.Where(p=>p.Value==pending).Select(p=>p.Key).ToArray()) mapped.Remove(key);
        if(candidates.TryGetValue(item,out var id))
        {
            mapped[id]=pending;
            message=pending+" matched inventory "+id;
        }
        else message=pending+" captured from tooltip";
        panel.Anchor(item);
        manual[pending]=new {status="manual_hover", captured=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            item=ok ? parts[1] as string : null, baseName=parts[2] as string, lines=snap.Lines.Take(80).ToArray()};
        pending=null;
    }

    internal object Read(Type gear)
    {
        var result = new Dictionary<string,object>();
        try { result["equipment"] = Equipment(gear); }
        catch(Exception e) { result["equipmentError"] = e.GetBaseException().GetType().Name; }
        try { result["panel"]=panel.Read(gear); }
        catch(Exception e) { result["panelError"]=e.GetBaseException().GetType().Name; }
        result["manual"]=manual;
        result["mapped"]=mapped;

        try { result["unit"] = Unit(); }
        catch(Exception e) { result["unitError"] = e.GetBaseException().GetType().Name; }
        return result;
    }

    private object Equipment(Type gear)
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        var list=gear.GetMethods(flags).Single(m=>m.Name=="Inventories" && m.GetParameters().Length==2);
        var describe=gear.GetMethod("TryDescribe",flags)!;
        var readSlot=gear.GetMethod("TrySlot",flags)!;
        object?[] args={null,null};
        var slots=Slots.Values.ToDictionary(s=>s,s=>(object)new {status="unavailable"});
        candidates.Clear();
       
        if(list.Invoke(null,args) is not true || args[0] is not StdVector vec ||
           args[1] is not int count || count is <1 or >512 || vec.First==0) return slots;
        for(int i=0;i<count;i++)
        {
            if(!Core.Process.TryRead<InventoryArrayStruct>(vec.First+i*Unsafe.SizeOf<InventoryArrayStruct>(),out var entry)) continue;
            int id=entry.InventoryId;
            bool confirmed=mapped.TryGetValue(id,out var name);
            bool known=confirmed || Slots.TryGetValue(id,out name);
            if(!known && (id<17 || Enum.IsDefined(typeof(InventoryName),id))) continue;
            if(!confirmed && name!=null && mapped.ContainsValue(name)) continue;
            if(entry.InventoryPtr0==0 || entry.InventoryPtr1+16!=entry.InventoryPtr0) continue;
            object?[] slot={entry.InventoryPtr0,null,null,null};
            if(readSlot.Invoke(null,slot) is not true || slot[1] is not IntPtr item)
            {
                if(known) slots[name!]=new {status="unreadable",inventory=id};
                continue;
            }
            if(item==0)
            {
                if(known) slots[name!]=new {status=confirmed?"empty_slot":"unverified_slot",inventory=id};
                continue;
            }
            candidates[item]=id;
            if(!known) continue;
            object?[] parts={item,null,null,null};
            bool ok=describe.Invoke(null,parts) is true;
            slots[name!]=new {status=ok?(confirmed?"read":"unverified_slot"):"partial", inventory=id, item=confirmed?parts[1] as string:null,
                baseName=parts[2] as string, rarity=parts[3]?.ToString()};
        }
        return slots;
    }

    private static object Unit()
    {
        var area=Core.States.InGameStateObject.CurrentAreaInstance;
        if(!area.Player.TryGetComponent<Actor>(out var owner,false) || owner==null)
            return new {status="no_owner_actor"};
        var ids=owner.DeployedEntityRecords.Select(r=>unchecked((uint)r.EntityId)).ToHashSet();
        var owned=area.AwakeEntities.Values.Where(e=>e.IsValid && ids.Contains(e.Id) && e.Id!=area.Player.Id).ToArray();
        var matches=owned.Where(e=>e.Path?.Contains("Squire",StringComparison.OrdinalIgnoreCase)==true ||
                e.Path?.Contains("MercenaryCompanion",StringComparison.OrdinalIgnoreCase)==true).ToArray();
        if(matches.Length!=1) return new {status="unconfirmed",deployed=ids.Count,
            ownedTypes=owned.Select(e=>e.Path).Distinct().Take(12).ToArray()};
        var unit=matches[0];
        var data=new Dictionary<string,object>{{"status","owned_match"},{"type",unit.Path}};
        if(unit.TryGetComponent<Life>(out var life,false) && life!=null)
        {
            data["health"]=new {life.Health.Current,life.Health.Total};
            data["energyShield"]=new {life.EnergyShield.Current,life.EnergyShield.Total};
        }
        if(unit.TryGetComponent<Stats>(out var stats,false) && stats!=null)
            data["stats"]=new {items=LiveDetails.SelectStats(stats.StatsChangedByItems),
                buffsAndActions=LiveDetails.SelectStats(stats.StatsChangedByBuffAndActions)};
        if(unit.TryGetComponent<Actor>(out var actor,false) && actor!=null)
        {
            data["skills"]=actor.ActiveSkills.Keys.Take(64).ToArray();
            try
            {
                data["skillStats"]=SquireSkillStats.Read(actor);
                data["skillStatsSource"]="Game-reported stats for the owned Squire. Null fields were not reported. Values reflect the current buff state; they are not a boss DPS calculation.";
            }
            catch(Exception error)
            {
                data["skillStatsError"]=error.GetType().Name;
            }
        }
        data["captured"]=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        data["areaLevel"]=area.CurrentAreaLevel;
        try
        {
            if(unit.TryGetComponent<Buffs>(out var buffs,false) && buffs!=null)
            {
                var effects=buffs.StatusEffects.OrderBy(pair=>pair.Key,StringComparer.Ordinal).Take(128).ToArray();
                data["buffs"]=effects.Select(pair=>pair.Key).ToArray();
                data["buffState"]=effects.Select(pair=>new
                {
                    id=pair.Key, stage=pair.Value.RawStage, charges=pair.Value.Charges, effectiveness=pair.Value.Effectiveness
                }).ToArray();
            }
            if(area.Player.TryGetComponent<Stats>(out var playerStats,false) && playerStats!=null)
                data["playerWeaponIndex"]=playerStats.CurrentWeaponIndex;
        }
        catch(Exception error)
        {
            data["combatContextError"]=error.GetType().Name;
        }
        return data;
    }
}

