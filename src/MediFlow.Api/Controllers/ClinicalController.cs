using System.Security.Claims;
using MediFlow.Application.Clinical;
using MediFlow.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediFlow.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public sealed class ClinicalController(IClinicalService clinicalService) : ControllerBase
{
    [HttpGet("patients")]
    [Authorize(Policy = PermissionCodes.PatientsManage)]
    public async Task<ActionResult<IReadOnlyCollection<PatientSummary>>> ListPatients([FromQuery] string? search, CancellationToken cancellationToken)
    {
        return Ok(await clinicalService.ListPatientsAsync(search, cancellationToken));
    }

    [HttpPost("patients")]
    [Authorize(Policy = PermissionCodes.PatientsManage)]
    public async Task<ActionResult<PatientSummary>> CreatePatient(SavePatientRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await clinicalService.CreatePatientAsync(request, CurrentUserId(), cancellationToken);
            return Created($"/api/patients/{created.Id}", created);
        }
        catch (ArgumentException exception)
        {
            return ValidationError(exception.Message);
        }
    }

    [HttpGet("prescriptions")]
    [Authorize(Policy = PermissionCodes.PrescriptionsManage)]
    public async Task<ActionResult<IReadOnlyCollection<PrescriptionSummary>>> ListPrescriptions(CancellationToken cancellationToken)
    {
        return Ok(await clinicalService.ListPrescriptionsAsync(cancellationToken));
    }

    [HttpGet("prescriptions/{prescriptionId:guid}")]
    [Authorize(Policy = PermissionCodes.PrescriptionsManage)]
    public async Task<ActionResult<PrescriptionDetails>> GetPrescription(Guid prescriptionId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await clinicalService.GetPrescriptionAsync(prescriptionId, cancellationToken));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost("prescriptions")]
    [Authorize(Policy = PermissionCodes.PrescriptionsManage)]
    public async Task<ActionResult<PrescriptionDetails>> CreatePrescription(CreatePrescriptionRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await clinicalService.CreatePrescriptionAsync(request, CurrentUserId(), cancellationToken);
            return Created($"/api/prescriptions/{created.Prescription.Id}", created);
        }
        catch (ArgumentException exception)
        {
            return ValidationError(exception.Message);
        }
    }

    private Guid CurrentUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private BadRequestObjectResult ValidationError(string message) => BadRequest(new ValidationProblemDetails(
        new Dictionary<string, string[]> { ["request"] = [message] }));
}
