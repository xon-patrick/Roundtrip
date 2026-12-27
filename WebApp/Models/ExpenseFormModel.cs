using System.ComponentModel.DataAnnotations;
using WebApp.Database.Entities;

namespace WebApp.Models;

public class ExpenseFormModel
{
    public Guid Id { get; set; }

    /// <summary>For an existing expense the stored trip is used instead.</summary>
    public Guid TripId { get; set; }

    // Nullable, so that an unchosen payer gets the message below instead of a binding error.
    [Display(Name = "Plătit de")]
    [Required(ErrorMessage = "Alegeți cine a plătit.")]
    public Guid? PaidByUserId { get; set; }

    [Display(Name = "Descriere")]
    [Required(ErrorMessage = "Descrierea este obligatorie.")]
    [StringLength(255, ErrorMessage = "Descrierea poate avea cel mult 255 de caractere.")]
    public string Description { get; set; } = null!;

    [Display(Name = "Suma")]
    [Required(ErrorMessage = "Suma este obligatorie.")]
    [Range(typeof(decimal), "0.01", "9999999999.99", ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true, ErrorMessage = "Suma trebuie să fie între 0.01 și 9999999999.99.")]
    public decimal? Amount { get; set; }

    [Display(Name = "Data")]
    [DataType(DataType.Date)]
    [Required(ErrorMessage = "Data este obligatorie.")]
    public DateOnly? Date { get; set; }

    [Display(Name = "Mod de împărțire")]
    public SplitType SplitType { get; set; }

    public List<ExpenseParticipantInput> Participants { get; set; } = [];

    /// <summary>The members of the trip, filled in by the service for the payer list.</summary>
    public List<UserRecord> Payers { get; set; } = [];
}
