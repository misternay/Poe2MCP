namespace Poe2Market;

internal static class ItemPrice
{
    private const int MaxItemLength = 32000;
    public static async Task<object> Price(string? text, string league, Market? rates, CancellationToken cancel)
    {
        var item = text == null || text.Length > MaxItemLength ? null : Request.Parse(text);
        if (item == null || item.Rarity is not ("Rare" or "Unique" or "Magic" or "Normal"))
            return new { status = "invalid_item", message = "Paste the full English equipment text from Ctrl+C." };
        if (league.Length == 0 || league.Length > 100)
            return new { status = "missing_league", message = "Provide the exact league name shown on the Trade site." };
        string baseType = item.Base.Length > 0 ? item.Base : item.Rarity == "Normal" ? item.Name : "";
        if (baseType.Length == 0)
            return new { status = "unknown_base", message = "Poe2Market could not identify the base type." };

        var skipped = new List<string>();
        var mods = Trade.Match(item, skipped);
        Trade.SelectDefaultMods(item, mods);
        if (item.Rarity is "Rare" or "Magic" && !mods.Any(m => m.Selected))
            return new { status = "no_comparable_mods", message = "No supported modifiers were selected. Check the item manually on Trade." };

        var comparison = await Compare(item, league, baseType, mods, Trade.DefaultStatus, rates, cancel);
        return new
        {
            status = comparison.Matched.ComparableCount == 0 ? "no_exact_matches" :
                skipped.Count > 0 || item.Rarity == "Unique" && !mods.Any(m => m.Selected) || item.Rarity == "Normal" ? "partial_comparison" : "ok",
            item = item.Name, rarity = item.Rarity, base_type = baseType, league,
            listing_type = "Instant Buyout", corrupted = item.Corrupted, minimum_sockets = item.AugmentSockets,
            matched = Describe(comparison.Matched), reference = comparison.Reference is { } reference ? Describe(reference) : null,
            reference_label = comparison.ReferenceLabel, reference_warning = comparison.ReferenceWarning,
            selected_mods = mods.Where(m => m.Selected).Select(m => new
            {
                m.Label, m.Id, m.Alternatives, min = m.UsesMaximum ? (double?)null : m.Minimum,
                max = m.UsesMaximum || m.ExactLevel && m.Minimum > 0 ? m.Minimum : (double?)null
            }),
            unselected_mods = mods.Where(m => !m.Selected).Select(m => m.Label),
            unsupported_lines = skipped,
            note = "Prices summarize low asking prices in the returned sample. Reference searches can relax rolls. Rune values and some modifiers may differ."
        };
    }

    private static object Describe(PriceResult price) => new
    {
        summary = price.Suggestion.Replace("Suggested   ", "Low ask median   "),
        price.Detail, price.ComparableCount, price.Link, price.Examples
    };

    internal static Task<PriceComparison> Compare(Request item, string league, string baseType,
        List<ModFilter> mods, string status, Market? rates, CancellationToken cancel)
    {
        bool compareUnique = item.Rarity == "Unique" && mods.Any(mod => mod.Selected);
        return Pricing.Compare(league, Trade.Payload(item, league, baseType, mods, status),
            compareUnique ? Trade.NearbyRollPayload(item, baseType, mods, status) : null,
            compareUnique ? Trade.PartialRollPayload(item, baseType, mods, status) : null, rates, cancel);
    }

}
