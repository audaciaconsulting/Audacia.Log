using Audacia.Log.AspNetCore.TestApp.Extensions;

// Default to Development so appsettings.Development.json is loaded without launch settings.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    EnvironmentName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? Environments.Development
});
builder.Services.AddTestApp(builder.Configuration);

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

await app.RunAsync().ConfigureAwait(false);
