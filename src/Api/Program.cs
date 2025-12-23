using Wallet.Organization.Api.Infrastructure.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApiCors()
    .AddAppSettings(builder.Configuration)
    .AddDatabase(builder.Configuration)
    .AddMediatRHandlers()
    .AddPipelineBehaviors()
    .AddDependencyInjection()
    .AddDataSources()
    .AddNotificationContext()
    .AddSwaggerDocumentation()
    .AddApiControllers();

var app = builder.Build();

app.UseSwaggerDocumentation();
app.UseHttpsRedirection();

app.UseCors("Origins");
app.MapControllers();

app.Run();

