# FluentHelper.EntityFrameworkCore

A helper for code-first EntityFrameworkCore projects: map each entity with the EF Fluent API in its own small class,
and get a context registered in dependency injection with the most useful operations already defined.

| Package | What it is for |
|---|---|
| [FluentHelper.EntityFrameworkCore](https://www.nuget.org/packages/FluentHelper.EntityFrameworkCore) | Core: mappings, context, configuration, migrations, health check |
| [FluentHelper.EntityFrameworkCore.SqlServer](https://www.nuget.org/packages/FluentHelper.EntityFrameworkCore.SqlServer) | SQL Server provider |
| [FluentHelper.EntityFrameworkCore.PostgreSql](https://www.nuget.org/packages/FluentHelper.EntityFrameworkCore.PostgreSql) | PostgreSQL provider (Npgsql) |
| [FluentHelper.EntityFrameworkCore.InMemory](https://www.nuget.org/packages/FluentHelper.EntityFrameworkCore.InMemory) | In-memory context for unit tests |

The packages target .NET 11 and EntityFrameworkCore 11. Applications on .NET 10 can use the 10.x packages.

## Quick start

Install the package of your database provider (it brings the core package with it):

```
dotnet add package FluentHelper.EntityFrameworkCore.SqlServer
```

**Map** each entity in its own class:

```csharp
public class Customer
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
}

public class CustomerMap : EfDbMap<Customer>
{
    public override void Map()
    {
        Entity.ToTable("Customers");
        Entity.HasKey(c => c.Id);
        Entity.Property(c => c.Name).HasMaxLength(100).IsRequired();
    }
}
```

**Register** the context: all the maps of the assembly are found automatically.

```csharp
services.AddFluentDbContext(db => db
    .WithSqlDbProvider(connectionString)
    .WithMappingFromAssemblyOf<CustomerMap>());
```

**Use** it by injecting `IDbContext`:

```csharp
public class CustomerService(IDbContext dbContext)
{
    public Task<List<Customer>> SearchAsync(string text, CancellationToken cancellationToken)
        => dbContext.QueryNoTracking<Customer>().Where(c => c.Name.Contains(text)).ToListAsync(cancellationToken);

    public Task<Customer?> GetAsync(Guid id, CancellationToken cancellationToken)
        => dbContext.FindAsync<Customer>(id, cancellationToken);

    public async Task AddAsync(Customer customer, CancellationToken cancellationToken)
    {
        await dbContext.AddAsync(customer, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
```

## Configuration

```csharp
services.AddFluentDbContext(db => db
    .WithPostgreSqlProvider(connectionString, npgsql => npgsql.EnableRetryOnFailure())
    .WithMappingFromAssemblyOf<CustomerMap>()
    .WithConventions(c => c.Properties<string>().HaveMaxLength(200))   // rules for the whole model
    .WithModelConfiguration(m => m.HasDefaultSchema("sales"))          // runs after the maps
    .WithLazyLoadingProxies()
    .WithLogAction((level, eventId, message) => Console.WriteLine(message)));
```

Without `WithLogAction` the EntityFrameworkCore messages are written to `ILogger`.
`WithDetailedErrors`, `WithSensitiveDataLogging`, `WithWarningsConfiguration` and `WithDbConfiguration` (any other `DbContextOptionsBuilder` option) are available too.

## SQL queries and bulk operations

The values interpolated in `FromSql`, `SqlQuery` and `ExecuteSql` are sent as database parameters, so they are safe from sql injection:

```csharp
List<Customer> customers = dbContext.FromSql<Customer>($"SELECT * FROM Customers WHERE Name = {name}").ToList();
int count = dbContext.SqlQuery<int>($"SELECT COUNT(*) AS Value FROM Customers").Single();   // also dtos, not only entities
dbContext.ExecuteSql($"UPDATE Customers SET Name = {name} WHERE Id = {id}");

dbContext.ExecuteUpdate<Customer>(c => c.Email == null, s => s.SetProperty(c => c.Email, "unknown"));
dbContext.ExecuteDelete<Customer>(c => c.Name == "");
```

`FromSqlRaw`, `SqlQueryRaw` and `ExecuteSqlRaw` accept a sql string with positional parameters.

## Transactions with retry

`ExecuteInTransaction` runs an operation in a transaction using the execution strategy of the provider, so it works with `EnableRetryOnFailure`.
The changes are saved and committed at the end, rolled back if the operation throws, and the whole operation runs again after a transient failure:

```csharp
dbContext.ExecuteInTransaction(ctx =>
{
    Customer customer = ctx.Query<Customer>().Single(c => c.Id == id);
    customer.Name = name;
    ctx.Add(new Customer { Id = Guid.NewGuid(), Name = "Second" });
});

int total = await dbContext.ExecuteInTransactionAsync(async (ctx, cancellationToken) => await ctx.Query<Customer>().CountAsync(cancellationToken));
```

## Disconnected entities

For entities received from outside the context, e.g. by an api:

```csharp
dbContext.Update(customerFromApi);          // all the properties are saved
dbContext.Attach(customer);                 // only the properties changed afterwards are saved
customer.Name = "New name";
dbContext.SaveChanges();

bool isModified = dbContext.Entry(customer).Property(c => c.Name).IsModified;
Customer? found = dbContext.Find<Customer>(id);
```

## Migrations

Add a design-time factory to the project containing the migrations (with `Microsoft.EntityFrameworkCore.Design`), then use the `dotnet ef` tools with `--context EfDbModel`:

```csharp
public class DesignTimeContextFactory : EfDbDesignTimeContextFactory
{
    protected override void Configure(EfDbConfigBuilder dbConfigBuilder, string[] args)
        => dbConfigBuilder.WithSqlDbProvider("your connection string").WithMappingFromAssemblyOf<CustomerMap>();
}
```

In the application, set where the migrations are and apply them if you want:

```csharp
services.AddFluentDbContext(db => db
    .WithSqlDbProvider(connectionString)
    .WithMappingFromAssemblyOf<CustomerMap>()
    .WithMigrationsAssemblyOf<DesignTimeContextFactory>());

await dbContext.MigrateAsync();
```

See the [migrations guide](https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore#migrations) for all the details.

## Health check

```csharp
services.AddHealthChecks().AddFluentDbContextCheck();
app.MapHealthChecks("/health");
```

Name, failure status, tags and a custom test query can be specified.

## Unit tests with the InMemory provider

`FluentHelper.EntityFrameworkCore.InMemory` replaces the database with in-memory lists, so code using `IDbContext` can be tested without a database:

```csharp
services.AddInMemoryContext();
InMemoryProviderExtensions.AddMemoryContextSupportTo<Customer>([new Customer { Id = id, Name = "Mario" }]);
```

Queries, add, update, remove, find, transactions and `ExecuteInTransaction` work on the in-memory data.
The key of an entity is a property named `Id` or `<TypeName>Id`, or it can be specified: `AddMemoryContextSupportTo(data, c => c.Code)`.
Sql methods and `Entry` are not supported.

## Debugging

The packages publish their symbols with Source Link: enable the *NuGet.org Symbol Server* in the Visual Studio debugging options
(and disable *Just My Code*) to step into the library code.

## Links

- [Source code and documentation](https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore)
- [Changelog](https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/blob/main/CHANGELOG.md)
- [Examples](https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/tree/main/Examples)
- [Issues](https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/issues)

Released under the [MIT License](https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/blob/main/LICENSE).
