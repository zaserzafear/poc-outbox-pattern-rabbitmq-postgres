using System.ComponentModel.DataAnnotations;

namespace Unjai.Contracts.Auth.v1;

public record LoginRequest(
    [Required(ErrorMessage = "Username is required")]
    string Username,
    [Required(ErrorMessage = "Password is required")]
    string Password);
