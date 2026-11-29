using ClientApp;
using ClientApp.Components;
using Csla.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
  .AddInteractiveServerComponents();

// CSLA requires AddHttpContextAccessor
builder.Services.AddHttpContextAccessor();

builder.Services.AddTransient<HttpClient>();

// the route each user picks on the home page
builder.Services.AddScoped<RouteSelection>();

// use the custom proxy for every data portal call; register it before
// AddCsla so CSLA doesn't add the default local proxy
builder.Services.AddTransient(typeof(Csla.DataPortalClient.IDataPortalProxy), typeof(CustomProxy));

builder.Services.AddCsla(o => o
  .AddAspNetCore()
  .AddServerSideBlazor());

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
  app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.MapStaticAssets();
app.UseAntiforgery();

app.MapRazorComponents<App>()
  .AddInteractiveServerRenderMode();

app.Run();
