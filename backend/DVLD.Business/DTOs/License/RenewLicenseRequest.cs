namespace DVLD.Business.DTOs;

/// <summary>Confirms the expired license was surrendered before renewal.</summary>
public sealed class RenewLicenseRequest
{
    public bool LicenseSurrendered { get; set; }
}
