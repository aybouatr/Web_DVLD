namespace DVLD.Data.Entities;


public class User
{
    public int Id { get; set; }

    public int PersonId { get; set; }

    public string UserName { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public bool IsActive { get; set; } = true;

    public Person Person { get; set; } = null!;

}