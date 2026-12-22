namespace DVLD.Data.Entities;

public class Test
{
    public int Id { get; set; }
    public int TestAppointmentId { get; set; }
    public bool Result { get; set; }
    public short? Score { get; set; }
    public string? Notes { get; set; }
    public int CreatedByUserId { get; set; }

    public TestAppointment TestAppointment { get; set; } = null!;
}