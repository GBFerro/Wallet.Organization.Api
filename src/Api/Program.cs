using Wallet.Organization.Api.Infrastructure.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApiCors()
    .AddErrorCatalog()
    .AddHttpContextAccessor()
    .AddAppSettings(builder.Configuration)
    .AddDatabase(builder.Configuration)
    .AddAuthentication(builder.Configuration)
    .AddAuthorizationPolicy()
    .AddMediatRHandlers()
    .AddPipelineBehaviors()
    .AddDependencyInjection()
    .AddDataSources()
    .AddContext()
    .AddSwaggerDocumentation()
    .AddApiControllers();

var app = builder.Build();

app.UseSwaggerDocumentation();
app.UseAuthentication();
app.UseAuthorization();
// app.UseHttpsRedirection();

app.UseCors("Origins");
app.MapControllers();

app.Run();
