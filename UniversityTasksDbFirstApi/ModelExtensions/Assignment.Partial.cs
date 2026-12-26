namespace UniversityTasksDbFirstApi.Models;

/// <summary>
/// Klasa częściowa encji <see cref="Assignment"/> wygenerowanej przez scaffolding.
/// Własna logika znajduje się w tym osobnym pliku — pliku wygenerowanego Models/Assignment.cs nie edytujemy.
/// </summary>
public partial class Assignment
{
    /// <summary>
    /// Zwraca true, gdy termin oddania zadania (DueDate) jest wcześniejszy niż podany moment czasu.
    /// </summary>
    public bool IsOverdue(DateTime now)
    {
        return DueDate < now;
    }
}
