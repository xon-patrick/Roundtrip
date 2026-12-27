using System.ComponentModel.DataAnnotations;

namespace WebApp.Models;

public class TripFormModel
{
    public Guid Id { get; set; }

    [Display(Name = "Denumire")]
    [Required(ErrorMessage = "Denumirea este obligatorie.")]
    [StringLength(255, ErrorMessage = "Denumirea poate avea cel mult 255 de caractere.")]
    public string Name { get; set; } = null!;

    [Display(Name = "Destinație")]
    [Required(ErrorMessage = "Destinația este obligatorie.")]
    [StringLength(255, ErrorMessage = "Destinația poate avea cel mult 255 de caractere.")]
    public string Destination { get; set; } = null!;

    // Nullable, so that an empty field gets the message below instead of a binding error.
    [Display(Name = "Data de început")]
    [DataType(DataType.Date)]
    [Required(ErrorMessage = "Data de început este obligatorie.")]
    public DateOnly? StartDate { get; set; }

    [Display(Name = "Data de sfârșit")]
    [DataType(DataType.Date)]
    [Required(ErrorMessage = "Data de sfârșit este obligatorie.")]
    public DateOnly? EndDate { get; set; }

    [Display(Name = "Moneda")]
    [Required(ErrorMessage = "Moneda este obligatorie.")]
    public string Currency { get; set; } = Currencies.All[0];
}
