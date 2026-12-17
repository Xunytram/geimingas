using Geimingas.Client;
using Geimingas.Client.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The API serves this app, so API calls go to the same origin.
var baseAddress = new Uri(builder.HostEnvironment.BaseAddress);

// AuthService uses its own plain client: it calls /api/auth itself and must not go through the
// handler below, which depends on it.
builder.Services.AddSingleton(_ => new AuthService(new HttpClient { BaseAddress = baseAddress }));
builder.Services.AddSingleton(sp => new Api(
    new HttpClient(new AuthHeaderHandler(sp.GetRequiredService<AuthService>())) { BaseAddress = baseAddress }));

builder.Services.AddMudServices(config =>
{
    config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomRight;
    config.SnackbarConfiguration.VisibleStateDuration = 4000;
});

var host = builder.Build();

// Restore the session from the refresh cookie before the first page renders.
await host.Services.GetRequiredService<AuthService>().RefreshAsync();

await host.RunAsync();
