using MediatR;
using Microsoft.EntityFrameworkCore;
using Wallet.Organization.Api.Controller;
using Wallet.Organization.CrossCutting.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy(name: "Origins",
                      builder =>
                      {
                          builder.WithOrigins("https://localhost:50001").AllowAnyHeader().AllowAnyMethod();
                      });
});

var appSettings = builder.Configuration.Get<AppSettings>();
builder.Services.AddSingleton(appSettings);

builder.Services.AddDbContextPool<AppDbContext>(
    opt => opt.UseNpgsql(
        appSettings.DatabaseConnections.FirstOrDefault(x => x.DatabaseType == "Postgres")?.ConnectionString
    )
);

builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
;

app.UseHttpsRedirection();

app.UseCors("Origins");

app.MapTransactionEndpoints();

app.Run();