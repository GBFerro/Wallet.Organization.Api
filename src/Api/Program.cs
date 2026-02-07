using Wallet.Organization.Api.Infrastructure.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApiCors()
    .AddErrorCatalog()
    .AddHttpContextAccessor()
    .AddSwaggerDocumentation()
    .AddAppSettings(builder.Configuration)
    .AddDatabase(builder.Configuration)
    .AddAuthentication(builder.Configuration)
    .AddAuthorizationPolicy()
    .AddMediatRHandlers()
    .AddPipelineBehaviors()
    .AddDependencyInjection()
    .AddDataSources()
    .AddContext()
    .AddApiControllers();

var app = builder.Build();
app.UseCors("Origins");

app.UseSwaggerDocumentation();
app.UseAuthentication();
app.UseAuthorization();
app.UseHttpsRedirection();

app.MapControllers();

app.Run();
