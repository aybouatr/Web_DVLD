namespace DVLD.Data.Entities;

public class Driver
{
    public int Id { get; set; }
    public int PersonId { get; set; }
    public int CreatedByUserId { get; set; }
    public DateTime CreatedDate { get; set; }

    public Person Person { get; set; } = null!;
    public ICollection<License> Licenses { get; set; } = new List<License>();
}