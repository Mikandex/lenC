using System.Diagnostics;
using System.Text;

if (args.Length == 0 || args[0] is "help" or "--help" or "-h")
{
    Console.WriteLine("Lenora CLI\n\nUsage:\n  lenora startproject <ProjectName>\n  lenora run [dotnet run options]\n\nRun startproject from inside a cloned LenC repository. Run starts the current .NET project.");
    return;
}

if (args[0] == "run")
{
    var dotnetArguments = new[] { "run" }.Concat(args.Skip(1)).ToArray();
    if (!await RunDotnet(dotnetArguments)) Environment.ExitCode = 1;
    return;
}

if (args[0] != "startproject" || args.Length != 2)
{
    Console.Error.WriteLine("Usage: lenora startproject <ProjectName> | lenora run [dotnet run options]");
    Environment.ExitCode = 2;
    return;
}

var name = args[1];
if (string.IsNullOrWhiteSpace(name) || !System.Text.RegularExpressions.Regex.IsMatch(name, @"^[A-Za-z_][A-Za-z0-9_]*$"))
{
    Console.Error.WriteLine("Choose a valid C# project name, using letters, digits, and underscores.");
    Environment.ExitCode = 2;
    return;
}

var root = FindLenCRepository(Directory.GetCurrentDirectory());
if (root is null)
{
    Console.Error.WriteLine("Run this command from inside a LenC repository clone so it can reference the local framework source.");
    Environment.ExitCode = 1;
    return;
}

// If the command is run from the cloned repository itself, create the app as its sibling
// so the framework repository stays focused on framework and CLI source.
var outputDirectory = Directory.GetCurrentDirectory();
if (Path.GetFullPath(outputDirectory) == Path.GetFullPath(root))
    outputDirectory = Directory.GetParent(root)!.FullName;
var projectDirectory = Path.GetFullPath(Path.Combine(outputDirectory, name));
if (Directory.Exists(projectDirectory) || File.Exists(projectDirectory))
{
    Console.Error.WriteLine($"The destination already exists: {projectDirectory}");
    Environment.ExitCode = 1;
    return;
}

if (!await RunDotnet("new", "web", "--name", name, "--output", projectDirectory)) return;

var projectFile = Path.Combine(projectDirectory, $"{name}.csproj");
var frameworkProject = Path.Combine(root, "LenC", "LenC.csproj");
if (!await RunDotnet("add", projectFile, "reference", frameworkProject)) return;
var projectContents = await File.ReadAllTextAsync(projectFile);
projectContents = projectContents.Replace(
    "<Nullable>enable</Nullable>",
    "<Nullable>enable</Nullable>" + Environment.NewLine +
    "    <InterceptorsNamespaces>$(InterceptorsNamespaces);Microsoft.AspNetCore.OpenApi.Generated</InterceptorsNamespaces>");
await File.WriteAllTextAsync(projectFile, projectContents, new UTF8Encoding(false));

await WriteScaffoldFile(projectDirectory, "Program.cs", """
    using Microsoft.AspNetCore.OpenApi;
    using LenC;
    using __NAME__.Routes;
    using __NAME__.Services;

    var app = LenCApp.Create(configure: builder =>
    {
        builder.Services.AddSingleton<StudentService>();
        builder.Services.AddOpenApi();
    });

    StudentRoutes.Map(app);
    app.MapOpenApi();
    app.Run();
    """.Replace("__NAME__", name));

await WriteScaffoldFile(projectDirectory, "Models/Student.cs", """
    namespace __NAME__.Models;

    public sealed record Student(int Id, string Name, string Email);
    """.Replace("__NAME__", name));

await WriteScaffoldFile(projectDirectory, "Dtos/CreateStudentDto.cs", """
    namespace __NAME__.Dtos;

    public sealed record CreateStudentDto(string Name, string Email);
    """.Replace("__NAME__", name));

await WriteScaffoldFile(projectDirectory, "Dtos/UpdateStudentDto.cs", """
    namespace __NAME__.Dtos;

    public sealed record UpdateStudentDto(string Name, string Email);
    """.Replace("__NAME__", name));

await WriteScaffoldFile(projectDirectory, "Services/StudentService.cs", """
    using System.Collections.Concurrent;
    using __NAME__.Dtos;
    using StudentModel = global::__NAME__.Models.Student;

    namespace __NAME__.Services;

    // Starter business logic with in-memory storage. Replace with a repository/database as needed.
    public sealed class StudentService
    {
        private readonly ConcurrentDictionary<int, StudentModel> _students = new();
        private int _nextId;

        public IReadOnlyCollection<StudentModel> GetAll() => _students.Values.OrderBy(x => x.Id).ToArray();

        public StudentModel? GetById(int id) => _students.GetValueOrDefault(id);

        public StudentModel Create(CreateStudentDto input)
        {
            var student = new StudentModel(Interlocked.Increment(ref _nextId), input.Name.Trim(), input.Email.Trim());
            _students[student.Id] = student;
            return student;
        }

        public StudentModel? Update(int id, UpdateStudentDto input)
        {
            if (!_students.ContainsKey(id)) return null;
            var student = new StudentModel(id, input.Name.Trim(), input.Email.Trim());
            _students[id] = student;
            return student;
        }

        public bool Delete(int id) => _students.TryRemove(id, out _);
    }
    """.Replace("__NAME__", name));

await WriteScaffoldFile(projectDirectory, "Routes/StudentRoutes.cs", """
    using LenC;
    using __NAME__.Dtos;
    using __NAME__.Services;
    using Microsoft.AspNetCore.Http;

    namespace __NAME__.Routes;

    public static class StudentRoutes
    {
        public static void Map(LenCApp app)
        {
            app.Get("/students", (StudentService service) => List(service));
            app.Get("/students/{id:int}", (int id, StudentService service) => Get(id, service));
            app.Post("/students", (CreateStudentDto input, StudentService service) => Create(input, service));
            app.Put("/students/{id:int}", (int id, UpdateStudentDto input, StudentService service) => Update(id, input, service));
            app.Delete("/students/{id:int}", (int id, StudentService service) => Delete(id, service));
        }

        private static IResult List(StudentService service) => Results.Ok(service.GetAll());

        private static IResult Get(int id, StudentService service) =>
            service.GetById(id) is { } student ? Results.Ok(student) : Results.NotFound();

        private static IResult Create(CreateStudentDto input, StudentService service)
        {
            if (string.IsNullOrWhiteSpace(input.Name) || string.IsNullOrWhiteSpace(input.Email))
                return Results.BadRequest(new { error = "Name and email are required." });
            var student = service.Create(input);
            return Results.Created($"/students/{student.Id}", student);
        }

        private static IResult Update(int id, UpdateStudentDto input, StudentService service)
        {
            if (string.IsNullOrWhiteSpace(input.Name) || string.IsNullOrWhiteSpace(input.Email))
                return Results.BadRequest(new { error = "Name and email are required." });
            return service.Update(id, input) is { } student ? Results.Ok(student) : Results.NotFound();
        }

        private static IResult Delete(int id, StudentService service) =>
            service.Delete(id) ? Results.NoContent() : Results.NotFound();
    }
    """.Replace("__NAME__", name));

await WriteScaffoldFile(projectDirectory, "appsettings.json", """
    {
      "Urls": "http://localhost:8005",
      "Logging": {
        "LogLevel": {
          "Default": "Information",
          "Microsoft.AspNetCore": "Warning"
        }
      },
      "AllowedHosts": "*"
    }
    """);

await WriteScaffoldFile(projectDirectory, "appsettings.Development.json", """
    {
      "Logging": {
        "LogLevel": {
          "Default": "Information",
          "Microsoft.AspNetCore": "Warning"
        }
      }
    }
    """);

await WriteScaffoldFile(projectDirectory, "Properties/launchSettings.json", """
    {
      "$schema": "https://json.schemastore.org/launchsettings.json",
      "profiles": {
        "http": {
          "commandName": "Project",
          "dotnetRunMessages": true,
          "launchBrowser": false,
          "applicationUrl": "http://localhost:8005",
          "environmentVariables": {
            "ASPNETCORE_ENVIRONMENT": "Development"
          }
        }
      }
    }
    """);

Console.WriteLine($"Created {name} outside the LenC repository with an automatic project reference to LenC.");
Console.WriteLine($"Includes Models, Dtos, Routes, Services, Program.cs, appsettings.json, and appsettings.Development.json.");
Console.WriteLine($"Run it with: cd {Path.GetRelativePath(Directory.GetCurrentDirectory(), projectDirectory)} && lenora run");

static string? FindLenCRepository(string start)
{
    var current = new DirectoryInfo(start);
    while (current is not null)
    {
        if (File.Exists(Path.Combine(current.FullName, "LenC", "LenC.csproj"))) return current.FullName;
        current = current.Parent;
    }
    return null;
}

static async Task<bool> RunDotnet(params string[] arguments)
{
    var start = new ProcessStartInfo("dotnet") { UseShellExecute = false };
    foreach (var argument in arguments) start.ArgumentList.Add(argument);
    using var process = Process.Start(start);
    if (process is null)
    {
        Console.Error.WriteLine("Could not start dotnet. Install the .NET 10 SDK and try again.");
        return false;
    }
    await process.WaitForExitAsync();
    if (process.ExitCode == 0) return true;
    Console.Error.WriteLine($"dotnet exited with code {process.ExitCode}.");
    return false;
}

static async Task WriteScaffoldFile(string projectDirectory, string relativePath, string content)
{
    var path = Path.Combine(projectDirectory, relativePath);
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    await File.WriteAllTextAsync(path, content.TrimStart() + Environment.NewLine, new UTF8Encoding(false));
}
