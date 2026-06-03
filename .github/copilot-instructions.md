# Copilot Instructions - Wallet Organization API

## Project Overview

This is a .NET 8 Web API project for managing wallet transactions and financial operations. The project follows Clean Architecture principles with CQRS pattern using MediatR, Entity Framework Core with PostgreSQL, and JWT-based authentication.

## Technology Stack

- **.NET 8** (C# 12.0)
- **ASP.NET Core Web API**
- **Entity Framework Core 9.0.8** with PostgreSQL (Npgsql 9.0.4)
- **MediatR 12.5.0** (CQRS pattern)
- **FluentValidation 11.9.1**
- **JWT Authentication** (Microsoft.AspNetCore.Authentication.JwtBearer 8.0.22)
- **Swagger/OpenAPI** (Swashbuckle.AspNetCore 6.9.0)

## Solution Structure

```
Wallet.Organization/
??? Api/                                    # Web API Layer
?   ??? Controller/                         # API Controllers
?   ??? Infrastructure/                     # Infrastructure components
?   ?   ??? Extensions/                     # Service registration extensions
?   ?   ??? BaseController.cs              # Base controller with MediatR integration
?   ?   ??? GlobalExceptionFilter.cs       # Global exception handling
?   ?   ??? ResultActionFilter.cs          # Result pattern action filter
?   ?   ??? ValidationBehavior.cs          # MediatR validation pipeline
?   ?   ??? UserContext.cs                 # HTTP context user extraction
?   ??? appsettings.json                   # Configuration
?   ??? catalog.*.json                     # Error message catalogs
??? Domain/                                 # Domain Layer
?   ??? Command/v1/                        # CQRS Commands
?   ??? Query/v1/                          # CQRS Queries
?   ??? Entities/v1/                       # Domain entities
?   ??? Enum/v1/                           # Domain enumerations
?   ??? Interfaces/v1/                     # Domain interfaces
?   ??? Models/v1/                         # Domain models
?   ??? RequestDTO/v1/                     # Request DTOs
??? Infrastructure.Data/                    # Data Access Layer
?   ??? Context/                           # DbContext
?   ??? Migrations/                        # EF Core Migrations
?   ??? Postgres/                          # Data Sources (Repositories)
?   ??? Shared/                            # Shared data infrastructure
??? Infrastructure.Service/                 # External Services Layer
??? CrossCutting.Configuration/            # Cross-cutting configurations
??? CrossCutting.Exceptions/               # Exception handling & Result pattern
??? Tests/                                 # Unit/Integration tests
```

## Architectural Patterns

### 1. Clean Architecture
- **Domain Layer**: Contains business logic, entities, and domain interfaces
- **Infrastructure Layer**: Implements data access and external service integrations
- **API Layer**: HTTP endpoints, controllers, and presentation logic
- **Cross-Cutting Concerns**: Shared functionality across layers

### 2. CQRS (Command Query Responsibility Segregation)
- **Commands**: Write operations (Create, Update, Delete)
- **Queries**: Read operations (Search, Get)
- **Handlers**: Implement `IRequestHandler<TRequest, TResponse>`
- **Validators**: FluentValidation validators for each command/query

### 3. Result Pattern
All operations return `Result<T>` or `Result` instead of throwing exceptions:

```csharp
public class Result<T>
{
    public T Data { get; }
    public List<Error> Errors { get; set; }
    public List<Warning> Warnings { get; set; }
    public bool IsSuccess => Errors.Count == 0;
}
```

### 4. MediatR Pipeline
- **ValidationBehavior**: Validates requests before handler execution
- Registered globally in `PipelineExtensions.cs`

## Entity Framework Core Best Practices

### DbContext Configuration

#### 1. DbContext Setup (`AppDbContext.cs`)
```csharp
public sealed class AppDbContext : DbContext
{
    private readonly IUserContext _userContext;

    public AppDbContext(
        DbContextOptions<AppDbContext> options,
        IUserContext userContext
    ) : base(options)
    {
        _userContext = userContext;
    }
}
```

**Best Practices:**
- Use `sealed` keyword for DbContext to improve performance
- Inject dependencies via constructor (e.g., `IUserContext` for multi-tenancy)
- Always use strongly-typed `DbContextOptions<TContext>`

#### 2. Entity Configuration (`OnModelCreating`)

**Relationship Configuration:**
```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);
    
    // One-to-Many: User has many Transactions
    modelBuilder.Entity<User>()
        .HasMany(u => u.Transactions)
        .WithOne(t => t.User)
        .HasForeignKey(t => t.UserId)
        .OnDelete(DeleteBehavior.Cascade);

    // One-to-One: Transaction has one Payment
    modelBuilder.Entity<Transaction>()
        .HasOne(t => t.Payment)
        .WithOne(t => t.Transaction)
        .HasForeignKey<Payment>(p => p.TransactionId)
        .OnDelete(DeleteBehavior.Cascade);
}
```

**Best Practices:**
- Always call `base.OnModelCreating(modelBuilder)` first
- Use Fluent API for complex configurations instead of Data Annotations
- Explicitly configure delete behaviors (`Cascade`, `Restrict`, `SetNull`)
- Configure foreign key properties explicitly

#### 3. Global Query Filters (Multi-tenancy)
```csharp
modelBuilder.Entity<Transaction>()
    .HasQueryFilter(t => t.UserId.Equals(_userContext.UserId));
```

**Best Practices:**
- Use for soft delete patterns or multi-tenant data isolation
- Be aware filters apply to all queries (use `IgnoreQueryFilters()` when needed)
- Inject context services for dynamic filtering

#### 4. Convention Configuration (`ConfigureConventions`)
```csharp
protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
{
    base.ConfigureConventions(configurationBuilder);

    // Enum to string conversion
    configurationBuilder
        .Properties<TransactionEnum>()
        .HaveConversion<string>();

    configurationBuilder
        .Properties<PaymentMethodEnum>()
        .HaveConversion<string>();
}
```

**Best Practices:**
- Store enums as strings for better database readability
- Configure global conventions for consistent behavior
- Use for string length defaults, precision, etc.

#### 5. Default Values
```csharp
modelBuilder.Entity<Payment>()
    .Property(p => p.Currency)
    .HasDefaultValue("BRL");
```

**Best Practices:**
- Set database-level defaults when applicable
- Use `HasDefaultValueSql()` for database functions (e.g., `GETDATE()`)

### Entity Design

#### Domain Entities
```csharp
public sealed record Transaction
{
    [Key]
    public Guid Id { get; set; }
    public TransactionEnum Type { get; set; }
    public Guid UserId { get; set; }
    public required string Description { get; set; }
    public DateOnly Date { get; set; }
    public Payment? Payment { get; set; }  // Navigation property
    public User? User { get; set; }         // Navigation property
}
```

**Best Practices:**
- Use `record` types for entities when immutability is desired
- Use `Guid` for primary keys for distributed systems
- Use `required` keyword (C# 11+) for mandatory properties
- Nullable reference types enabled (`#nullable enable` in Domain project)
- Use `DateOnly` and `TimeOnly` for date/time fields when appropriate
- Mark navigation properties as nullable

### Data Access Layer (DataSource Pattern)

#### DataSource Base Class
```csharp
public class DataSourceBase
{
    protected async Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
    {
        try
        {
            return await operation();
        }
        catch (Exception)
        {
            throw new DatasourceException(ErrorCatalog.DatasourceUnexpected);
        }
    }
}
```

**Best Practices:**
- Centralize exception handling in base class
- Convert infrastructure exceptions to domain exceptions
- Use async/await consistently

#### DataSource Implementation
```csharp
public class TransactionDataSource : DataSourceBase, ITransactionDataSource
{
    private readonly AppDbContext _context;
    private readonly IUserContext _userContext;

    public TransactionDataSource(AppDbContext appContext, IUserContext userContext)
        : base()
    {
        _context = appContext;
        _userContext = userContext;
    }

    public async Task<Transaction> CreateTransactionAsync(Transaction transaction)
    {
        return await ExecuteAsync(async () =>
        {
            transaction.UserId = (Guid)_userContext.UserId;
            var entry = await _context.Transactions.AddAsync(transaction);
            await _context.SaveChangesAsync();
            return entry.Entity;
        });
    }

    public async Task<IEnumerable<Transaction>> SearchTransactionsAsync()
    {
        return await ExecuteAsync(async () =>
        {
            return await _context.Transactions
                .Include(t => t.Payment.BankInfo)  // Eager loading
                .AsNoTracking()                     // Read-only queries
                .ToListAsync();
        });
    }

    public async Task<bool> UpdateTransactionAsync(Guid id, Transaction transactionCommand)
    {
        return await ExecuteAsync(async () =>
        {
            var entry = await _context.Transactions
                .Include(t => t.Payment.BankInfo)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (entry is null) return false;

            // Update properties
            entry.Type = transactionCommand.Type;
            entry.Description = transactionCommand.Description;
            
            await _context.SaveChangesAsync();
            return true;
        });
    }

    public async Task<bool> DeleteTransactionAsync(Guid id)
    {
        await ExecuteAsync(() => _context.Transactions
            .Where(t => t.Id.Equals(id))
            .Include(t => t.Payment.BankInfo)
            .ExecuteDeleteAsync()  // Bulk delete (EF Core 7+)
        );
        return true;
    }
}
```

**Best Practices:**
- Use `Include()` for eager loading related entities
- Use `AsNoTracking()` for read-only queries (better performance)
- Use `ExecuteDeleteAsync()` for efficient bulk deletes (EF Core 7+)
- Load entities first for updates (change tracking)
- Always use async methods (`ToListAsync()`, `FirstOrDefaultAsync()`, etc.)
- Inject `IUserContext` for user-scoped operations

### Query Optimization

**Filtering:**
```csharp
var query = _context.Transactions
    .Include(t => t.Payment.BankInfo)
    .AsNoTracking()
    .AsQueryable();

if (!filters.Type.Equals(TransactionEnum.None))
{
    query = query.Where(t => t.Type == filters.Type);
}

var list = await query.ToListAsync();
```

**Best Practices:**
- Build queries incrementally with `IQueryable<T>`
- Filter before materializing (`ToListAsync()`)
- Use indexed columns in WHERE clauses
- Project to DTOs when not all properties are needed

### Migration Best Practices

```csharp
public partial class AddRole : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Role",
            table: "User",
            type: "integer",
            nullable: false,
            defaultValue: 0);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Role", table: "User");
    }
}
```

**Best Practices:**
- Always provide both `Up` and `Down` methods
- Use default values when adding non-nullable columns
- Review generated migrations before applying
- Never modify applied migrations
- Use meaningful migration names

### Database Configuration

```csharp
public static IServiceCollection AddDatabase(
    this IServiceCollection services, 
    IConfiguration configuration)
{
    var appSettings = configuration.Get<AppSettings>();
    var postgresConn = appSettings.DatabaseConnections
        .FirstOrDefault(x => x.DatabaseType == "Postgres")
        ?.ConnectionString;

    if (string.IsNullOrWhiteSpace(postgresConn))
    {
        throw new InvalidOperationException(
            "Postgres connection string not found in AppSettings.");
    }

    services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(postgresConn)
    );

    return services;
}
```

**Best Practices:**
- Register DbContext with DI container
- Use scoped lifetime (default for DbContext)
- Validate configuration at startup
- Use connection pooling (enabled by default)

## CQRS Pattern Implementation

### Commands (Write Operations)

**Command:**
```csharp
public class CreateTransactionCommand : IResultRequest<CreateTransactionResponse>
{
    public required string Description { get; set; }
    public DateOnly Date { get; set; }
    public TransactionEnum Type { get; set; }
    public PaymentCommand Payment { get; set; }
}
```

**Handler:**
```csharp
public class CreateTransactionHandler 
    : IResultHandler<CreateTransactionCommand, CreateTransactionResponse>
{
    private readonly ITransactionDataSource _dataSource;

    public CreateTransactionHandler(ITransactionDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<Result<CreateTransactionResponse>> Handle(
        CreateTransactionCommand request,
        CancellationToken cancellationToken)
    {
        var transaction = await _dataSource.CreateTransactionAsync(
            MapTransaction(request));

        if (transaction is null)
        {
            return Result<CreateTransactionResponse>.Failure(
                Error.Custom(HttpStatusCode.UnprocessableEntity, 
                    ErrorCatalog.UnprocessableEntity));
        }

        return Result<CreateTransactionResponse>.Success(
            (CreateTransactionResponse)transaction);
    }

    private Transaction MapTransaction(CreateTransactionCommand request) =>
        new()
        {
            Description = request.Description,
            Date = request.Date,
            Type = request.Type,
            Payment = new()
            {
                Amount = request.Payment.Amount,
                Method = request.Payment.Method
            }
        };
}
```

**Validator:**
```csharp
public class CreateTransactionValidator : AbstractValidator<CreateTransactionCommand>
{
    public CreateTransactionValidator()
    {
        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(250).WithMessage("Description must not exceed 250 characters.");

        RuleFor(x => x.Date)
            .NotEmpty().WithMessage("Date is required.");
    }
}
```

### Queries (Read Operations)

**Query:**
```csharp
public class SearchTransactionsQuery : IResultRequest<IEnumerable<SearchTransactionsResponse>>
{
    public TransactionEnum Type { get; set; }
    public PaymentMethodEnum PaymentType { get; set; }
}
```

**Handler:**
```csharp
public class SearchTransactionsHandler 
    : IResultHandler<SearchTransactionsQuery, IEnumerable<SearchTransactionsResponse>>
{
    private readonly ITransactionDataSource _dataSource;

    public async Task<Result<IEnumerable<SearchTransactionsResponse>>> Handle(
        SearchTransactionsQuery request,
        CancellationToken cancellationToken)
    {
        var filters = new TransactionFilters
        {
            Type = request.Type,
            PaymentType = request.PaymentType
        };

        var transactions = await _dataSource.SearchTransactionsAsync(filters);
        var response = transactions.Select(t => (SearchTransactionsResponse)t);

        return Result<IEnumerable<SearchTransactionsResponse>>.Success(response);
    }
}
```

**Best Practices:**
- Use `IResultRequest<T>` interface for commands/queries
- Implement `IResultHandler<TRequest, TResponse>` for handlers
- Keep handlers thin - delegate to domain services or data sources
- Use AutoMapper or manual mapping for DTOs
- Return Result pattern for consistent error handling
- Use CancellationToken for async operations

## API Controllers

### Base Controller
```csharp
[ApiController]
public class BaseController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IErrorMessageProvider _errorMessageProvider;

    protected async Task<IActionResult> SendResultAsync<T>(
        IRequest<Result<T>> request, 
        HttpStatusCode statusCode)
    {
        var result = await _mediator.Send(request);

        if (!result.IsSuccess)
        {
            var firstError = result.Errors.FirstOrDefault();
            return StatusCode((int)firstError.Code, result);
        }

        return StatusCode((int)statusCode, result);
    }
}
```

### Controller Implementation
```csharp
[Route("api/transactions")]
[ApiController]
[Authorize(Policy = Policies.UserOrAdmin)]
public class TransactionController : BaseController
{
    public TransactionController(
        IMediator mediator,
        IErrorMessageProvider errorMessageProvider
    ) : base(mediator, errorMessageProvider)
    { }

    [HttpPost]
    [ProducesResponseType(typeof(CreateTransactionResponse), (int)HttpStatusCode.Created)]
    public async Task<IActionResult> CreateTransaction(
        [FromBody] CreateTransactionCommand input) =>
        await SendResultAsync(input, HttpStatusCode.Created);

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<SearchTransactionsResponse>), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> SearchTransaction(
        [FromQuery] SearchTransactionsQuery input) =>
        await SendResultAsync(input, HttpStatusCode.OK);

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(Unit), (int)HttpStatusCode.Accepted)]
    public async Task<IActionResult> UpdateTransaction(
        [FromRoute] Guid id, 
        [FromBody] UpdateTransactionCommand input)
    {
        input.Id = id;
        return await SendResultAsync(input, HttpStatusCode.Accepted);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(Unit), (int)HttpStatusCode.Accepted)]
    public async Task<IActionResult> DeleteTransaction(
        [FromRoute] DeleteTransactionCommand input) =>
        await SendResultAsync(input, HttpStatusCode.Accepted);
}
```

**Best Practices:**
- Inherit from `BaseController`
- Use attribute routing (`[Route]`, `[HttpGet]`, etc.)
- Use `[FromBody]`, `[FromQuery]`, `[FromRoute]` explicitly
- Document responses with `[ProducesResponseType]`
- Use policy-based authorization
- Return appropriate HTTP status codes

## Authentication & Authorization

### JWT Configuration
```csharp
public static IServiceCollection AddAuthentication(
    this IServiceCollection services, 
    IConfiguration builder)
{
    var appSettings = builder.Get<AppSettings>();
    
    services.AddAuthentication(opt =>
    {
        opt.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        opt.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = appSettings.JwtConfig.Issuer,
            ValidAudience = appSettings.JwtConfig.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(appSettings.JwtConfig.SecretKey)),
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.Zero
        };
    });

    return services;
}
```

### Authorization Policies
```csharp
services.AddAuthorization(opt =>
{
    opt.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    opt.AddPolicy(Policies.Admin, 
        policy => policy.RequireRole(nameof(RoleEnum.Admin)));
    
    opt.AddPolicy(Policies.User, 
        policy => policy.RequireRole(nameof(RoleEnum.User)));
    
    opt.AddPolicy(Policies.UserOrAdmin, 
        policy => policy.RequireRole(
            nameof(RoleEnum.User), 
            nameof(RoleEnum.Admin)));
});
```

### User Context Extraction
```csharp
public sealed class UserContext : IUserContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public Guid? UserId =>
        Guid.Parse(User?.FindFirstValue(ClaimTypes.NameIdentifier));

    public string? Email =>
        User?.FindFirstValue(ClaimTypes.Email);

    public string Username =>
        User?.FindFirstValue(ClaimTypes.Name);
}
```

**Best Practices:**
- Use policy-based authorization over role checks
- Set fallback policy to require authentication
- Extract user context from JWT claims
- Use `IHttpContextAccessor` for scoped context
- Set `ClockSkew = TimeSpan.Zero` for precise token expiration

## Dependency Injection

### Service Registration Pattern
All services are registered via extension methods in `Api/Infrastructure/Extensions/`:

```csharp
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
```

### Extension Method Examples

**MediatR Registration:**
```csharp
public static IServiceCollection AddMediatRHandlers(this IServiceCollection services)
{
    services.AddMediatR(cfg =>
    {
        cfg.RegisterServicesFromAssemblies(
            typeof(CreateTransactionHandler).Assembly,
            typeof(SearchTransactionsHandler).Assembly
        );
    });
    return services;
}
```

**Pipeline Behaviors:**
```csharp
public static IServiceCollection AddPipelineBehaviors(this IServiceCollection services)
{
    services.AddTransient(
        typeof(IPipelineBehavior<,>), 
        typeof(ValidationBehavior<,>));
    return services;
}
```

**Data Sources:**
```csharp
public static IServiceCollection AddDataSources(this IServiceCollection services)
{
    services.AddScoped<ITransactionDataSource, TransactionDataSource>();
    services.AddScoped<IForecastDataSource, ForecastDataSource>();
    services.AddScoped<IAuthDataSource, AuthDataSource>();
    return services;
}
```

**Best Practices:**
- Use extension methods for service registration
- Group related services together
- Use appropriate lifetimes (Singleton, Scoped, Transient)
- Register interfaces, not implementations
- Chain extension methods for fluent configuration

## Error Handling

### Global Exception Filter
```csharp
public class GlobalExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var error = context.Exception switch
        {
            ValidationException => Error.BadRequest(),
            UnauthorizedAccessException => Error.Unauthorized(),
            _ => Error.InternalServerError()
        };

        var result = Result<object>.Failure(new List<Error> { error });
        context.Result = new ObjectResult(result) 
        { 
            StatusCode = (int)error.Code 
        };
    }
}
```

### Validation Pipeline
```csharp
public class ValidationBehavior<TRequest, TResponse> 
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public async Task<TResponse> Handle(
        TRequest request, 
        RequestHandlerDelegate<TResponse> next, 
        CancellationToken cancellationToken)
    {
        var context = new ValidationContext<TRequest>(request);
        var validationResults = await Task.WhenAll(
            _validators.Select(v => v.ValidateAsync(context, cancellationToken)));
        
        var failures = validationResults
            .SelectMany(r => r.Errors)
            .Where(f => f != null)
            .ToList();

        if (failures.Count != 0)
        {
            throw new ValidationException(failures);
        }

        return await next(cancellationToken);
    }
}
```

### Error Message Provider
```csharp
public interface IErrorMessageProvider
{
    string GetMessage(string errorCode);
}

// Loads from catalog.pt-br.json or catalog.en-us.json
public class ErrorMessageProvider : IErrorMessageProvider
{
    private readonly Dictionary<string, string> _messages;

    public ErrorMessageProvider(string catalogFile)
    {
        // Load messages from JSON catalog
    }

    public string GetMessage(string errorCode) => 
        _messages.TryGetValue(errorCode, out var message) 
            ? message 
            : errorCode;
}
```

**Best Practices:**
- Use global exception filters for unhandled exceptions
- Use validation pipeline for request validation
- Return Result pattern instead of throwing exceptions
- Localize error messages using catalogs
- Log exceptions before converting to user-friendly messages

## Configuration

### appsettings.json Structure
```json
{
    "DatabaseConnections": [
        {
            "DatabaseType": "Postgres",
            "ConnectionName": "Transaction",
            "ConnectionString": "Host=postgres; Database=minha_db; Username=usuario; Password=senha"
        }
    ],
    "Security": {
        "Iterations": 350000,
        "KeySize": 64
    },
    "JwtConfig": {
        "Issuer": "https://localhost:5000/",
        "Audience": "https://localhost:5000/",
        "SecretKey": "My-Secret-Key-123-...",
        "ExpirationInMinutes": 60,
        "RefreshTokenExpirationInDays": 7
    }
}
```

**Best Practices:**
- Use strongly-typed configuration classes
- Validate configuration at startup
- Use environment variables for sensitive data
- Override settings per environment (appsettings.Development.json)

## Coding Standards

### Naming Conventions
- **Namespaces**: `Wallet.Organization.{Layer}.{Feature}.v{Version}`
- **Entities**: PascalCase (e.g., `Transaction`, `Payment`)
- **Interfaces**: PascalCase with `I` prefix (e.g., `ITransactionDataSource`)
- **Private fields**: camelCase with `_` prefix (e.g., `_context`)
- **Properties**: PascalCase (e.g., `UserId`, `Description`)

### Async/Await
- Always use async methods for I/O operations
- Suffix async methods with `Async`
- Use `ConfigureAwait(false)` in library code (not controllers)
- Pass `CancellationToken` to all async methods

### Nullable Reference Types
- Enable nullable reference types in Domain project
- Use `?` for nullable properties
- Use `required` keyword for mandatory properties
- Use `!` null-forgiving operator sparingly

### Records vs Classes
- Use `record` for immutable DTOs and value objects
- Use `class` for entities with identity
- Use `sealed` keyword when inheritance is not needed

## Testing Considerations

### Unit Testing
- Test handlers independently from infrastructure
- Mock `IDataSource` interfaces
- Test validation logic with FluentValidation
- Use `Result.IsSuccess` to assert outcomes

### Integration Testing
- Use in-memory database or test containers
- Test complete request/response flow
- Verify database state after operations
- Test authorization policies

## Common Patterns to Follow

1. **Always use Result Pattern** instead of throwing exceptions in business logic
2. **Use CQRS** - separate read and write models
3. **Inject IUserContext** for user-scoped operations
4. **Use AsNoTracking()** for read-only queries
5. **Validate with FluentValidation** in MediatR pipeline
6. **Use extension methods** for service registration
7. **Use policy-based authorization** over role checks
8. **Use Guid** for primary keys
9. **Use DateOnly/TimeOnly** for date/time fields when appropriate
10. **Always use async/await** for database operations

## Version Control

- Use versioned folders (v1, v2) for commands, queries, and entities
- Keep backward compatibility when possible
- Document breaking changes in migration notes

## Security Best Practices

- Never log sensitive data (passwords, tokens)
- Use password hashing with salt (configured in Security settings)
- Validate JWT tokens properly
- Use HTTPS in production
- Implement rate limiting for authentication endpoints
- Use environment variables for secrets in production

## Performance Optimization

1. **Database Queries:**
   - Use `AsNoTracking()` for read-only operations
   - Use eager loading (`Include`) only when needed
   - Use projection (`.Select()`) to load only required fields
   - Create indexes on frequently queried columns

2. **Caching:**
   - Consider caching for read-heavy operations
   - Use distributed cache for scalability

3. **API:**
   - Use pagination for list endpoints
   - Implement response compression
   - Use API versioning for breaking changes

## When Creating New Features

1. **Create Command/Query** in `Domain/{Command|Query}/v1/{FeatureName}/`
2. **Create Handler** implementing `IResultHandler<TRequest, TResponse>`
3. **Create Validator** using FluentValidation
4. **Create Response DTO** if needed
5. **Update DataSource** interface and implementation
6. **Add Controller Action** in appropriate controller
7. **Register services** in DI extensions if needed
8. **Update DbContext** if new entities are added
9. **Create migration** for database changes
10. **Add tests** for the new feature

## Additional Notes

- This project uses PostgreSQL as the primary database
- All database operations should be async
- Use `sealed` keyword where appropriate for performance
- Follow versioning strategy (v1, v2) for API evolution
- Keep domain logic in Domain layer, not in controllers or data sources
- Use explicit loading for complex navigation properties
- Always handle null reference cases
- Use pattern matching where appropriate (C# 12 features)
