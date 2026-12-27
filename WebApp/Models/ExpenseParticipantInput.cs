using System.ComponentModel.DataAnnotations;

namespace WebApp.Models;

/// <summary>One member of the trip on the expense form.</summary>
public class ExpenseParticipantInput
{
    public Guid UserId { get; set; }

    public string? Name { get; set; }

    public bool Selected { get; set; }

    /// <summary>An amount or a percentage, depending on the split type; unused for an equal split.</summary>
    [Display(Name = "Valoare")]
    public decimal? Value { get; set; }
}
