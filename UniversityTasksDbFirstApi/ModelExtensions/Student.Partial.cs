namespace UniversityTasksDbFirstApi.Models;

/// <summary>
/// Klasa częściowa encji <see cref="Student"/> wygenerowanej przez scaffolding.
/// Własna logika znajduje się w tym osobnym pliku — pliku wygenerowanego Models/Student.cs nie edytujemy,
/// dzięki czemu można bezpiecznie uruchomić scaffolding ponownie (z flagą --force).
/// </summary>
public partial class Student
{
    /// <summary>Pełne imię i nazwisko studenta (imię + nazwisko).</summary>
    public string FullName => $"{FirstName} {LastName}";

    /// <summary>
    /// Zwraca true, gdy adres e-mail studenta kończy się domena @students.example.edu
    /// (adres akademicki). Porównanie bez rozróżniania wielkości liter.
    /// </summary>
    public bool HasAcademicEmail()
    {
        return Email.EndsWith("@students.example.edu", StringComparison.OrdinalIgnoreCase);
    }
}
