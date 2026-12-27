using System.ComponentModel.DataAnnotations;

namespace WebApp.Models;

public class UserFormModel
{
    public Guid Id { get; set; }

    [Display(Name = "Prenume")]
    [Required(ErrorMessage = "Prenumele este obligatoriu.")]
    [StringLength(255, ErrorMessage = "Prenumele poate avea cel mult 255 de caractere.")]
    public string FirstName { get; set; } = null!;

    [Display(Name = "Nume")]
    [Required(ErrorMessage = "Numele este obligatoriu.")]
    [StringLength(255, ErrorMessage = "Numele poate avea cel mult 255 de caractere.")]
    public string LastName { get; set; } = null!;

    [Display(Name = "Email")]
    [Required(ErrorMessage = "Emailul este obligatoriu.")]
    [StringLength(255, ErrorMessage = "Emailul poate avea cel mult 255 de caractere.")]
    [EmailAddress(ErrorMessage = "Adresa de email nu este validă.")]
    public string Email { get; set; } = null!;
}
