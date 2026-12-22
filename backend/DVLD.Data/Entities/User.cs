namespace DVLD.Data.Entities;
public class User
{
    public int Id { get; set; }

    public int PersonId { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string Role { get; set; } = "Employee";

    public bool IsActive { get; set; } = true;

    public Person Person { get; set; } = null!;
}
