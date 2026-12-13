using System.Collections.Concurrent;
using LenC;
using Microsoft.AspNetCore.Http.HttpResults;

var app = LenCApp.Create(configure: builder => builder.WebHost.UseUrls("http://localhost:8005"));
var students = new ConcurrentDictionary<int, Student>(new[]
{
    new KeyValuePair<int, Student>(1, new(1, "Ada Lovelace", "ada@example.com", 1)),
    new KeyValuePair<int, Student>(2, new(2, "Alan Turing", "alan@example.com", 2))
});
var courses = new ConcurrentDictionary<int, Course>(new[]
{
    new KeyValuePair<int, Course>(1, new(1, "Mathematics", "MTH101", 3)),
    new KeyValuePair<int, Course>(2, new(2, "Computer Science", "CSC101", 4))
});
var studentId = 2;
var courseId = 2;

app.Get("/", () => Results.Ok(new { name = "LenC School API", docs = "Configure OpenAPI in your application to expose a generated document." }));

app.Get("/students", () => Results.Ok(students.Values.OrderBy(x => x.Id)));
app.Get("/students/{id:int}", (int id) => students.TryGetValue(id, out var student) ? Results.Ok(student) : Results.NotFound());
app.Post("/students", (StudentInput input) =>
{
    if (string.IsNullOrWhiteSpace(input.Name) || string.IsNullOrWhiteSpace(input.Email)) return Results.BadRequest(new { error = "Name and email are required." });
    var student = new Student(Interlocked.Increment(ref studentId), input.Name, input.Email, input.CourseId);
    students[student.Id] = student;
    return Results.Created($"/students/{student.Id}", student);
});
app.Put("/students/{id:int}", (int id, StudentInput input) =>
{
    if (string.IsNullOrWhiteSpace(input.Name) || string.IsNullOrWhiteSpace(input.Email)) return Results.BadRequest(new { error = "Name and email are required." });
    if (!students.ContainsKey(id)) return Results.NotFound();
    var student = new Student(id, input.Name, input.Email, input.CourseId);
    students[id] = student;
    return Results.Ok(student);
});
app.Delete("/students/{id:int}", (int id) => students.TryRemove(id, out _) ? Results.NoContent() : Results.NotFound());

app.Get("/courses", () => Results.Ok(courses.Values.OrderBy(x => x.Id)));
app.Get("/courses/{id:int}", (int id) => courses.TryGetValue(id, out var course) ? Results.Ok(course) : Results.NotFound());
app.Post("/courses", (CourseInput input) =>
{
    if (string.IsNullOrWhiteSpace(input.Title) || string.IsNullOrWhiteSpace(input.Code) || input.Credits < 1) return Results.BadRequest(new { error = "Title, code, and positive credits are required." });
    var course = new Course(Interlocked.Increment(ref courseId), input.Title, input.Code, input.Credits);
    courses[course.Id] = course;
    return Results.Created($"/courses/{course.Id}", course);
});
app.Put("/courses/{id:int}", (int id, CourseInput input) =>
{
    if (string.IsNullOrWhiteSpace(input.Title) || string.IsNullOrWhiteSpace(input.Code) || input.Credits < 1) return Results.BadRequest(new { error = "Title, code, and positive credits are required." });
    if (!courses.ContainsKey(id)) return Results.NotFound();
    var course = new Course(id, input.Title, input.Code, input.Credits);
    courses[id] = course;
    return Results.Ok(course);
});
app.Delete("/courses/{id:int}", (int id) => courses.TryRemove(id, out _) ? Results.NoContent() : Results.NotFound());

app.Run();

record Student(int Id, string Name, string Email, int? CourseId);
record StudentInput(string Name, string Email, int? CourseId);
record Course(int Id, string Title, string Code, int Credits);
record CourseInput(string Title, string Code, int Credits);
