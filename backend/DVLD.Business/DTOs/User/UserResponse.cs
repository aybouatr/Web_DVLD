namespace DVLD.Business.DTOs;

public class UserResponse
{
    public int Id { get; init; }
    public int PersonId { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public PersonResponse Person { get; init; } = null!;
}
