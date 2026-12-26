namespace UniversityTasksDbFirstApi.DTOs;

/// <summary>
/// Ciało żądania PUT /api/submissions/{idSubmission}/grade — ocena rozwiązania.
/// Punkty muszą mieścić się w zakresie 0..MaxPoints zadania.
/// </summary>
/// <param name="Score">Liczba punktów przyznana studentowi.</param>
/// <param name="Feedback">Komentarz do oceny (opcjonalny).</param>
public record GradeSubmissionDto(
    int Score,
    string? Feedback);
