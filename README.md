# Ćwiczenie 9 — REST API z EF Core Database First

Kompletne rozwiązanie zadania praktycznego: **ASP.NET Core Web API (kontrolery) + EF Core Database First**
na istniejącej bazie SQL Server `ApbdLecture9DbFirstTask`. **Bez migracji EF** — punktem startu jest schemat bazy,
a model C# jest generowany scaffoldingiem (w tym rozwiązaniu scaffolding został **realnie wykonany** — patrz niżej).

- Projekt: `UniversityTasksDbFirstApi` (szablon `dotnet new webapi --use-controllers`)
- Docelowa ramka: **.NET 10** (`net10.0`, SDK 10.0.403), **EF Core 10.0.16** (`Microsoft.EntityFrameworkCore.SqlServer` + `Microsoft.EntityFrameworkCore.Design`)
- Baza: SQL Server 2022 w Dockerze, port hosta **14333** (mapowanie `14333:1433`)

---

## 1. Uruchomienie bazy danych

```powershell
# 1) Uruchom kontener SQL Server (kontener: apbd_lecture9_db_first)
docker run -d --name apbd_lecture9_db_first `
  -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD=YourStrongPassword123! `
  -p 14333:1433 mcr.microsoft.com/mssql/server:2022-latest

# 2) Poczekaj, az SQL Server zacznie przyjmowac polaczenia (np. do momentu, gdy dziala):
docker exec apbd_lecture9_db_first /opt/mssql-tools18/bin/sqlcmd `
  -S localhost -U sa -P "YourStrongPassword123!" -C -Q "SELECT 1"

# 3) Skopiuj i wykonaj skrypt tworzacym baze ApbdLecture9DbFirstTask (5 tabel + dane)
docker cp zadanie_1_db_first_university_tasks_setup.sql apbd_lecture9_db_first:/tmp/setup.sql
docker exec apbd_lecture9_db_first /opt/mssql-tools18/bin/sqlcmd `
  -S localhost -U sa -P "YourStrongPassword123!" -C -i /tmp/setup.sql
```

> Przydatne: zatrzymanie i usuniecie kontenera
> `docker stop apbd_lecture9_db_first; docker rm apbd_lecture9_db_first`
>
> Ponowne uruchomienie skryptu setup **resetuje baze do stanu poczatkowego**
> (skrypt najpierw usuwa istniejaca baze).

### Connection string (`appsettings.json`)

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost,14333;Database=ApbdLecture9DbFirstTask;User Id=sa;Password=YourStrongPassword123!;TrustServerCertificate=True"
}
```

## 2. Scaffolding (Database First)

**Scaffolding byl wykonany realnie** — przeciwko uruchomionej bazie w Dockerze. Dokladna komenda:

```powershell
dotnet ef dbcontext scaffold `
  "Server=localhost,14333;Database=ApbdLecture9DbFirstTask;User Id=sa;Password=YourStrongPassword123!;TrustServerCertificate=True" `
  Microsoft.EntityFrameworkCore.SqlServer `
  --context UniversityTasksDbContext `
  --context-dir Data `
  --output-dir Models `
  --no-onconfiguring
```

(narzędzie: `dotnet tool install --global dotnet-ef --version 10.0.16`)

Wygenerowane pliki (kod generowany — **nie edytujemy** ich ręcznie):

| Plik | Zawartość |
|---|---|
| `Data/UniversityTasksDbContext.cs` | kontekst: 5 `DbSet`-ów + `OnModelCreating` z mapowaniem indeksów, ograniczeń długości, wartości domyślnych i FK (nazwy ograniczeń 1:1 ze skryptem SQL) |
| `Models/Student.cs` | encja `Students` (w tym `DateOnly EnrollmentDate`) |
| `Models/Course.cs` | encja `Courses` |
| `Models/Enrollment.cs` | encja `Enrollments` |
| `Models/Assignment.cs` | encja `Assignments` |
| `Models/Submission.cs` | encja `Submissions` |

Wszystkie klasy są `partial` — dzięki temu własna logika trafia do osobnych plików (klasy częściowe),
a scaffolding można kiedykolwiek wykonać ponownie z flagą `--force` bez utraty własnego kodu.

> Uwaga: EF 10 generuje model bezpośrednio w `OnModelCreating` kontekstu (bez pliku `DbContextFactory`/`Migrations`).
> W projekcie **nie ma folderu Migrations** i nie używamy `dotnet ef migrations` — zgodnie z wymaganiem.

## 3. Uruchomienie aplikacji

```powershell
cd UniversityTasksDbFirstApi
dotnet run            # domyslnie: profile launchSettings (http/https, swiat Dev)
```

Lub na konkretnym porcie (tak jak podczas testów):

```powershell
$env:ASPNETCORE_ENVIRONMENT="Development"
$env:ASPNETCORE_URLS="http://localhost:5099"
dotnet run --no-launch-profile
```

Swagger UI (tylko w środowisku `Development`): **http://localhost:5099/swagger**

## 4. Struktura projektu

```
UniversityTasksDbFirstApi/
  Controllers/
    CoursesController.cs        # GET /api/courses, GET /api/courses/{idCourse}/assignments
    StudentsController.cs       # GET /api/students/{idStudent}/dashboard
    SubmissionsController.cs    # POST/PUT/DELETE /api/submissions...
  Data/
    UniversityTasksDbContext.cs # (WYGENEROWANY — scaffolding, nie edytowany)
  DTOs/
    CourseDto.cs                # id, kod, nazwa, ECTS, aktywnosc, liczba zadan
    AssignmentDto.cs            # id, tytul, termin, max punkty, publikacja, liczba rozwiazan
    StudentDashboardDto.cs      # student + zapisy (StudentEnrollmentDto) + rozwiazania (StudentSubmissionDto)
    SubmissionDto.cs            # rozwiazanie ze studentem i zadaniem
    CreateSubmissionDto.cs      # ciało POST (assignmentId, studentId, repositoryUrl)
    GradeSubmissionDto.cs       # ciało PUT (score, feedback)
  Models/
    Assignment.cs, Course.cs, Enrollment.cs, Student.cs, Submission.cs   # (WYGENEROWANE)
    StatusConstants.cs          # stałe statusów z bazy (Active/Completed; Submitted/Late/Graded)
  ModelExtensions/
    Student.Partial.cs          # klasa czesciowa: FullName, HasAcademicEmail()
    Assignment.Partial.cs       # klasa czesciowa: IsOverdue(DateTime now)
  Services/
    SubmissionService.cs        # logika biznesowa: Create/Grade/Delete + SubmissionOperationResult
  Program.cs                    # AddDbContext + UseSqlServer + UseQuerySplittingBehavior(SplitQuery), AddControllers, Swagger
  UniversityTasksDbFirstApi.http# scenariusze testowe (do uruchomienia w Visual Studio / VS Code)
```

### Klasy częściowe (własna logika poza kodem generowanym)

- `ModelExtensions/Student.Partial.cs` — `FullName => $"{FirstName} {LastName}"` oraz
  `HasAcademicEmail()` (`Email.EndsWith("@students.example.edu", OrdinalIgnoreCase)`).
- `ModelExtensions/Assignment.Partial.cs` — `IsOverdue(DateTime now) => DueDate < now`
  (używane w `SubmissionService.CreateAsync` do ustalenia statusu `Late`/`Submitted`).

### Gdzie AsNoTracking / Include / projekcje (i dlaczego)

| Miejsce | Technika | Uzasadnienie |
|---|---|---|
| `CoursesController.GetCourses` | `AsNoTracking()` + projekcja `Select` do `CourseDto`; `c.Assignments.Count` → korelowane zapytanie `COUNT` po stronie bazy | odczyt listy — śledzenie encji niepotrzebne; licznik bez doładowywania kolekcji |
| `CoursesController.GetCourseAssignments` | `AsNoTracking()` + `AnyAsync` (EXISTS) na istnienie kursu, potem projekcja z `COUNT` rozwiązań | 404 bez pobierania encji; licznik po stronie bazy |
| `StudentsController.GetStudentDashboard` | `AsNoTracking()` + `Include(Enrollments).ThenInclude(Course)` + `Include(Submissions).ThenInclude(Assignment)` — **jeden graf**, a dzięki `QuerySplittingBehavior.SplitQuery` (konfigurowane w `Program.cs`) EF wykonuje **3 zapytania** (student / zapisy+kurs / rozwiązania+zadanie) zamiast jednego JOIN-u z iloczynem kartezjańskim | brak N+1: liczba zapytań jest stała (3), niezależna od liczby zapisów/rozwiązań |
| `SubmissionService.CreateAsync` | `AsNoTracking().FirstOrDefaultAsync` / `AnyAsync` dla studenta, zadania, zapisu i duplikatu | odczyty weryfikacyjne; duplikat wykrywany `EXISTS` przed `INSERT` |
| `SubmissionService.GradeAsync` | `Include(Student)` + `Include(Assignment).ThenInclude(Course)` (bez `AsNoTracking`!) + zmiana właściwości + `SaveChangesAsync()` | **Change Tracker**: encja jest śledzona, EF wygeneruje `UPDATE` tylko dla zmienionych kolumn (`Score`, `Feedback`, `Status`) — widać to w logach SQL |
| `SubmissionService.DeleteAsync` | `FirstOrDefaultAsync` (ścieżka śledzenia) + `Remove` + `SaveChangesAsync()` | `DELETE` po sprawdzeniu statusu `Graded` |

## 5. Endpointy

| Metoda | Endpoint | Statusy | Opis |
|---|---|---|---|
| GET | `/api/courses?activeOnly=true` | 200 | kursy z liczbą zadań (`AsNoTracking` + projekcja) |
| GET | `/api/courses/{idCourse}/assignments?publishedOnly=true` | 200, **404** | zadania kursu z liczbą rozwiązań; 404 gdy kurs nie istnieje |
| GET | `/api/students/{idStudent}/dashboard` | 200, **404** | student + zapisy + rozwiązania (Include/ThenInclude, brak N+1) |
| POST | `/api/submissions` | **201**, 400, 404, **409** | tworzenie z pełną walidacją reguł biznesowych |
| PUT | `/api/submissions/{idSubmission}/grade` | 200, 400, 404 | ocena (Change Tracker); 0 ≤ score ≤ MaxPoints |
| DELETE | `/api/submissions/{idSubmission}` | **204**, 400, 404 | usuwanie tylko nieocenionych; 400 dla `Graded` |

Błędy zwracane są w formacie `application/problem+json` (RFC 9457) z polskim komunikatem w `detail`.

### Reguły biznesowe — POST /api/submissions (kolejność sprawdzania)

1. `repositoryUrl` niepuste i zaczyna się od `https://` → inaczej 400;
2. student istnieje → inaczej 404;
3. student aktywny (`IsActive`) → inaczej 400;
4. zadanie istnieje → inaczej 404;
5. zadanie opublikowane (`IsPublished`) → inaczej 400;
6. student zapisany na kurs zadania ze statusem `Active` lub `Completed` → inaczej 400;
7. brak wcześniejszego rozwiązania tego samego zadania przez tego studenta → inaczej **409**;
8. status: `Late`, gdy `now > DueDate` (metoda `IsOverdue` z klasy częściowej), w przeciwnym razie `Submitted` → 201.

### Reguły — PUT grade: rozwiązanie istnieje (404), `0 ≤ score ≤ MaxPoints` (400), po ocenieniu status `Graded` (200).
### Reguły — DELETE: rozwiązanie istnieje (404), status `Graded` → 400, w przeciwnym razie usunięcie → 204.

## 6. Testy (wykonane realnie, end-to-end)

Aplikacja uruchomiona na `http://localhost:5099`, baza w Dockerze — **23/23 testów zgodnie z oczekiwaniami**:

| # | Test | Oczekiwano | Wynik |
|---|---|---|---|
| 1 | GET /api/courses | 200 (5 kursów, liczby zadan: 4/1/1/1/0) | ✅ 200 |
| 2 | GET /api/courses?activeOnly=true | 200 (4 kursy, bez LEGACY) | ✅ 200 |
| 3 | GET /api/courses/1/assignments | 200 (4 zadania, w tym niepubl.; liczby rozwiązań 5/4/0/0) | ✅ 200 |
| 4 | GET /api/courses/1/assignments?publishedOnly=true | 200 (3 zadania) | ✅ 200 |
| 5 | GET /api/courses/99/assignments | 404 | ✅ 404 |
| 6 | GET /api/students/1/dashboard | 200 (Anna Kowalska, 2 zapisy, 2 rozwiązania, fullName z klasy częściowej) | ✅ 200 |
| 7 | GET /api/students/99/dashboard | 404 | ✅ 404 |
| 8 | POST poprawne (student 5, zadanie 3, URL https) | 201, status **Late** (termin 2026-06-29 minął) | ✅ 201 |
| 9 | POST duplikat (ten sam student i zadanie) | 409 | ✅ 409 |
| 10 | POST student niezapisany na kurs zadania (stud. 5 → PGO) | 400 | ✅ 400 |
| 11 | POST nieaktywny student (id 8) | 400 | ✅ 400 |
| 12 | POST student nie istnieje (id 999) | 404 | ✅ 404 |
| 13 | POST zadanie nie istnieje (id 999) | 404 | ✅ 404 |
| 14 | POST zadanie nieopublikowane (id 7) | 400 | ✅ 400 |
| 15 | POST URL bez `https://` | 400 | ✅ 400 |
| 16 | PUT grade poprawne (score 22 ≤ 25) | 200, status → `Graded` | ✅ 200 |
| 17 | PUT grade za dużo punktów (26 > 25) | 400 | ✅ 400 |
| 18 | PUT grade ujemne punkty (−1) | 400 | ✅ 400 |
| 19 | PUT grade na brakujące rozwiązanie | 404 | ✅ 404 |
| 20 | DELETE ocenionego | 400 | ✅ 400 |
| 21 | DELETE nieocenionego (id 13) | 204 | ✅ 204 |
| 22 | DELETE usuniętego raz jeszcze | 404 | ✅ 404 |
| 23 | DELETE brakującego | 404 | ✅ 404 |

Dodatkowe potwierdzenia ze **logów SQL generowanych przez EF**:
- `GET /api/courses` → jedno zapytanie `SELECT ... (SELECT COUNT(*) FROM Assignments ...) ... ORDER BY Code` (projekcja z COUNT po stronie bazy, bez śledzenia);
- `GET .../dashboard` → trzy zapytania (SplitQuery: student, zapisy+kurs, rozwiązania+zadanie) — brak N+1;
- `PUT grade` → `UPDATE [Submissions] SET [Feedback]=@p0, [Score]=@p1, [Status]=@p2 WHERE [SubmissionId]=@p3` — Change Tracker zaktualizował **tylko zmienione kolumny**;
- `POST` → cztery odczyty weryfikacyjne (`TOP(1)` / `EXISTS`) i jedno `INSERT ... OUTPUT INSERTED.SubmissionId`.

Scenariusze do powtórzenia ręcznie: plik `UniversityTasksDbFirstApi.http` (uruchom w Visual Studio lub
rozszerzeniem *REST Client* w VS Code). Uwaga: testy modyfikujące bazę zakładają **czysty stan bazy**
(po ponownym uruchomieniu skryptu setup) — kolejność wykonań jest w pliku ważna.

## 7. Dlaczego Database First pasuje do tego zadania

1. **Baza już istnieje** — uczelnia ma produkcyjny schemat, którego nie zmieniamy; klas C# „na start” nie ma.
   Scaffolding daje gotowy, dokładny model 1:1 (nazwy tabel/kolumn, typy `DateOnly`/`DateTime`, nullowość,
   wartości domyślne, indeksy i FK z nazwami ograniczeń ze skryptu SQL).
2. **Zmiany schematu żyją po stronie SQL** (skrypty DDL/DBA) — nie potrzebujemy migracji, a ewentualna
   zmiana bazy oznacza po prostu ponowne wygenerowanie modelu (`--force`); własny kod (klasy częściowe,
   DTO, serwis, kontrolery) zostaje nietknięty.
3. **Źródłem prawdy jest baza** — ograniczenia CHECK (statusy) i UNIQUE (duplikaty, indeksy studenta)
   widoczne są w modelu i mogą być wyeksponowane w API (np. 409 na unikat).
4. Model `partial` z scaffoldingu to naturalne miejsce na rozszerzenia bez ingerowania w kod generowany.

## 8. Co zostało zrobione / co jeszcze trzeba zrobić

Wykonano:
- [x] kontener SQL Server + baza `ApbdLecture9DbFirstTask` ze skryptu setup,
- [x] **realny** scaffolding EF Core 10 (Data/ + Models/),
- [x] rejestracja kontekstu, kontrolery, DTO, klasy częściowe, serwis, Swagger,
- [x] pełne testy end-to-end (23/23) + weryfikacja wygenerowanego SQL,
- [x] baza zresetowana do czystego stanu (po testach ponownie uruchomiono skrypt setup).

Do zrobienia przez użytkownika (opcjonalnie):
- ponowne uruchomienie bazy i aplikacji (`dotnet run`) i przejście Swaggera / `tests.http` krok po kroku,
- ewentualne ponowne uruchomienie scaffoldingu `--force` po zmianie schematu (najpierw zrozumieć,
  które pliki zostaną nadpisane — zgodnie z kolejnością pracy z treści zadania).
