namespace UniversityTasksDbFirstApi.DTOs;

/// <summary>
/// Dane oddanego rozwiązania wraz ze studentem i zadaniem — odpowiedź API
/// (tworzenie, ocenianie). Zamiast wystawiać encję EF, kontroler zwraca ten typ.
/// </summary>
/// <param name="SubmissionId">Identyfikator rozwiązania.</param>
/// <param name="StudentId">Identyfikator studenta.</param>
/// <param name="StudentIndexNumber">Numer indeksu studenta.</param>
/// <param name="StudentFullName">Pełne imię i nazwisko studenta.</param>
/// <param name="AssignmentId">Identyfikator zadania.</param>
/// <param name="AssignmentTitle">Tytuł zadania.</param>
/// <param name="CourseCode">Kod kursu, do którego należy zadanie.</param>
/// <param name="RepositoryUrl">Adres repozytorium z rozwiązaniem.</param>
/// <param name="SubmittedAt">Data i godzina oddania.</param>
/// <param name="Status">Status: Submitted, Late lub Graded.</param>
/// <param name="Score">Odniesiona liczba punktów (null, gdy nieocenione).</param>
/// <param name="Feedback">Komentarz oceniającego (null, gdy brak).</param>
public record SubmissionDto(
    int SubmissionId,
    int StudentId,
    string StudentIndexNumber,
    string StudentFullName,
    int AssignmentId,
    string AssignmentTitle,
    string CourseCode,
    string RepositoryUrl,
    DateTime SubmittedAt,
    string Status,
    int? Score,
    string? Feedback);
