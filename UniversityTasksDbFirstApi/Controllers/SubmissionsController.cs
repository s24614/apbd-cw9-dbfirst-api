using Microsoft.AspNetCore.Mvc;
using UniversityTasksDbFirstApi.DTOs;
using UniversityTasksDbFirstApi.Services;

namespace UniversityTasksDbFirstApi.Controllers;

/// <summary>
/// Endpointy z modyfikacjami danych: tworzenie, ocenianie i usuwanie rozwiązań.
/// Logika biznesowa znajduje się w <see cref="SubmissionService"/>;
/// kontroler odpowiada za mapowanie wyników na statusy HTTP i odpowiedzi DTO.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SubmissionsController : ControllerBase
{
    private readonly SubmissionService _submissions;

    public SubmissionsController(SubmissionService submissions)
    {
        _submissions = submissions;
    }

    /// <summary>
    /// POST /api/submissions — tworzy nowe oddane rozwiązanie po sprawdzeniu reguł biznesowych.
    /// Statusy: 201 Created (sukces), 400 (reguła: URL, nieaktywny student, nieopublikowane
    /// zadanie, brak zapisu), 404 (brak studenta/zadania), 409 (duplikat).
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateSubmissionDto request, CancellationToken ct = default)
    {
        var result = await _submissions.CreateAsync(request, ct);
        return CreateResponse(result);
    }

    /// <summary>
    /// PUT /api/submissions/{idSubmission}/grade — ocena rozwiązania.
    /// Change Tracker: serwis pobiera encję, zmienia właściwości (Score, Feedback, Status)
    /// i wywołuje SaveChangesAsync(). Statusy: 200 (sukces), 400 (zakres punktów), 404 (brak rozwiązania).
    /// </summary>
    [HttpPut("{idSubmission:int}/grade")]
    public async Task<IActionResult> Grade(
        int idSubmission, [FromBody] GradeSubmissionDto request, CancellationToken ct = default)
    {
        var result = await _submissions.GradeAsync(idSubmission, request, ct);
        return CreateResponse(result);
    }

    /// <summary>
    /// DELETE /api/submissions/{idSubmission} — usuwa rozwiązanie tylko wtedy, gdy nie jest ocenione.
    /// Statusy: 204 No Content (sukces), 400 (rozwiązanie ocenione), 404 (brak rozwiązania).
    /// </summary>
    [HttpDelete("{idSubmission:int}")]
    public async Task<IActionResult> Delete(int idSubmission, CancellationToken ct = default)
    {
        var result = await _submissions.DeleteAsync(idSubmission, ct);
        return CreateResponse(result);
    }

    /// <summary>
    /// Mapuje wynik serwisu na odpowiedź HTTP:
    /// 204 -> NoContent, 201 -> Created (Location do zasobu), 200 -> Ok(dto),
    /// 400/404/409 -> ProblemDetails z komunikatem błędu.
    /// </summary>
    private IActionResult CreateResponse(SubmissionOperationResult result)
    {
        switch (result.Code)
        {
            case System.Net.HttpStatusCode.NoContent:
                return NoContent();
            case System.Net.HttpStatusCode.Created:
                return Created(
                    $"/api/submissions/{result.Submission!.SubmissionId}", result.Submission);
            case System.Net.HttpStatusCode.OK:
                return Ok(result.Submission);
            default:
                return Problem(
                    title: $"Operation failed with status {(int)result.Code}.",
                    detail: result.Error,
                    statusCode: (int)result.Code);
        }
    }
}
