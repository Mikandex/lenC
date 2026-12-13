# LenC

LenC is a small fluent routing layer over ASP.NET Core Minimal APIs. ASP.NET Core handles the HTTP server, JSON, dependency injection, middleware, and hosting; LenC keeps route declarations concise.

## Requirements

- .NET 10 SDK

## Install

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

## Student and course CRUD example

Run the included example API on port 8005:

```bash
dotnet run --project samples/SchoolApi/SchoolApi.csproj
```

It exposes list, read, create, update, and delete endpoints at `/students` and `/courses`. The sample data is held in memory and resets when the process restarts. This sample is an API using LenC; it is not included in the LenC NuGet package.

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

1. Create a NuGet.org API key with package push permission.
2. In GitHub, open **Settings → Secrets and variables → Actions** and add a repository secret named `NUGET_API_KEY`.
3. Push a version tag matching the package version, for example:

   ```bash
   git tag v0.1.0
   git push origin v0.1.0
   ```

The workflow at `.github/workflows/build.yml` builds and publishes the package. Package ID and description are in `LenC/LenC.csproj`; increment its version before each release. The workflow derives the published version from the pushed `v*` tag.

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
