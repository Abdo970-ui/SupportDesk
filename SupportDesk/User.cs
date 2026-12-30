namespace SupportDesk;

public class User
{
    public int Id { get; set; }
    public required string Email { get; set; }
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "Customer";
}