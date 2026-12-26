namespace UniversityTasksDbFirstApi.DTOs;

/// <summary>
/// Ciało żądania POST /api/submissions — dane nowego oddanego rozwiązania.
/// </summary>
/// <param name="AssignmentId">Identyfikator zadania, którego dotyczy rozwiązanie.</param>
/// <param name="StudentId">Identyfikator studenta oddającego rozwiązanie.</param>
/// <param name="RepositoryUrl">Adres repozytorium; musi zaczynać się od https://.</param>
public record CreateSubmissionDto(
    int AssignmentId,
    int StudentId,
    string RepositoryUrl);
