using System.Runtime.CompilerServices;
using GameHelper;
using GameHelper.RemoteEnums;
using GameHelper.RemoteObjects.Components;
using GameOffsets.Objects.Components;

namespace Poe2MCP;

internal static class SquireSkillStats
{
    private const int ReadBlockSize = 32;
    private const int MaximumStatEntries = 4000;

    [InlineArray(ReadBlockSize)]
    private struct StatBlock
    {
        private StatArrayStruct first;
    }

    internal static object[] Read(Actor actor)
    {
        return actor.ActiveSkills.Take(64).Select(pair =>
        {
            var (id, skill) = pair;
            var stats = ReadStats(skill.StatsPtr);
            int? Get(GameStats key) => stats.TryGetValue(key, out var value) && value >= 0 ? value : null;
            double? Hundredths(GameStats key) => Get(key) is int value ? value / 100d : null;

            return new
            {
                skillId = id,
                usable = actor.IsSkillUsable.Contains(id),
                status = stats.Count > 0 ? "reported" : "stats_unavailable",
                averageHit = Hundredths(GameStats.hundred_times_average_damage_per_hit),
                attacksPerSecond = Hundredths(GameStats.hundred_times_attacks_per_second),
                castsPerSecond = Hundredths(GameStats.hundred_times_casts_per_second),
                dps = Hundredths(GameStats.hundred_times_damage_per_second),
                cooldownSeconds = Get(GameStats.skill_cooldown_time_ms) is int cooldown ? cooldown / 1000d : (double?)null,
                mainHand = new
                {
                    min = Get(GameStats.main_hand_minimum_total_damage),
                    max = Get(GameStats.main_hand_maximum_total_damage)
                },
                offHand = new
                {
                    min = Get(GameStats.off_hand_minimum_total_damage),
                    max = Get(GameStats.off_hand_maximum_total_damage)
                }
            };
        }).ToArray();
    }

    private static Dictionary<GameStats, int> ReadStats(nint address)
    {
        var result = new Dictionary<GameStats, int>();
        if (address == 0 || !Core.Process.TryRead<StatsStructInternal>(address, out var source))
            return result;

        int size = Unsafe.SizeOf<StatArrayStruct>();
        nint start = source.Stats.First;
        long bytes = source.Stats.Last - start;
        if (start == 0 || bytes <= 0 || bytes % size != 0 || bytes / size > MaximumStatEntries)
            return result;
        int count = (int)(bytes / size);

        void Record(StatArrayStruct entry)
        {
            var key = (GameStats)entry.key;
            switch (key)
            {
                case GameStats.hundred_times_average_damage_per_hit:
                case GameStats.hundred_times_attacks_per_second:
                case GameStats.hundred_times_casts_per_second:
                case GameStats.hundred_times_damage_per_second:
                case GameStats.skill_cooldown_time_ms:
                case GameStats.main_hand_minimum_total_damage:
                case GameStats.main_hand_maximum_total_damage:
                case GameStats.off_hand_minimum_total_damage:
                case GameStats.off_hand_maximum_total_damage:
                    result[key] = entry.value;
                    break;
            }
        }

        for (int i = 0; i < count;)
        {
            nint position = start + i * size;
            if (count - i >= ReadBlockSize && Core.Process.TryRead<StatBlock>(position, out var block))
            {
                for (int j = 0; j < ReadBlockSize; j++) Record(block[j]);
                i += ReadBlockSize;
            }
            else
            {
                if (Core.Process.TryRead<StatArrayStruct>(position, out var entry)) Record(entry);
                i++;
            }
        }
        return result;
    }
}
