namespace DVLD.Data.Entities;

public class ActivityLog
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public int? RecordId { get; set; }
    public DateTime OccurredAt { get; set; }
}
