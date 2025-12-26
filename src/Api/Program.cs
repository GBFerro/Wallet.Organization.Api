using Wallet.Organization.Api.Infrastructure.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApiCors()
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
    .AddApiControllers()
    .AddHttpContextAccessor();

var app = builder.Build();

app.UseSwaggerDocumentation();
app.UseAuthentication();
app.UseAuthorization();
app.UseHttpsRedirection();

app.UseCors("Origins");
app.MapControllers();

app.Run();

