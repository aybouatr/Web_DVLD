using System.ComponentModel.DataAnnotations;

namespace DVLD.Business.DTOs;

public class ApplicationTypeRequest
{
    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required, Range(typeof(decimal), "0", "99999999.9999")]
    public decimal? Fees { get; set; }
}
