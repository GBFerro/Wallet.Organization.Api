using Wallet.Organization.Api.Infrastructure.Extensions;
using Wallet.Organization.Domain.Models.v1.AppSettings;

var builder = WebApplication.CreateBuilder(args);
var appSettings =
    builder.Configuration.Get<AppSettings>()
    ?? throw new InvalidOperationException("AppSettings configuration not found.");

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
    .AddContext()
    .AddApiControllers();

var app = builder.Build();
app.UseHttpsRedirection();
app.UseCors("Origins");
app.UseSwaggerDocumentation();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

await app.RunAsync().ConfigureAwait(false);
