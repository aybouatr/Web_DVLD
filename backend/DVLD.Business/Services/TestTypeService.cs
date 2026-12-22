using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Data.Entities;
using DVLD.Data.Repositories;

namespace DVLD.Business.Services;

public class TestTypeService : ITestTypeService
{
    private readonly ITestTypeRepository _repository;
    private readonly TimeProvider _timeProvider;

    public TestTypeService(ITestTypeRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<List<TestTypeResponse>> GetAllAsync(
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var testTypes = await _repository.GetAllAsync(cancellationToken);
        await RecordActivityAsync("TestTypes.List", null, actingUserId, cancellationToken);
        return await MapAllAsync(testTypes, cancellationToken);
    }

    public async Task<TestTypeResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var testType = await FindAsync(id, cancellationToken);
        await RecordActivityAsync("TestTypes.View", id, actingUserId, cancellationToken);
        var classFees = await _repository.GetClassFeesAsync(id, cancellationToken);
        return ToResponse(testType, classFees);
    }

    public async Task UpdateFeesAsync(
        int id,
        TestTypeRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var testType = await FindAsync(id, cancellationToken);
        if (id == 3)
        {
            throw new BusinessRuleException(
                "Practical test fees must be configured separately for each license class.");
        }

        if (id is not (1 or 2)
            || request.Fees < 0
            || request.Fees > 99999999.9999m
            || decimal.Round(request.Fees, 4) != request.Fees)
        {
            throw new BusinessRuleException("Only vision and theory test fees can be updated here.");
        }

        testType.Fees = request.Fees;
        await _repository.SaveChangesAndRecordActivityAsync(
            CreateActivity("TestTypes.UpdateFees", id, actingUserId),
            () => id,
            cancellationToken);
    }

    public async Task UpdateClassFeeAsync(
        int id,
        int licenseClassId,
        TestTypeClassFeeRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        _ = await FindAsync(id, cancellationToken);
        if (id != 3
            || request.Fees < 0
            || request.Fees > 99999999.9999m
            || decimal.Round(request.Fees, 4) != request.Fees)
        {
            throw new BusinessRuleException(
                "Class-specific fees are only valid for practical driving tests.");
        }

        if (!await _repository.LicenseClassExistsAsync(licenseClassId, cancellationToken))
        {
            throw new BusinessRuleException("The selected license class does not exist.");
        }

        var classFee = await _repository.GetClassFeeAsync(id, licenseClassId, cancellationToken);
        if (classFee is null)
        {
            classFee = new TestTypeClassFee
            {
                TestTypeId = id,
                LicenseClassId = licenseClassId,
                Fees = request.Fees
            };
            _repository.AddClassFee(classFee);
        }
        else
        {
            classFee.Fees = request.Fees;
        }

        await _repository.SaveChangesAndRecordActivityAsync(
            CreateActivity("TestTypes.UpdateClassFee", id, actingUserId),
            () => id,
            cancellationToken);
    }

    private async Task<List<TestTypeResponse>> MapAllAsync(
        List<TestType> testTypes,
        CancellationToken cancellationToken)
    {
        var responses = new List<TestTypeResponse>(testTypes.Count);
        foreach (var testType in testTypes)
        {
            var fees = await _repository.GetClassFeesAsync(testType.Id, cancellationToken);
            responses.Add(ToResponse(testType, fees));
        }

        return responses;
    }

    private async Task<TestType> FindAsync(int id, CancellationToken cancellationToken) =>
        await _repository.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException($"Test type {id} was not found.");

    private async Task RecordActivityAsync(
        string action,
        int? recordId,
        int actingUserId,
        CancellationToken cancellationToken)
    {
        _repository.AddActivity(CreateActivity(action, recordId, actingUserId));
        await _repository.SaveChangesAsync(cancellationToken);
    }

    private ActivityLog CreateActivity(string action, int? recordId, int actingUserId) => new()
    {
        UserId = actingUserId,
        Action = action,
        RecordId = recordId,
        OccurredAt = _timeProvider.GetUtcNow().UtcDateTime
    };

    private static TestTypeResponse ToResponse(
        TestType testType,
        List<TestTypeClassFee> classFees) => new()
    {
        Id = testType.Id,
        Title = testType.Title,
        Description = testType.Description,
        Fees = testType.Id == 3 ? null : testType.Fees,
        ClassFees = classFees.Select(fee => new TestTypeClassFeeResponse
        {
            LicenseClassId = fee.LicenseClassId,
            Fees = fee.Fees
        }).ToList()
    };
}
