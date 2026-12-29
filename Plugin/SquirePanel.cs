using GameHelper;
using GameHelper.Plugin;
using GameHelper.RemoteObjects.UiElement;
using GameOffsets.Objects.UiElement;
using System.Reflection;

namespace Poe2MCP;

internal sealed class SquirePanel
{
    internal Dictionary<string,string> Items { get; }=new();
    private object? last;
    private long lastAt;
    public string Status { get; private set; } = "Open Squire equipment";
    private const int TileEntity=1248; // Same item tile field as HoverTooltipReader.
    private static string? Slot(string path)
    {
        if(path.Contains("/Shields/") || path.Contains("/Foci/") || path.Contains("/Bucklers/") ||
            path.Contains("/Quivers/")) return "Offhand";
        if(path.Contains("/Weapons/")) return "Weapon";
        if(path.Contains("/BodyArmours/")) return "Body Armour";
        if(path.Contains("/Helmets/")) return "Helmet";
        if(path.Contains("/Gloves/")) return "Gloves";
        if(path.Contains("/Boots/")) return "Boots";
        return null;
    }

    private IntPtr anchor;
    private string? learned;
    internal void Anchor(IntPtr item) => anchor=item;

    private static IEnumerable<(string,IntPtr)> Roots()
    {
        var ui=Core.States.InGameStateObject.GameUi;
        var panels=new[]{("left",ui.LeftPanel),("right",ui.RightPanel),("container",ui.GenericItemContainer)};
        var used=new HashSet<IntPtr>();
        foreach(var (name,p) in panels)
            if(p!=null && p.Address!=0 && p.IsVisible && used.Add(p.Address))
                yield return (name,p.Address);
        // Summon Squire can be a top-level window even with the Skills panel closed.
        var root=ui.GetPanelAt(ui.Address);
        if(root==null)yield break;
        var size=Core.Process.WindowArea.Size;
        if(root[76] is {IsVisible:true} known && used.Add(known.Address))
            yield return ("squire-window",known.Address);
        for(int index=0;index<Math.Min(root.TotalChildrens,256);index++)
        {
            if(root[index] is not {IsVisible:true} child || used.Contains(child.Address))continue;
            var at=child.Position;
            var bounds=child.Size;
            if(at.X < -20 || at.X > size.Width*.65f || bounds.X < 140 || bounds.Y < 120 || bounds.X > size.Width*.85f)
                continue;
            if(used.Add(child.Address))yield return ($"window-{index}",child.Address);
        }
    }

    public object Read(Type gear)
    {
        var ui=Core.States.InGameStateObject.GameUi;
        var now=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if(now-lastAt>120000) { last=null; Items.Clear(); }

        bool fresh=false;
        bool skills=false;
        int remaining=6200;
        foreach(var (side,root) in Roots())
        {
            if(fresh) break;
            if(remaining<=0) break;
            bool dedicated=side=="squire-window";
            var queue=new Queue<(IntPtr node,IntPtr parent,string key,int depth)>();
            queue.Enqueue((root,0,"",0));
            var seen=new HashSet<IntPtr>();
            var labels=new List<string>();
            var tiles=new Dictionary<IntPtr,(string slot,string key)>();
            bool inventory=false;
            int budget=Math.Min(remaining,side.StartsWith("window")?800:1800);
            while(queue.Count>0 && budget-->0)
            {
                var (addr,parent,key,depth)=queue.Dequeue();
                if(!seen.Add(addr) || !Core.Process.TryRead<UiElementBaseOffset>(addr,out var node)
                   || node.Self!=addr || (parent!=0 && node.ParentPtr!=parent) || !UiElementBaseFuncs.IsVisibleChecker(node.Flags)) continue;
                int n=(int)node.ChildrensPtr.TotalElements(IntPtr.Size);
                if(n<0 || n>512 || depth>23) continue;
                if(n==0 || n<4)
                {
                    var text=UiElementBase.ReadLabelText(addr)?.Trim();
                    if(text!=null && (text.Equals("Summon Squire",StringComparison.OrdinalIgnoreCase) ||
                        text.Equals("Squire",StringComparison.OrdinalIgnoreCase))) labels.Add(key);
                    if(string.Equals(text,"Inventory",StringComparison.OrdinalIgnoreCase)) inventory=true;
                }
                if(Core.Process.TryRead<IntPtr>(addr+TileEntity,out var item) && item.ToInt64()>65536
                    && (item.ToInt64()&7)==0 && !tiles.ContainsKey(item)
                    && PluginUiElementReflection.TryValidateItemAddress(item,out var path,out _))
                {
                    if(side=="left" && path.Contains("SkillGemAscendancySquireCompanion")) skills=true;
                    var slot=Slot(path);
                    if(slot!=null) tiles[item]=(slot,key);
                }
                if(node.ChildrensPtr.First==0) continue;
                for(int j=0;j<n && queue.Count<1500;j++)
                {
                    if(Core.Process.TryRead<IntPtr>(node.ChildrensPtr.First+j*IntPtr.Size,out var child) && child!=0)
                        queue.Enqueue((child,addr,key+"/"+j,depth+1));
                }
            }
            remaining-=seen.Count;

            bool matched=anchor!=0 && tiles.ContainsKey(anchor) && side!="left";
            if(side.StartsWith("window") && labels.Count==0 && tiles.Count==0) continue;
            if(inventory || side=="right" || tiles.Count is <1 or >6 || queue.Count>0 || fresh) continue;

            string signature=side+":"+string.Join(",",tiles.Values.Select(t=>t.key+":"+t.slot).Order());
            if(matched && skills) learned=signature;
            // A verified title or an explicit matching tooltip is required.
            if(labels.Count==0 && !matched && !(skills && learned==signature)) continue;
            var equipment=new Dictionary<string,object>();
            var describe=gear.GetMethod("TryDescribe",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public)!;
            foreach(var (item,tile) in tiles)
            {
                var key=tile.slot;
                if(dedicated && tile.key=="/3/21/0") key="Offhand";
                if(equipment.ContainsKey(key)) key+=" 2";
                object?[] parts={item,null,null,null};
                if(describe.Invoke(null,parts) is true && parts[1] is string raw)
                    equipment[key]=new {status="panel",item=raw,baseName=parts[2] as string};
            }
            if(equipment.Count==0) continue;
            Items.Clear();
            foreach(var pair in equipment)
            {
                var row=System.Text.Json.JsonSerializer.SerializeToElement(pair.Value);
                var label=row.GetProperty("baseName").GetString() ?? "Item";
                try
                {
                    using var doc=System.Text.Json.JsonDocument.Parse(row.GetProperty("item").GetString()!);
                    if(doc.RootElement.TryGetProperty("name",out var name) && name.GetString() is {Length:>0} title)
                        label=title;
                }
                catch(System.Text.Json.JsonException) { }
                Items[pair.Key]=label;
            }
            lastAt=now;
            last=new {captured=now,side,equipment,confirmation=labels.Count>0?"squire_title":"user_capture"};
            fresh=true;
            Status=$"{equipment.Count} items    /    {DateTime.Now:T}";
        }
        anchor=0;
        if(!fresh) Status=last==null?"Open Squire equipment":$"Last panel capture {(now-lastAt)/1000}s ago";
        return new {fresh,last};
    }
}

