using Repro.Client.Pages;
using Repro.Components;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

var app = builder.Build();

// Holds the request each interactive runtime needs to start, so the form can be posted before
// the runtime connects: the circuit's negotiate for Server, the native runtime for WebAssembly.
var hold = TimeSpan.FromSeconds(10);
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value ?? "";
    if (path.StartsWith("/_blazor/negotiate", StringComparison.Ordinal)
        || (path.StartsWith("/_framework/dotnet.native", StringComparison.Ordinal)
            && path.EndsWith(".wasm", StringComparison.Ordinal)))
    {
        app.Logger.LogInformation("Holding {Path} for {Seconds}s", path, hold.TotalSeconds);
        await Task.Delay(hold, context.RequestAborted);
    }
    await next(context);
});

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(Repro.Client._Imports).Assembly);

app.Run();
