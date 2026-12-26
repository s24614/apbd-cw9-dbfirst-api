namespace UniversityTasksDbFirstApi.DTOs;

/// <summary>
/// Panel (dashboard) studenta: dane studenta, zapisy na kursy i oddane rozwiązania — odpowiedź API.
/// </summary>
public class StudentDashboardDto
{
    /// <summary>Identyfikator studenta.</summary>
    public int StudentId { get; init; }

    /// <summary>Numer indeksu.</summary>
    public string IndexNumber { get; init; } = null!;

    /// <summary>Pełne imię i nazwisko (z klasy częściowej Student.Partial).</summary>
    public string FullName { get; init; } = null!;

    /// <summary>Status aktywności studenta.</summary>
    public bool IsActive { get; init; }

    /// <summary>Zapisy studenta na kursy (razem z danymi kursu).</summary>
    public List<StudentEnrollmentDto> Enrollments { get; init; } = [];

    /// <summary>Oddane przez studenta rozwiązania (razem z danymi zadania).</summary>
    public List<StudentSubmissionDto> Submissions { get; init; } = [];
}

/// <summary>Zapis studenta na kurs — element kolekcji dashboardu.</summary>
public record StudentEnrollmentDto(
    int EnrollmentId,
    int CourseId,
    string CourseCode,
    string CourseName,
    DateOnly EnrolledAt,
    string Status);

/// <summary>Oddane rozwiązanie studenta — element kolekcji dashboardu.</summary>
public record StudentSubmissionDto(
    int SubmissionId,
    int AssignmentId,
    string AssignmentTitle,
    string RepositoryUrl,
    DateTime SubmittedAt,
    int? Score,
    string? Feedback,
    string Status);
