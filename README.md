# LenC

LenC is a small fluent routing layer over ASP.NET Core Minimal APIs. ASP.NET Core handles the HTTP server, JSON, dependency injection, middleware, and hosting; LenC keeps route declarations concise.

## Requirements

- .NET 10 SDK

## Install

### Download the source from GitHub

Clone LenC, build and install its CLI from the local source, then create a project:

```bash
git clone https://github.com/Mikandex/lenC.git
cd lenC
dotnet pack LenC.Tool/LenC.Tool.csproj --configuration Release --output ./artifacts
dotnet tool install --global LenC.Tool --version 0.1.1 --add-source ./artifacts
lenora startproject Student
```

Run the command while your working directory is the LenC clone. It creates the API project as a sibling folder, keeping application code outside the framework repository. For example, `lenora startproject Student` creates `Student/` with `Models/Student.cs`, create/update DTOs, `Routes/StudentRoutes.cs`, `Services/StudentService.cs`, `Program.cs`, settings files, and a project reference to the cloned framework. The starter service uses in-memory storage.

Then run the API:

```bash
cd ../Student
lenora run
```

`lenora run` runs `dotnet run` for the current project. You can pass additional `dotnet run` options after `run`.

Then use `LenCApp` in your app's `Program.cs`:

```csharp
using LenC;

var app = LenCApp.Create();
app.Get("/", () => Results.Ok(new { message = "Hello from LenC" }));
app.Run("http://localhost:8005");
```

The GitHub source and CLI require the .NET 10 SDK. To update the source later, run `git pull` from the `lenC` folder, then rebuild and reinstall the tool.

### Install from NuGet

After a release is published to NuGet.org, install the package with:

```bash
dotnet add package LenC
```

## Quick start

```csharp
using LenC;

var app = LenCApp.Create();

app.Get("/", () => Results.Ok(new { message = "Hello from LenC" }))
   .Get("/students/{id:int}", (int id) => Results.Ok(new { id }));

app.Run("http://localhost:8005");
```

## Local package testing

Build and pack the library:

```bash
dotnet pack LenC/LenC.csproj --configuration Release --output ./artifacts
```

In another .NET project, add the local package source and install it:

```bash
dotnet add package LenC --version 0.1.0 --source /absolute/path/to/LenC/artifacts
```

## Publish to NuGet.org

1. Configure NuGet.org trusted publishing for this GitHub repository and workflow, following NuGet's trusted publisher setup.
2. In GitHub, open **Settings → Secrets and variables → Actions** and add `NUGET_USER` with your nuget.org profile username (not your email).
3. Push a version tag matching the package version, for example:

   ```bash
   git tag v0.1.0
   git push origin v0.1.0
   ```

The workflow at `.github/workflows/build.yml` builds and publishes both the `LenC` framework and `LenC.Tool` CLI packages. NuGet OIDC login supplies a short-lived API key to the push step. Package metadata is in each project's `.csproj`; the workflow derives both published versions from the pushed `v*` tag.

Handlers use ASP.NET Core's normal parameter binding and result types. You can configure services and middleware through `Create` and `Use`:

```csharp
var app = LenCApp.Create(configure: builder =>
{
    builder.Services.AddOpenApi();
});

app.Get("/health", () => Results.Ok(new { status = "ok" }))
   .MapOpenApi();

app.Run("http://localhost:8005");
```

LenC is intentionally small; authentication, persistence, validation, and API documentation use ASP.NET Core and its ecosystem.
