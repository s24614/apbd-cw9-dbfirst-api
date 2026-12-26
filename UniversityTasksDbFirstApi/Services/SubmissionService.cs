using System.Net;
using Microsoft.EntityFrameworkCore;
using UniversityTasksDbFirstApi.Data;
using UniversityTasksDbFirstApi.DTOs;
using UniversityTasksDbFirstApi.Models;

namespace UniversityTasksDbFirstApi.Services;

/// <summary>
/// Wynik operacji serwisu rozwiązań: kod statusu HTTP do zwrócenia,
/// opcjonalny komunikat błędu oraz opcjonalny DTO z wynikiem operacji.
/// </summary>
public sealed class SubmissionOperationResult
{
    public HttpStatusCode Code { get; init; }
    public string? Error { get; init; }
    public SubmissionDto? Submission { get; init; }

    public static SubmissionOperationResult Created(SubmissionDto dto)
        => new() { Code = HttpStatusCode.Created, Submission = dto };

    public static SubmissionOperationResult Ok(SubmissionDto dto)
        => new() { Code = HttpStatusCode.OK, Submission = dto };

    public static SubmissionOperationResult NoContent()
        => new() { Code = HttpStatusCode.NoContent };

    public static SubmissionOperationResult BadRequest(string error)
        => new() { Code = HttpStatusCode.BadRequest, Error = error };

    public static SubmissionOperationResult NotFound(string error)
        => new() { Code = HttpStatusCode.NotFound, Error = error };

    public static SubmissionOperationResult Conflict(string error)
        => new() { Code = HttpStatusCode.Conflict, Error = error };
}

/// <summary>
/// Logika biznesowa operacji na rozwiązaniach (submissions):
/// tworzenie z walidacją reguł, ocenianie (Change Tracker) i usuwanie.
/// </summary>
public class SubmissionService
{
    private readonly UniversityTasksDbContext _db;

    public SubmissionService(UniversityTasksDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Tworzy nowe oddane rozwiązanie po sprawdzeniu wszystkich reguł biznesowych:
    /// 1) repositoryUrl niepuste i zaczynające się od https://,
    /// 2) student istnieje, 3) student jest aktywny,
    /// 4) zadanie istnieje, 5) zadanie jest opublikowane,
    /// 6) student zapisany na kurs zadania (status Active lub Completed),
    /// 7) ten sam student nie oddaje tego samego zadania drugi raz.
    /// Jeżeli teraz jest po terminie (DueDate) status = Late, w przeciwnym razie Submitted.
    /// </summary>
    public async Task<SubmissionOperationResult> CreateAsync(
        CreateSubmissionDto request, CancellationToken ct = default)
    {
        // 1) Adres repozytorium: niepusty i zaczyna się od https://
        if (string.IsNullOrWhiteSpace(request.RepositoryUrl)
            || !request.RepositoryUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return SubmissionOperationResult.BadRequest(
                "repositoryUrl nie może być puste i musi zaczynać się od 'https://'.");
        }

        // 2) Student musi istnieć (AsNoTracking — czysto odczytowe zapytanie)
        var student = await _db.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.StudentId == request.StudentId, ct);
        if (student is null)
        {
            return SubmissionOperationResult.NotFound(
                $"Student o identyfikatorze {request.StudentId} nie istnieje.");
        }

        // 3) Student musi być aktywny
        if (!student.IsActive)
        {
            return SubmissionOperationResult.BadRequest(
                $"Student {student.IndexNumber} nie jest aktywny.");
        }

        // 4) Zadanie musi istnieć (Include Course — potrzebny kod kursu w odpowiedzi DTO)
        var assignment = await _db.Assignments.AsNoTracking()
            .Include(a => a.Course)
            .FirstOrDefaultAsync(a => a.AssignmentId == request.AssignmentId, ct);
        if (assignment is null)
        {
            return SubmissionOperationResult.NotFound(
                $"Zadanie o identyfikatorze {request.AssignmentId} nie istnieje.");
        }

        // 5) Zadanie musi być opublikowane
        if (!assignment.IsPublished)
        {
            return SubmissionOperationResult.BadRequest(
                $"Zadanie '{assignment.Title}' nie jest opublikowane.");
        }

        // 6) Student musi być zapisany na kurs, do którego należy zadanie,
        //    ze statusem Active albo Completed
        var isEnrolled = await _db.Enrollments.AsNoTracking()
            .AnyAsync(e => e.StudentId == request.StudentId
                && e.CourseId == assignment.CourseId
                && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed), ct);
        if (!isEnrolled)
        {
            return SubmissionOperationResult.BadRequest(
                $"Student {student.IndexNumber} nie jest zapisany na kurs '{assignment.Course.Code}', " +
                $"do którego należy zadanie '{assignment.Title}' (ze statusem Active lub Completed).");
        }

        // 7) Ten sam student nie może oddać tego samego zadania drugi raz
        var alreadySubmitted = await _db.Submissions.AsNoTracking()
            .AnyAsync(s => s.AssignmentId == request.AssignmentId && s.StudentId == request.StudentId, ct);
        if (alreadySubmitted)
        {
            return SubmissionOperationResult.Conflict(
                $"Student {student.IndexNumber} oddał już rozwiązanie zadania '{assignment.Title}'.");
        }

        // 8) Tworzenie encji: po terminie status Late, inaczej Submitted.
        //    IsOverdue() pochodzi z klasy częściowej Assignment.Partial.
        var now = DateTime.Now;
        var submission = new Submission
        {
            AssignmentId = request.AssignmentId,
            StudentId = request.StudentId,
            RepositoryUrl = request.RepositoryUrl,
            SubmittedAt = now,
            Status = assignment.IsOverdue(now) ? SubmissionStatus.Late : SubmissionStatus.Submitted
        };

        _db.Submissions.Add(submission);
        await _db.SaveChangesAsync(ct);

        return SubmissionOperationResult.Created(MapToDto(
            submission, student.IndexNumber, student.FullName,
            assignment.Title, assignment.Course.Code));
    }

    /// <summary>
    /// Ocenia oddane rozwiązanie. Pokazuje działanie Change Trackera:
    /// encję pobraną z kontekstu (jest śledzona), zmieniamy właściwości,
    /// a SaveChangesAsync() wysyła do bazy tylko zmienione kolumny (UPDATE).
    /// Reguły: rozwiązanie istnieje; 0 &lt;= score &lt;= MaxPoints zadania; status -> Graded.
    /// </summary>
    public async Task<SubmissionOperationResult> GradeAsync(
        int idSubmission, GradeSubmissionDto request, CancellationToken ct = default)
    {
        // Rozwiązanie musi istnieć; doładowujemy Studenta i Course przez
        // Include/ThenInclude, żeby zbudować DTO i zwalidować MaxPoints (2 dodatkowe joiny, bez N+1)
        var submission = await _db.Submissions
            .Include(s => s.Student)
            .Include(s => s.Assignment).ThenInclude(a => a.Course)
            .FirstOrDefaultAsync(s => s.SubmissionId == idSubmission, ct);
        if (submission is null)
        {
            return SubmissionOperationResult.NotFound(
                $"Rozwiązanie o identyfikatorze {idSubmission} nie istnieje.");
        }

        // Punkty muszą mieścić się w zakresie 0..MaxPoints zadania
        if (request.Score < 0 || request.Score > submission.Assignment.MaxPoints)
        {
            return SubmissionOperationResult.BadRequest(
                $"score musi mieścić się w zakresie 0..{submission.Assignment.MaxPoints} " +
                $"(maksymalna liczba punktów zadania).");
        }

        // Change Tracker: encja jest śledzona, więc EF samo wykryje zmiany właściwości
        // i wygeneruje UPDATE tylko dla kolumn Score, Feedback i Status.
        submission.Score = request.Score;
        submission.Feedback = request.Feedback;
        submission.Status = SubmissionStatus.Graded;

        await _db.SaveChangesAsync(ct);

        return SubmissionOperationResult.Ok(MapToDto(
            submission,
            submission.Student.IndexNumber,
            submission.Student.FullName,
            submission.Assignment.Title,
            submission.Assignment.Course.Code));
    }

    /// <summary>
    /// Usuwa oddane rozwiązanie tylko wtedy, gdy NIE jest ocenione.
    /// Rozwiązanie ze statusem Graded zwraca 400; po usunięciu 204.
    /// </summary>
    public async Task<SubmissionOperationResult> DeleteAsync(int idSubmission, CancellationToken ct = default)
    {
        // Rozwiązanie musi istnieć
        var submission = await _db.Submissions
            .FirstOrDefaultAsync(s => s.SubmissionId == idSubmission, ct);
        if (submission is null)
        {
            return SubmissionOperationResult.NotFound(
                $"Rozwiązanie o identyfikatorze {idSubmission} nie istnieje.");
        }

        // Ocenionego rozwiązania nie można usunąć
        if (submission.Status == SubmissionStatus.Graded)
        {
            return SubmissionOperationResult.BadRequest(
                $"Rozwiązanie {idSubmission} ma status '{SubmissionStatus.Graded}' i nie może zostać usunięte.");
        }

        _db.Submissions.Remove(submission);
        await _db.SaveChangesAsync(ct);

        return SubmissionOperationResult.NoContent();
    }

    /// <summary>Mapowanie encji <see cref="Submission"/> na DTO odpowiedzi API.</summary>
    private static SubmissionDto MapToDto(
        Submission submission,
        string studentIndexNumber,
        string studentFullName,
        string assignmentTitle,
        string courseCode)
    {
        return new SubmissionDto(
            submission.SubmissionId,
            submission.StudentId,
            studentIndexNumber,
            studentFullName,
            submission.AssignmentId,
            assignmentTitle,
            courseCode,
            submission.RepositoryUrl,
            submission.SubmittedAt,
            submission.Status,
            submission.Score,
            submission.Feedback);
    }
}
