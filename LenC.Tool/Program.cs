using System.Diagnostics;
using System.Text;

if (args.Length == 0 || args[0] is "help" or "--help" or "-h")
{
    Console.WriteLine("LenC CLI\n\nUsage:\n  lenc startproject <ProjectName>\n\nRun startproject from inside a cloned LenC repository.");
    return;
}

if (args[0] != "startproject" || args.Length != 2)
{
    Console.Error.WriteLine("Usage: lenc startproject <ProjectName>");
    Environment.ExitCode = 2;
    return;
}

var name = args[1];
if (string.IsNullOrWhiteSpace(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.Contains(' '))
{
    Console.Error.WriteLine("Choose a valid project name without spaces.");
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

var projectDirectory = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), name));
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

var starter = """
    using LenC;

    var app = LenCApp.Create();

    app.Get("/", () => Results.Ok(new { message = "Hello from LenC" }));

    app.Run("http://localhost:8005");
    """;
await File.WriteAllTextAsync(Path.Combine(projectDirectory, "Program.cs"), starter + Environment.NewLine, new UTF8Encoding(false));

Console.WriteLine($"Created {name} with an automatic project reference to LenC.");
Console.WriteLine($"Run it with: cd {name} && dotnet run");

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
