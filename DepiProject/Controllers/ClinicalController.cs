using System.Security.Claims;
using MediCare.Services.Clinical;
using MediCare.Services.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DepiProject.Controllers;

[ApiController, Authorize, Route("api/clinical")]
public sealed class ClinicalController(ClinicalService service) : ControllerBase
{
    private string Actor => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private async Task<IActionResult> Run<T>(Func<Task<T>> action)
    {
        try
        {
            return Ok(await action());
        }
        catch (ClinicalError error)
        {
            return StatusCode(error.Status, new { message = error.Message });
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 }
            )
        {
            return Conflict(
                new { message = "A concurrent clinical write already exists. Refresh and review." }
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { message = "Clinical resource changed. Refresh and review." });
        }
    }

    [HttpGet("visits/{reference:guid}"), Authorize(Roles = "Doctor")]
    public Task<IActionResult> Encounter(Guid reference, CancellationToken ct) =>
        Run(() => service.Encounter(reference, Actor, ct));

    [HttpGet("appointments/{appointmentId:int}/record"), Authorize(Roles = "Doctor")]
    public Task<IActionResult> DoctorRecord(int appointmentId, CancellationToken ct) =>
        Run(() => service.DoctorRecord(appointmentId, Actor, ct));

    [HttpPut("appointments/{appointmentId:int}/record"), Authorize(Roles = "Doctor")]
    public Task<IActionResult> SaveDraft(
        int appointmentId,
        MedicalRecordInput input,
        CancellationToken ct
    ) => Run(() => service.SaveDraft(appointmentId, Actor, input, ct));

    [HttpPost("appointments/{appointmentId:int}/record/finalize"), Authorize(Roles = "Doctor")]
    public Task<IActionResult> FinalizeRecord(
        int appointmentId,
        MedicalRecordTransitionInput input,
        CancellationToken ct
    ) => Run(() => service.FinalizeRecord(appointmentId, Actor, input.ExpectedVersion, ct));

    [HttpPost("appointments/{appointmentId:int}/record/release"), Authorize(Roles = "Doctor")]
    public Task<IActionResult> ReleaseRecord(
        int appointmentId,
        MedicalRecordTransitionInput input,
        CancellationToken ct
    ) => Run(() => service.ReleaseRecord(appointmentId, Actor, input.ExpectedVersion, ct));

    [HttpPost("appointments/{appointmentId:int}/record/amendments"), Authorize(Roles = "Doctor")]
    public Task<IActionResult> Amend(
        int appointmentId,
        MedicalRecordAmendmentInput input,
        CancellationToken ct
    ) => Run(() => service.Amend(appointmentId, Actor, input, ct));

    [HttpGet("patients/me/records"), Authorize(Roles = "Patient")]
    public Task<IActionResult> PatientHistory(CancellationToken ct) =>
        Run(() => service.PatientHistory(Actor, ct));

    [HttpGet("patients/me/records/{appointmentId:int}"), Authorize(Roles = "Patient")]
    public Task<IActionResult> PatientRecord(int appointmentId, CancellationToken ct) =>
        Run(() => service.PatientRecord(appointmentId, Actor, ct));

    [HttpGet("patients/{patientId:int}/history"), Authorize(Roles = "Doctor")]
    public Task<IActionResult> DoctorPatientHistory(int patientId, CancellationToken ct) =>
        Run(() => service.DoctorPatientHistory(patientId, Actor, ct));

    [HttpPost("appointments/{appointmentId:int}/documents"), Authorize(Roles = "Doctor")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 11 * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        int appointmentId,
        IFormFile? file,
        CancellationToken ct
    )
    {
        if (file is null)
            return BadRequest(new { message = "Choose a file to upload." });
        try
        {
            await using var stream = file.OpenReadStream();
            var result = await service.Upload(
                appointmentId,
                Actor,
                file.FileName,
                file.Length,
                stream,
                ct
            );
            return CreatedAtAction(nameof(Download), new { id = result.Id }, result);
        }
        catch (ClinicalError error)
        {
            return StatusCode(error.Status, new { message = error.Message });
        }
    }

    [
        HttpPost("appointments/{appointmentId:int}/documents/{id:guid}/release"),
        Authorize(Roles = "Doctor")
    ]
    public Task<IActionResult> ReleaseDocument(int appointmentId, Guid id, CancellationToken ct) =>
        Run(() => service.ReleaseDocument(appointmentId, id, Actor, ct));

    [
        HttpPost("appointments/{appointmentId:int}/documents/{id:guid}/withdraw"),
        Authorize(Roles = "Doctor")
    ]
    public Task<IActionResult> Withdraw(int appointmentId, Guid id, CancellationToken ct) =>
        Run(() => service.Withdraw(appointmentId, id, Actor, ct));

    [HttpGet("documents/{id:guid}/download"), Authorize(Roles = "Doctor,Patient")]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        try
        {
            var (content, contentType, fileName) = await service.Download(
                id,
                Actor,
                User.IsInRole("Patient"),
                ct
            );
            return File(content, contentType, fileName, enableRangeProcessing: true);
        }
        catch (ClinicalError error)
        {
            return StatusCode(error.Status, new { message = error.Message });
        }
        catch (FileNotFoundException)
        {
            return NotFound(new { message = "Clinical resource not found." });
        }
    }

    [HttpPut("appointments/{appointmentId:int}/prescription"), Authorize(Roles = "Doctor")]
    public Task<IActionResult> SavePrescription(
        int appointmentId,
        PrescriptionDraftInput input,
        CancellationToken ct
    ) => Run(() => service.SavePrescriptionDraft(appointmentId, Actor, input, ct));

    [
        HttpPost("appointments/{appointmentId:int}/prescription/finalize"),
        Authorize(Roles = "Doctor")
    ]
    public Task<IActionResult> FinalizePrescription(
        int appointmentId,
        PrescriptionTransitionInput input,
        CancellationToken ct
    ) => Run(() => service.FinalizePrescription(appointmentId, Actor, input, ct));

    [HttpPost("appointments/{appointmentId:int}/prescription/release"), Authorize(Roles = "Doctor")]
    public Task<IActionResult> ReleasePrescription(
        int appointmentId,
        PrescriptionTransitionInput input,
        CancellationToken ct
    ) => Run(() => service.ReleasePrescription(appointmentId, Actor, input, ct));

    [
        HttpPost("appointments/{appointmentId:int}/prescription/supersede"),
        Authorize(Roles = "Doctor")
    ]
    public Task<IActionResult> SupersedePrescription(
        int appointmentId,
        PrescriptionTransitionInput input,
        CancellationToken ct
    ) => Run(() => service.SupersedePrescription(appointmentId, Actor, input, ct));

    [HttpPost("appointments/{appointmentId:int}/prescription/void"), Authorize(Roles = "Doctor")]
    public Task<IActionResult> VoidPrescription(
        int appointmentId,
        PrescriptionTransitionInput input,
        CancellationToken ct
    ) => Run(() => service.VoidPrescription(appointmentId, Actor, input, ct));

    [HttpGet("patients/me/prescriptions"), Authorize(Roles = "Patient")]
    public Task<IActionResult> PatientPrescriptions(CancellationToken ct) =>
        Run(() => service.PatientPrescriptionHistory(Actor, ct));

    [HttpGet("prescriptions/{versionId:int}/print"), Authorize(Roles = "Doctor,Patient")]
    public Task<IActionResult> PrintablePrescription(int versionId, CancellationToken ct) =>
        Run(() => service.PrintablePrescription(versionId, Actor, User.IsInRole("Patient"), ct));
}
