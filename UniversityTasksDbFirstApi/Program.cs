using Microsoft.EntityFrameworkCore;
using UniversityTasksDbFirstApi.Data;
using UniversityTasksDbFirstApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Rejestracja wygenerowanego kontekstu EF Core (Database First).
// Connection string pochodzi z appsettings.json (klucz ConnectionStrings:DefaultConnection).
// Nie używamy migracji — baza istnieje, a schemat definiują skrypty SQL.
// QuerySplittingBehavior.SplitQuery: gdy zapytanie doładowuje kilka kolekcji naraz
// (dashboard: Enrollments + Submissions), EF wykonuje osobne zapytania zamiast
// jednego dużego JOIN-u — unika to iloczynu kartezjańskiego i wycisza ostrzeżenie 20504.
builder.Services.AddDbContext<UniversityTasksDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

// Serwis z logiką biznesową operacji na rozwiązaniach
builder.Services.AddScoped<SubmissionService>();

// Kontrolery ASP.NET Core + Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Środowisko develop: dokumentacja Swagger w /swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
