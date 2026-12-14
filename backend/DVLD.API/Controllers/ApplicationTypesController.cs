using DVLD.Business.DTOs;
using DVLD.Business.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DVLD.API.Controllers;

[ApiController]
[Route("api/application-types")]
public class ApplicationTypesController : ControllerBase
{
    private readonly IApplicationService _applicationService;

    public ApplicationTypesController(IApplicationService applicationService)
    {
        _applicationService = applicationService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<ApplicationTypeResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ApplicationTypeResponse>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await _applicationService.GetTypesAsync(cancellationToken));
    }

    [HttpGet("{id:int:min(1)}")]
    [ProducesResponseType(typeof(ApplicationTypeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApplicationTypeResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _applicationService.GetTypeByIdAsync(id, cancellationToken));
    }
}
