namespace DVLD.Data.Entities;

public class TestType
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal? Fees { get; set; }
}