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
    internal readonly Squire Companion = new();
    private long next;
    private string? character;
    private static Assembly? cached;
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
            readers.Clear();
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
                    var type = reader.GetType();
                    object[] args = name is "ExtraGear" or "Jewel" ? new[]{readers["Gear"]} : Array.Empty<object>();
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
                        sections[name] = JsonSerializer.SerializeToElement(value);
                        updated[name] = captured;
                    }
                    messages[name] = type.GetProperty("Status")?.GetValue(reader)?.ToString();
                }
                catch(Exception e) { sections.Remove(name); updated.Remove(name); messages[name] = e.GetBaseException().GetType().Name; }
            }
            var companion = Companion.Read(readers["Gear"].GetType());
            var data = new { captured, level, sections, messages, updated, companion };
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
    internal void Capture()
    {
        if(readers.TryGetValue("Gear",out var gear)) Companion.Capture(gear.GetType());
    }
    private static readonly Guid ExpectedId = new("a50fd320-5a03-4019-a86f-d9b708fefa97");
}
