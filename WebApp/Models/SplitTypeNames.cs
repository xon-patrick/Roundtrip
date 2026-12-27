using WebApp.Database.Entities;

namespace WebApp.Models;

/// <summary>The names of the split types as the user sees them.</summary>
public static class SplitTypeNames
{
    public static string Get(SplitType type) => type switch
    {
        SplitType.Equal => "Egal",
        SplitType.Exact => "Sume exacte",
        SplitType.Percentage => "Procente",
        _ => type.ToString()
    };
}
