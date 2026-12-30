using GameHelper.RemoteEnums;
using GameHelper.RemoteObjects.Components;
using GameHelper.RemoteObjects.States.InGameStateObjects;
using System.Text.Json;

namespace Poe2MCP;

internal static class LiveDetails
{
    private static readonly HashSet<string> Fields = new(
        "strength dexterity intelligence armour evasion_rating accuracy_rating spirit base_spirit maximum_life maximum_mana maximum_energy_shield block_chance_percentage chance_to_block_attack_damage_percentage spell_critical_strike_chance main_hand_critical_strike_chance".Split(' '));

    internal static Dictionary<string,int> SelectStats(Dictionary<GameStats,int> source)
    {
        var result = new Dictionary<string,int>();
        foreach (var (stat,value) in source)
        {
            var key = stat.ToString();
            if (Fields.Contains(key) || key.EndsWith("_damage_resistance_percentage",StringComparison.Ordinal))
                result[key] = value;
        }
        return result;
    }

    public static void Write(Entity entity, string folder, long captured)
    {
        var result = new Dictionary<string,object> { ["captured"] = captured };
        var missing = new List<string>();
        void Read(string name, Func<object?> fn)
        {
            try
            {
                if (fn() is object value) result[name] = value;
                else missing.Add(name);
            }
            catch (Exception e) { missing.Add(name + " " + e.GetType().Name); }
        }
        Read("skills", () => entity.TryGetComponent<Actor>(out var a,false) && a != null ?
            new { active = a.ActiveSkills.Keys.Order().Take(256).ToArray(),
                usable = a.IsSkillUsable.Order().Take(256).ToArray() } : null);
        Read("buffs", () => entity.TryGetComponent<Buffs>(out var b,false) && b != null ?
            new { effects = b.StatusEffects.Keys.Order().Take(256).ToArray(),
                  flaskActive = b.FlaskActive } : null);
        Read("stats", () => entity.TryGetComponent<Stats>(out var s,false) && s != null ?
            new { weaponIndex = s.CurrentWeaponIndex, shifted = s.IsInShapeshiftedForm,
                  items = SelectStats(s.StatsChangedByItems),
                  buffsAndActions = SelectStats(s.StatsChangedByBuffAndActions) } : null);
        result["missing"] = missing;
        var path = Path.Combine(folder, "details.json");
        File.WriteAllBytes(path + ".tmp", JsonSerializer.SerializeToUtf8Bytes(result));
        File.Move(path + ".tmp", path, true);
    }
}
