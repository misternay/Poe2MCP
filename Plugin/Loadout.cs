using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

namespace Poe2MCP;

// Only use the local reader API. No plugin lifecycle, worker or updater is started.
internal sealed class Loadout
{
    private const string KnownVersion = "462D35BFDF8400FF7A669C68A0A22235AC8FEE9EF38B14F842358C0B5D7C7F2B";
    private readonly Dictionary<string,object> readers = new();
    private readonly Dictionary<string,JsonElement> sections = new();
    private readonly Dictionary<string,long> updated = new();
    private readonly Dictionary<string,object> sectionReads = new();
    internal readonly Squire Companion = new();
    private long next;
    private string? character;
    private static Assembly? cached;
    private MethodInfo? readJewelInventory;
    private Dictionary<int,string?>? priorJewels;
    private nint priorJewelInventory;
    internal long LastRead { get; private set; }
    internal int Count => sections.Count;
    private uint? owner;
    internal string Status { get; private set; } = "Loadout | Waiting for player";

    private void Init(string folder)
    {
        var bytes = File.ReadAllBytes(Path.Combine(folder,"..","..","PoBCompare","PoBCompare.dll"));
        Guid expected = Convert.ToHexString(SHA256.HashData(bytes)) switch
        {
            KnownVersion => ExpectedId,
            "682860000A5F204792BAA3A39CE25E913F1A1236CAF99BD6B8B29B04706464F7" =>
                new Guid("f10ee591-89e3-4192-9868-65d2a1d509f8"),
            _ => throw new InvalidOperationException("Unsupported PoBCompare version")
        };
        if (cached?.ManifestModule.ModuleVersionId != expected)
            cached = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a =>
                a.GetName().Name == "PoBCompare" && a.ManifestModule.ModuleVersionId == expected)
                ?? Assembly.Load(bytes);
        var asm = cached;
        foreach(var name in new[]{"Gear","ExtraGear","Skill","Passive","Jewel"})
            readers[name] = Activator.CreateInstance(asm.GetType($"PoBCompare.{name}Reader",true)!)!;
        readJewelInventory = readers["Jewel"].GetType().GetMethod("TryReadInventory", BindingFlags.Static | BindingFlags.NonPublic);
    }

    internal void Update(string folder, uint id, string? playerName, int? level, long captured)
    {
        var file = Path.Combine(folder,"loadout.json");
        if (owner != id || character != playerName)
        {
            if (character != playerName) Companion.Reset();
            owner = id;
            character = playerName;
            sections.Clear();
            updated.Clear();
            sectionReads.Clear();
            readers.Clear();
            priorJewels = null;
            priorJewelInventory = 0;
            LastRead = 0;
            next = 0;
            File.Delete(file);
        }
        if (Environment.TickCount64 < next) return;
        next = Environment.TickCount64 + 1500;
        try
        {
            if (readers.Count != 5) Init(folder);

            var messages = new Dictionary<string,string?>();
            foreach(var (name,reader) in readers)
            {
                try
                {
                    if (name == "Jewel")
                    {
                        messages[name] = UpdateJewels(captured);
                        sectionReads[name] = new { checkedAt=captured, status=sections.ContainsKey(name)?"verified_current":"unverified" };
                        continue;
                    }
                    var type = reader.GetType();
                    object[] args = name == "ExtraGear" ? new[]{readers["Gear"]} : Array.Empty<object>();
                    var value = type.GetMethod("Read")!.Invoke(reader,args);
                    // Read returns deltas. A null slot removes an item, a null batch means no change.
                    if (value is Dictionary<string,string> changes && sections.TryGetValue(name,out var prior))
                    {
                        var merged = prior.Deserialize<Dictionary<string,string?>>()!;
                        foreach(var (slot,item) in changes) merged[slot] = item;
                        value = merged;
                    }
                    if (value != null)
                    {
                        StoreSection(name,value,captured);
                    }
                    messages[name] = type.GetProperty("Status")?.GetValue(reader)?.ToString();
                    sectionReads[name] = new { checkedAt=captured,
                        status=value!=null?"reported_delta":string.IsNullOrWhiteSpace(messages[name])?"unverified":"last_known" };
                }
                catch(Exception e)
                {
                    sections.Remove(name);
                    updated.Remove(name);
                    messages[name] = e.GetBaseException().GetType().Name;
                    sectionReads[name] = new { checkedAt=captured, status="read_failed" };
                }
            }
            const string gearJewelSection = "GearJewels";
            var gearType = readers["Gear"].GetType();
            Dictionary<string,object>? gearJewels = null;
            try { gearJewels = GearJewelReader.ReadGloves(gearType); }
            catch (Exception error) { messages[gearJewelSection] = error.GetBaseException().GetType().Name; }
            if (gearJewels == null)
            {
                sections.Remove(gearJewelSection);
                updated.Remove(gearJewelSection);
            }
            else
                StoreSection(gearJewelSection,gearJewels,captured);
            messages.TryAdd(gearJewelSection,gearJewels == null ? "Glove socket contents unverified"
                : $"{gearJewels.Count} jewel(s) read from player gloves");
            sectionReads[gearJewelSection] = new { checkedAt=captured,
                status=gearJewels == null?"unverified":"verified_current" };
            var companion = Companion.Read(gearType);
            var data = new { captured, level, sections, messages, updated, sectionReads, companion };
            File.WriteAllBytes(file+".tmp",JsonSerializer.SerializeToUtf8Bytes(data));
            File.Move(file+".tmp",file,true);
            LastRead = Environment.TickCount64;
            Status = $"Loadout | {sections.Count}/5 reader results | {DateTime.Now:T}";
        }
        catch(Exception e)
        {
            LastRead = 0;
            Status = "Loadout | " + e.GetBaseException().Message;
            next = Environment.TickCount64 + 15000;
        }
    }
    private void StoreSection(string name, object value, long captured)
    {
        var element=JsonSerializer.SerializeToElement(value);
        if (!sections.TryGetValue(name,out var previous) || previous.GetRawText()!=element.GetRawText())
            updated[name]=captured;
        sections[name]=element;
    }

    private string UpdateJewels(long captured)
    {
        // The original reader returns deltas only. An omitted entry can mean
        // the item has not changed or the slot could not be read.
        object?[] args = [readers["Gear"], null, null, null, null];
        if (readJewelInventory == null || readJewelInventory.Invoke(null, args) is not true ||
            args[1] is not nint inventory || args[2] is not Dictionary<int,string?> snapshot ||
            args[3] is not int occupied || args[4] is not int readable || readable != occupied)
        {
            priorJewels = null;
            sections.Remove("Jewel");
            updated.Remove("Jewel");
            return "Jewel inventory not fully readable";
        }

        bool stable = priorJewelInventory == inventory && priorJewels is { } prior &&
            prior.Count == snapshot.Count &&
            snapshot.All(pair => prior.TryGetValue(pair.Key, out var old) && old == pair.Value);
        priorJewelInventory = inventory;
        priorJewels = snapshot;
        if (!stable)
        {
            sections.Remove("Jewel");
            updated.Remove("Jewel");
            return "Confirming current jewel slots";
        }
        StoreSection("Jewel",snapshot,captured);
        return $"{readable} / {occupied} verified in the current inventory";
    }

    internal void Capture()
    {
        if(readers.TryGetValue("Gear",out var gear)) Companion.Capture(gear.GetType());
    }
    private static readonly Guid ExpectedId = new("a50fd320-5a03-4019-a86f-d9b708fefa97");
}
