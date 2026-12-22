using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Business.Mappings;
using DVLD.Data.Entities;
using DVLD.Data.Repositories;

namespace DVLD.Business.Services;

public class DriverService(IDriverRepository repository, TimeProvider timeProvider) : IDriverService
{
    public async Task<List<DriverResponse>> GetAllAsync(
        string? nationalNo,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var drivers = await repository.GetAllAsync(
            string.IsNullOrWhiteSpace(nationalNo) ? null : nationalNo.Trim(),
            cancellationToken);
        await RecordActivityAsync("Drivers.List", null, actingUserId, cancellationToken);
        return drivers.Select(ToResponse).ToList();
    }

    public async Task<DriverResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var driver = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Driver {id} was not found.");
        await RecordActivityAsync("Drivers.View", id, actingUserId, cancellationToken);
        return ToResponse(driver);
    }

    private async Task RecordActivityAsync(
        string action,
        int? recordId,
        int actingUserId,
        CancellationToken cancellationToken)
    {
        repository.AddActivity(new ActivityLog
        {
            UserId = actingUserId,
            Action = action,
            RecordId = recordId,
            OccurredAt = timeProvider.GetUtcNow().UtcDateTime
        });
        await repository.SaveChangesAsync(cancellationToken);
    }

    private static DriverResponse ToResponse(Driver driver) =>
        new()
        {
            DriverId = driver.Id,
            PersonId = driver.PersonId,
            NationalNo = driver.Person.NationalNO,
            FullName = driver.Person.FullName(),
            DateOfBirth = DateOnly.FromDateTime(driver.Person.DateOfBirth),
            CreatedDate = new DateTimeOffset(DateTime.SpecifyKind(driver.CreatedDate, DateTimeKind.Utc)),
            CreatedByUserId = driver.CreatedByUserId,
            Licenses = driver.Licenses
                .OrderByDescending(license => license.IssueDate)
                .ThenBy(license => license.Id)
                .Select(license => LicenseMapping.ToResponse(license, driver.Person))
                .ToList()
        };
}
