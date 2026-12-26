namespace UniversityTasksDbFirstApi.DTOs;

/// <summary>
/// Dane zadania z liczbą oddanych rozwiązań — odpowiedź API.
/// </summary>
/// <param name="AssignmentId">Identyfikator zadania.</param>
/// <param name="Title">Tytuł zadania.</param>
/// <param name="DueDate">Termin oddania.</param>
/// <param name="MaxPoints">Maksymalna liczba punktów.</param>
/// <param name="IsPublished">Czy zadanie jest opublikowane.</param>
/// <param name="SubmissionCount">Liczba oddanych rozwiązań.</param>
public record AssignmentDto(
    int AssignmentId,
    string Title,
    DateTime DueDate,
    int MaxPoints,
    bool IsPublished,
    int SubmissionCount);
