using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityTasksDbFirstApi.Data;
using UniversityTasksDbFirstApi.DTOs;
using UniversityTasksDbFirstApi.Models;

namespace UniversityTasksDbFirstApi.Controllers;

/// <summary>
/// Endpointy odczytowe dotyczące kursów i ich zadań.
/// Zapytania używają AsNoTracking() i projekcji do DTO (efektywne odczyty list).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class CoursesController : ControllerBase
{
    private readonly UniversityTasksDbContext _db;

    public CoursesController(UniversityTasksDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// GET /api/courses?activeOnly=true — lista kursów z liczbą zadań.
    /// AsNoTracking() + projekcja Select do CourseDto; liczba zadań liczona
    /// po stronie bazy (korelowane zapytanie COUNT), bez doładowywania kolekcji.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CourseDto>>> GetCourses(
        [FromQuery] bool activeOnly = false, CancellationToken ct = default)
    {
        // Filtr na encji (przed projekcja), azby EF mogl przetlumaczyc zapytanie na SQL
        IQueryable<Course> query = _db.Courses.AsNoTracking();
        if (activeOnly)
        {
            query = query.Where(c => c.IsActive);
        }

        // Sortowanie i projekcja do DTO; liczba zadan liczona po stronie bazy (korelowane zapytanie COUNT)
        var courses = await query
            .OrderBy(c => c.Code)
            .Select(c => new CourseDto(
                c.CourseId,
                c.Code,
                c.Name,
                c.Credits,
                c.IsActive,
                c.Assignments.Count))
            .ToListAsync(ct);
        return Ok(courses);
    }

    /// <summary>
    /// GET /api/courses/{idCourse}/assignments?publishedOnly=true — zadania kursu
    /// z liczbą oddanych rozwiązań. 404, gdy kurs nie istnieje.
    /// </summary>
    [HttpGet("{idCourse:int}/assignments")]
    public async Task<ActionResult<IEnumerable<AssignmentDto>>> GetCourseAssignments(
        int idCourse, [FromQuery] bool publishedOnly = false, CancellationToken ct = default)
    {
        // Lekkie sprawdzenie istnienia kursu (AnyAsync — zapytanie EXISTS)
        var courseExists = await _db.Courses.AsNoTracking()
            .AnyAsync(c => c.CourseId == idCourse, ct);
        if (!courseExists)
        {
            return Problem(title: "Course not found.",
                detail: $"Kurs o identyfikatorze {idCourse} nie istnieje.",
                statusCode: StatusCodes.Status404NotFound);
        }

        // Zapytanie na encji (filtr przed projekcja), azby EF mogl przetlumaczyc wszystko na SQL
        IQueryable<Assignment> query = _db.Assignments.AsNoTracking()
            .Where(a => a.CourseId == idCourse);

        // Filtr opcjonalny: tylko zadania opublikowane
        if (publishedOnly)
        {
            query = query.Where(a => a.IsPublished);
        }

        // Projekcja do DTO; liczba rozwiazan liczona po stronie bazy (korelowane zapytanie COUNT)
        var assignments = await query
            .OrderBy(a => a.AssignmentId)
            .Select(a => new AssignmentDto(
                a.AssignmentId,
                a.Title,
                a.DueDate,
                a.MaxPoints,
                a.IsPublished,
                a.Submissions.Count))
            .ToListAsync(ct);
        return Ok(assignments);
    }
}
