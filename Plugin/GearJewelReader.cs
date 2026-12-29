using System.Reflection;
using System.Runtime.CompilerServices;
using GameHelper;
using GameHelper.Plugin;
using GameHelper.RemoteEnums;
using GameOffsets.Natives;
using GameOffsets.Objects.States.InGameState;

namespace Poe2MCP;

internal static class GearJewelReader
{
    private const BindingFlags StaticMethod = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    // PoBCompare serializes socket contents as base names. Resolve item
    // entities before that conversion so a Sapphire's name and rolls survive.
    public static Dictionary<string, object>? ReadGloves(Type gear)
    {
        var inventories = gear.GetMethod("Inventories", StaticMethod, null,
            [typeof(StdVector).MakeByRefType(), typeof(int).MakeByRefType()], null);
        var trySlot = gear.GetMethod("TrySlot", StaticMethod);
        var components = gear.GetMethod("Components", StaticMethod);
        var describe = gear.GetMethod("TryDescribe", StaticMethod);
        if (inventories == null || trySlot == null || components == null || describe == null) return null;
        object?[] inventory = [null, null];
        if (inventories.Invoke(null, inventory) is not true || inventory[0] is not StdVector rows ||
            inventory[1] is not int count || count is < 1 or > 512 || rows.First == 0) return null;

        var result = new Dictionary<string, object>();
        for (int i = 0; i < count; i++)
        {
            if (!Core.Process.TryRead<InventoryArrayStruct>(rows.First + i * Unsafe.SizeOf<InventoryArrayStruct>(), out var row))
                return null;
            if (row.InventoryId != (int)InventoryName.Gloves1) continue;
            if (row.InventoryPtr0 == 0 || row.InventoryPtr1 + 16 != row.InventoryPtr0) return null;
            object?[] slot = [row.InventoryPtr0, null, null, null];
            if (trySlot.Invoke(null, slot) is not true || slot[1] is not nint gloves) return null;
            if (gloves == 0) return result;
            object?[] parts = [gloves, null];
            if (components.Invoke(null, parts) is not true || parts[1] is not Dictionary<string, nint> list)
                return null;

            if (list.TryGetValue("Sockets", out var sockets))
            {
                for (int j = 0; j < 6; j++)
                {
                    if (!Core.Process.TryRead<int>(sockets + 0x18 + 4 * j, out var kind)) return null;
                    if (kind == 0) continue;
                    if (!Core.Process.TryRead<nint>(sockets + 0x30 + 8 * j, out var item)) return null;
                    if (item == 0) continue;
                    if (!PluginUiElementReflection.TryValidateItemAddress(item, out var metadata, out _))
                        return null;
                    if (!metadata.StartsWith("Metadata/Items/Jewels/", StringComparison.Ordinal)) continue;
                    object?[] detail = [item, null, null, null];
                    if (describe.Invoke(null, detail) is not true || detail[1] is not string raw)
                        return null;
                    if (!Core.Process.TryRead<nint>(sockets + 0x30 + 8 * j, out var verify) || verify != item)
                        return null;
                    result[$"Gloves socket {j + 1}"] = raw;
                }
            }
            object?[] confirm = [row.InventoryPtr0, null, null, null];
            return trySlot.Invoke(null, confirm) is true && Equals(slot[1], confirm[1]) &&
                Equals(slot[2], confirm[2]) && Equals(slot[3], confirm[3]) ? result : null;
        }
        return null;
    }
}
