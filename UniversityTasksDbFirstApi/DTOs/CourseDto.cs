namespace UniversityTasksDbFirstApi.DTOs;

/// <summary>
/// Dane kursu z liczbą zadań — odpowiedź API.
/// Zamiast zwracać encję EF, kontroler zwraca ten typ (projekcja w zapytaniu LINQ).
/// </summary>
/// <param name="CourseId">Identyfikator kursu.</param>
/// <param name="Code">Kod kursu (np. APBD).</param>
/// <param name="Name">Nazwa kursu.</param>
/// <param name="Credits">Liczba punktów ECTS.</param>
/// <param name="IsActive">Czy kurs jest aktywny.</param>
/// <param name="AssignmentCount">Liczba zadań przypisanych do kursu.</param>
public record CourseDto(
    int CourseId,
    string Code,
    string Name,
    int Credits,
    bool IsActive,
    int AssignmentCount);
