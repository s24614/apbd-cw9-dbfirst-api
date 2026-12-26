namespace UniversityTasksDbFirstApi.Models;

/// <summary>
/// Stałe wartości statusów zapisu na kurs (kolumna Enrollments.Status).
/// Wartości są zgodne z ograniczeniem CHECK w bazie danych.
/// </summary>
public static class EnrollmentStatus
{
    public const string Active = "Active";
    public const string Completed = "Completed";
}

/// <summary>
/// Stałe wartości statusów oddanych rozwiązań (kolumna Submissions.Status).
/// Wartości są zgodne z ograniczeniem CHECK w bazie danych.
/// </summary>
public static class SubmissionStatus
{
    public const string Submitted = "Submitted";
    public const string Late = "Late";
    public const string Graded = "Graded";
}
