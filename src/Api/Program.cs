using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wallet.Organization.Api.Infrastructure;
using Wallet.Organization.CrossCutting.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Command.v1.CreateTransaction;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;
using Wallet.Organization.Infrastructure.Data.Postgres;
using Wallet.Organization.Infrastructure.Data.Query.Query.v1.SearchTransaction;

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

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(typeof(CreateTransactionHandler).Assembly, typeof(SearchTransactionHandler).Assembly));
builder.Services.Configure<ApiBehaviorOptions>(options => options.SuppressInferBindingSourcesForParameters = true);
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

builder.Services.AddScoped<ITransactionDataSource, TransactionDataSource>();
builder.Services.AddScoped<IForecastDataSource, ForecastDataSource>();
builder.Services.AddScoped<INotificationContext, NotificationContext>();

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Wallet Organization API",
        Version = "v1"
    });

    c.CustomSchemaIds(type =>
    {
        return type.FullName.Replace("+", ".");
    });

    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        c.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
});

builder.Services.AddControllers(options =>
{
    options.Filters.Add<ResultActionFilter>();
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "Wallet Organization API V1");
        }
    );
}


app.UseHttpsRedirection();

app.UseCors("Origins");
app.MapControllers();
app.Run();
