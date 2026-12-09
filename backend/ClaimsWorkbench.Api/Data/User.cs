namespace ClaimsWorkbench.Api.Data;

public class User
{
    public required string Id { get; set; }
    public required string Name { get; set; }
    public required string Email { get; set; }
    public required string Username { get; set; }
    public required string Password { get; set; }
    public string? Market { get; set; }
    public DateTime CreatedAt { get; set; }
}