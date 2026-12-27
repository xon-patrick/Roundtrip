using System.ComponentModel.DataAnnotations;

namespace WebApp.Models;

public class TripEventFormModel
{
    public Guid Id { get; set; }

    /// <summary>For an existing event the stored trip is used instead.</summary>
    public Guid TripId { get; set; }

    [Display(Name = "Titlu")]
    [Required(ErrorMessage = "Titlul este obligatoriu.")]
    [StringLength(255, ErrorMessage = "Titlul poate avea cel mult 255 de caractere.")]
    public string Title { get; set; } = null!;

    [Display(Name = "Loc")]
    [Required(ErrorMessage = "Locul este obligatoriu.")]
    [StringLength(255, ErrorMessage = "Locul poate avea cel mult 255 de caractere.")]
    public string Location { get; set; } = null!;

    // The local time at the destination. The format is the one a datetime-local input accepts.
    [Display(Name = "Data și ora")]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm}", ApplyFormatInEditMode = true)]
    [Required(ErrorMessage = "Data și ora sunt obligatorii.")]
    public DateTime? StartsAt { get; set; }

    [Display(Name = "Cost estimat")]
    [Range(typeof(decimal), "0", "9999999999.99", ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "Costul estimat trebuie să fie între 0 și 9999999999.99.")]
    public decimal? EstimatedCost { get; set; }
}
