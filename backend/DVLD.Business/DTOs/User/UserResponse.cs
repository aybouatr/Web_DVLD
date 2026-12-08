namespace DVLD.Business.DTOs;

public class UserResponse
{
    public int Id { get; init; }
    public int PersonId { get; init; }
    public string UserName { get; init; } = string.Empty;
    public PersonResponse Person { get; init; } = null!;

    public bool IsActive { get; init; }
}
