using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityTasksDbFirstApi.Data;
using UniversityTasksDbFirstApi.DTOs;

namespace UniversityTasksDbFirstApi.Controllers;

/// <summary>
/// Endpointy odczytowe dotyczące studentów.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class StudentsController : ControllerBase
{
    private readonly UniversityTasksDbContext _db;

    public StudentsController(UniversityTasksDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// GET /api/students/{idStudent}/dashboard — dane studenta, zapisy na kursy
    /// i oddane rozwiązania. 404, gdy student nie istnieje.
    ///
    /// Unikanie N+1: wszystkie nawigacje doładowujemy Include/ThenInclude w JEDNYM
    /// zapytaniu grafu (EF rozdziela je na zapytania bazowe, ale niezależne od liczby
    /// wierszy), zamiast odpytywać bazę osobno dla każdego zapisu/rozwiązania.
    /// AsNoTracking(), bo dane są tylko do odczytu i nie wracają do Change Trackera.
    /// </summary>
    [HttpGet("{idStudent:int}/dashboard")]
    public async Task<ActionResult<StudentDashboardDto>> GetStudentDashboard(
        int idStudent, CancellationToken ct = default)
    {
        var student = await _db.Students.AsNoTracking()
            .Include(s => s.Enrollments).ThenInclude(e => e.Course)
            .Include(s => s.Submissions).ThenInclude(sub => sub.Assignment)
            .FirstOrDefaultAsync(s => s.StudentId == idStudent, ct);

        if (student is null)
        {
            return Problem(title: "Student not found.",
                detail: $"Student o identyfikatorze {idStudent} nie istnieje.",
                statusCode: StatusCodes.Status404NotFound);
        }

        // Ręczne mapowanie grafu encji na DTO.
        // FullName pochodzi z klasy częściowej ModelExtensions/Student.Partial.cs.
        var dashboard = new StudentDashboardDto
        {
            StudentId = student.StudentId,
            IndexNumber = student.IndexNumber,
            FullName = student.FullName,
            IsActive = student.IsActive,
            Enrollments = student.Enrollments
                .Select(e => new StudentEnrollmentDto(
                    e.EnrollmentId,
                    e.CourseId,
                    e.Course.Code,
                    e.Course.Name,
                    e.EnrolledAt,
                    e.Status))
                .OrderBy(e => e.CourseCode)
                .ToList(),
            Submissions = student.Submissions
                .Select(s => new StudentSubmissionDto(
                    s.SubmissionId,
                    s.AssignmentId,
                    s.Assignment.Title,
                    s.RepositoryUrl,
                    s.SubmittedAt,
                    s.Score,
                    s.Feedback,
                    s.Status))
                .OrderBy(s => s.SubmittedAt)
                .ToList()
        };

        return Ok(dashboard);
    }
}
