using Wallet.Organization.Api.Infrastructure;
using Wallet.Organization.Api.Infrastructure.Extensions;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Models.v1.Settings;

var builder = WebApplication.CreateBuilder(args);
var appSettings =
    builder.Configuration.Get<AppSettings>()
    ?? throw new InvalidOperationException(ErrorCatalog.ConfigAppSettingsMissing);

builder
    .Services.AddApiCors()
    .AddErrorCatalog()
    .AddHttpContextAccessor()
    .AddSwaggerDocumentation()
    .AddAppSettings(appSettings)
    .AddDatabase(appSettings)
    .AddAuthentication(appSettings)
    .AddAuthorizationPolicy()
    .AddMediatRHandlers()
    .AddPipelineBehaviors()
    .AddDependencyInjection()
    .AddDataSources()
    .AddSeeder()
    .AddContext()
    .AddExceptionHandler<GlobalExceptionHandler>()
    .AddProblemDetails()
    .AddApiControllers();

var app = builder.Build();

// `dotnet run --project src/Api -- --seed` populates sample data and exits without
// ever serving a request. Add --reset to wipe what is there first.
if (args.WantsSeed())
{
    await app.RunSeedAsync(args);
    return;
}

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseCors("Origins");
app.UseRequestLocalization(options =>
{
    var cultures = new[] { "pt-br", "en-us" };
    options
        .SetDefaultCulture("pt-BR")
        .AddSupportedCultures(cultures)
        .AddSupportedUICultures(cultures);
});
app.UseSwaggerDocumentation();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

await app.RunAsync();
