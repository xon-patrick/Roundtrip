using WebApp.Database.Entities;

namespace WebApp.Models;

/// <summary>The names of the split types as the user sees them.</summary>
public static class SplitTypeNames
{
    /// <summary>Every split type with its name, in the order they are offered.</summary>
    public static IEnumerable<(SplitType Type, string Name)> All =>
        Enum.GetValues<SplitType>().Select(type => (type, Get(type)));

    public static string Get(SplitType type) => type switch
    {
        SplitType.Equal => "Egal",
        SplitType.Exact => "Sume exacte",
        SplitType.Percentage => "Procente",
        _ => type.ToString()
    };
}
