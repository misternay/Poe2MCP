using System.Numerics;
using GameHelper;
using GameHelper.RemoteEnums;
using GameHelper.RemoteObjects.Components;
using GameOffsets.Objects.Components;
using GameHelper.Plugin;
using ImGuiNET;
using ItemSkillSocketCheck;
using System.Text.Json;

namespace Poe2MCP;

public sealed class ExportSettings : IPSettings { }

public sealed class Poe2MCPCore : PCore<ExportSettings>
{
    private readonly HoverTooltipReader reader = new();
    private string DataDir => Path.Combine(DllDirectory, "data");
    private string snapshot = "";
    private long next;
    private string status = "";
    private string characterStatus = "";
    private VitalStruct health, mana, shield;
    private int? levelShown;
    private int areaShown;
    private static readonly Vector4 Mint = new(0.36f,0.88f,0.71f,1);
    private static readonly Vector4 Gold = new(0.98f,0.76f,0.41f,1);
    private long lastExport;
    private Loadout loadout = new();

    public override void OnEnable(bool isGameOpened)
    {
        Directory.CreateDirectory(DataDir);
        snapshot = Path.Combine(DataDir, "hover.json");
        OnDisable();
    }

    public override void OnDisable()
    {
        reader.ClearCache();
        loadout = new();
        next = 0;
        lastExport = 0;
        status = "";
        characterStatus = "";
        if (snapshot.Length == 0) return;
        try { File.Delete(Path.Combine(DataDir, "loadout.json")); File.Delete(Path.Combine(DataDir, "details.json")); File.Delete(snapshot); File.Delete(Path.Combine(DataDir, "character.json")); }
        catch (Exception e) { status = e.Message; }
    }

    public override void SaveSettings() { }
    private static void Meter(string label, VitalStruct pool, Vector4 color)
    {
        if(pool.Total<=0) return;
        ImGui.PushStyleColor(ImGuiCol.PlotHistogram,color);
        ImGui.ProgressBar(Math.Clamp((float)pool.Current/pool.Total,0f,1f),
            new Vector2(-1,ImGui.GetFrameHeight()),$"{label}    {pool.Current:N0} / {pool.Total:N0}");
        ImGui.PopStyleColor();
    }

    public override void DrawSettings()
    {
        long now=Environment.TickCount64;
        bool live=lastExport!=0 && now-lastExport<=5000;
        bool gear=live && loadout.LastRead!=0 && now-loadout.LastRead<=5000;
        ImGui.TextColored(live?Mint:Gold,live ? $"LIVE    Lv {levelShown}    /    Area {areaShown}" : "OFFLINE    Enter an area");
        if(live)
        {
            Meter("Life",health,new Vector4(.65f,.18f,.23f,1));
            Meter("Mana",mana,new Vector4(.16f,.36f,.66f,1));
            Meter("Energy Shield",shield,new Vector4(.12f,.46f,.51f,1));
        }
        else if(characterStatus.Length>0) ImGui.TextWrapped(characterStatus);
        ImGui.Spacing();
        ImGui.Separator();
        if(gear)
        {
            ImGui.TextColored(loadout.Count==5?Mint:Gold,$"Equipment    {loadout.Count}/5 readers");
            loadout.Companion.Settings();
        }
        else if(live) ImGui.TextWrapped(loadout.Status);
        if(ImGui.CollapsingHeader("Diagnostics"))
        {
            if(live) ImGui.TextUnformatted(characterStatus);
            ImGui.TextWrapped(loadout.Status);
            if(status.Length>0) ImGui.TextUnformatted(status);
        }
    }

    private static object Pool(VitalStruct v) => new { v.Current, v.Total, v.Unreserved };

    private void ExportCharacter()
    {
        if (Core.States.GameCurrentState != GameStateTypes.InGameState) return;
        var area = Core.States.InGameStateObject.CurrentAreaInstance;
        var entity = area.Player;
        if (entity == null || !entity.TryGetComponent<Life>(out var life, false) || life == null) return;
        int? level = entity.TryGetComponent<Player>(out var player, false) ? player?.Level : null;
        var data = new {
            captured = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), level, xp = player?.Xp,
            areaLevel = area.CurrentAreaLevel, health = Pool(life.Health),
            mana = Pool(life.Mana), energyShield = Pool(life.EnergyShield)
        };
        var path = Path.Combine(DataDir, "character.json");
        File.WriteAllBytes(path + ".tmp", JsonSerializer.SerializeToUtf8Bytes(data));
        File.Move(path + ".tmp", path, true);
        health=life.Health; mana=life.Mana; shield=life.EnergyShield;
        levelShown=level; areaShown=area.CurrentAreaLevel;
        lastExport = Environment.TickCount64;
        LiveDetails.Write(entity, DataDir, data.captured);
        loadout.Update(DataDir, entity.Id, player?.Name, level, data.captured);
        characterStatus = $"Character updated {DateTime.Now:T}";
    }

    public override void DrawUI()
    {
        long now = Environment.TickCount64;
        if (now < next || snapshot.Length == 0) return;
        next = now + 500;
        try { ExportCharacter(); }
        catch (Exception e) { lastExport = 0; characterStatus = "Character export failed: " + e.Message; }
        try
        {
            loadout.Capture();
            if (!Core.Process.Foreground || !reader.TryReadHovered(true, false, out var item)
                || item == null || item.Skills.Count == 0) return;
            var data = new {
                captured = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                item.ItemLevel, item.RequiredLevel,
                Skills = item.Skills.Select(s => new {
                    s.SkillName, s.SkillLevel, s.SupportSockets,
                    UsedSupportSockets = s.IsLiveVerified ? (int?)s.UsedSupportSockets : null,
                    source = s.IsLiveVerified ? "verified" :
                        s.IsEstimatedByItemLevel ? "item_level_estimate" : "skill_level_estimate"
                })
            };
            File.WriteAllBytes(snapshot + ".tmp", JsonSerializer.SerializeToUtf8Bytes(data));
            File.Move(snapshot + ".tmp", snapshot, true);
            status = $"Grants Skill {DateTime.Now:T} ({item.Skills.Count} skills)";
        }
        catch (Exception e) { status = e.Message; next = now + 3000; }
    }
}




