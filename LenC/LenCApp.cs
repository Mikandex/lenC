using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Routing;

namespace LenC;

/// <summary>A small fluent routing layer over ASP.NET Core Minimal APIs.</summary>
public sealed class LenCApp
{
    private readonly WebApplication _app;

    private LenCApp(WebApplication app) => _app = app;

    /// <summary>Create a LenC app using the standard ASP.NET Core builder and service setup.</summary>
    public static LenCApp Create(string[]? args = null, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(args ?? []);
        configure?.Invoke(builder);
        return new LenCApp(builder.Build());
    }

    public LenCApp Get(string pattern, Delegate handler) => Map(pattern, handler, "GET");
    public LenCApp Post(string pattern, Delegate handler) => Map(pattern, handler, "POST");
    public LenCApp Put(string pattern, Delegate handler) => Map(pattern, handler, "PUT");
    public LenCApp Patch(string pattern, Delegate handler) => Map(pattern, handler, "PATCH");
    public LenCApp Delete(string pattern, Delegate handler) => Map(pattern, handler, "DELETE");

    /// <summary>Map a handler to one or more HTTP methods.</summary>
    public LenCApp Map(string pattern, Delegate handler, params string[] methods)
    {
        _app.MapMethods(pattern, methods.Length == 0 ? ["GET"] : methods, handler);
        return this;
    }

    /// <summary>Expose a generated OpenAPI document. Call AddOpenApi on the builder in configure first.</summary>
    public LenCApp MapOpenApi(string pattern = "/openapi/{documentName}.json")
    {
        _app.MapOpenApi(pattern);
        return this;
    }

    /// <summary>Access the underlying ASP.NET Core app for middleware or advanced endpoint configuration.</summary>
    public WebApplication Use(Action<WebApplication> configure)
    {
        configure(_app);
        return _app;
    }

    public Task RunAsync(string? url = null, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(url)) _app.Urls.Add(url);
        return cancellationToken.CanBeCanceled
            ? _app.RunAsync().WaitAsync(cancellationToken)
            : _app.RunAsync();
    }

    public void Run(string? url = null)
    {
        if (!string.IsNullOrWhiteSpace(url)) _app.Urls.Add(url);
        _app.Run();
    }
}
