# FluentHelper.EntityFrameworkCore

FluentHelper.EntityFrameworkCore is an extension for code-first EntityFrameworkCore projects.

It provides some simple interfaces and methods that allow you to map each entity with the EF Fluent API in its own class,
and to get a context registered in dependency injection with the most useful methods already defined.

### Build & Tests Status
![Build & Tests](https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/actions/workflows/dotnet.yml/badge.svg)

### Examples Status
![Examples](https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/actions/workflows/examples.yml/badge.svg)

### SonarCloud Scan
[![SonarCloud](https://sonarcloud.io/images/project_badges/sonarcloud-white.svg)](https://sonarcloud.io/project/overview?id=MrSeekino_FluentHelper.EntityFrameworkCore)

## Packages
| Package | What it is for |
|---|---|
| [FluentHelper.EntityFrameworkCore](https://www.nuget.org/packages/FluentHelper.EntityFrameworkCore) | Core: mappings, context, configuration, migrations, health check |
| [FluentHelper.EntityFrameworkCore.SqlServer](https://www.nuget.org/packages/FluentHelper.EntityFrameworkCore.SqlServer) | SQL Server provider |
| [FluentHelper.EntityFrameworkCore.PostgreSql](https://www.nuget.org/packages/FluentHelper.EntityFrameworkCore.PostgreSql) | PostgreSQL provider (Npgsql) |
| [FluentHelper.EntityFrameworkCore.InMemory](https://www.nuget.org/packages/FluentHelper.EntityFrameworkCore.InMemory) | In-memory context for unit tests |

The packages target .NET 11 and EntityFrameworkCore 11. Applications on .NET 10 can use the 10.x packages.

## Latest Version
The best and quickest way to get the latest release of FluentHelper.EntityFrameworkCore is to add it to your project using
NuGet: install the package of your database provider, which brings the core package with it.
```
dotnet add package FluentHelper.EntityFrameworkCore.SqlServer
```

Alternatively the binaries can be built by opening `FluentHelper.EntityFrameworkCore.slnx`, available in the [Sources](Sources) folder of this repository.

## Getting started
**Map** each entity in its own class:
```csharp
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

    public async Task AddAsync(Customer customer, CancellationToken cancellationToken)
    {
        await dbContext.AddAsync(customer, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
```

The documentation of all the features (configuration, sql queries, transactions with retry, disconnected entities, health check,
unit tests with the InMemory provider, debugging) is in the [package readme](Sources/PackageReadme.md), the same shown on NuGet.

## Changelog
The changes of every version are listed in the [CHANGELOG](CHANGELOG.md).

## Bug Reports
If you find any bugs, please report them using the [GitHub issue tracker](https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/issues) with as much details as you can.

## Licenses
This software is distributed under the terms of the [MIT License](LICENSE).

## Examples
Example projects that use FluentHelper.EntityFrameworkCore can be found in the [Examples](Examples) folder of this repository.

The examples reference the published NuGet packages, like any application using the library. The version is set once in `Examples/Directory.Packages.props` (`FluentHelperVersion`).

To run them against a version that is not published yet, pack the sources into the local feed of the examples and build them as usual:
```
dotnet pack Sources -c Release -o Examples/LocalPackages
dotnet build Examples/FluentHelper.EntityFrameworkCore.Example.slnx
```
The examples use their own package cache (`Examples/.nuget/packages`): when packing again the same version, delete it to pick up the new packages.

## Migrations
EntityFrameworkCore migrations are supported, both with the `dotnet ef` tools and at runtime.

**1. Reference the tooling** in the project that will contain the migrations (it can be your application or a dedicated project):
```
dotnet add package Microsoft.EntityFrameworkCore.Design
```

**2. Add a design-time factory** to that project, configuring the context like you do in your application:
```csharp
public class MyDesignTimeContextFactory : EfDbDesignTimeContextFactory
{
    protected override void Configure(EfDbConfigBuilder dbConfigBuilder, string[] args)
    {
        dbConfigBuilder
            .WithSqlDbProvider("your connection string")   // or any other provider
            .WithMappingFromAssemblyOf<MyEntityMap>();
    }
}
```
Mappings are created with their parameterless constructor. Arguments passed after `--` (`dotnet ef migrations add Name -- arg`) are available in `args`.
If you don't specify a migrations assembly, the assembly containing the factory is used.

**3. Create the migrations** with the usual commands. The context to use is always `EfDbModel`:
```
dotnet ef migrations add InitialCreate --context EfDbModel
dotnet ef database update --context EfDbModel
```

**4. Tell the application where the migrations are** and, if you want, apply them at startup:
```csharp
services.AddFluentDbContext(dbConfigBuilder => dbConfigBuilder
    .WithSqlDbProvider(connectionString)
    .WithMappingFromAssemblyOf<MyEntityMap>()
    .WithMigrationsAssemblyOf<MyEntityMap>());   // any type of the assembly containing the migrations

// ...
IDbContext dbContext = serviceProvider.GetRequiredService<IDbContext>();
dbContext.Migrate();                       // or MigrateAsync()
dbContext.GetPendingMigrations();          // GetAppliedMigrations(), and the async versions
```

Migrations require a relational provider (SqlServer, PostgreSql). `WithMigrationsAssemblyOf` works with every provider, you don't need to use the provider specific `MigrationsAssembly` option.

A complete example (design-time factory plus generated PostgreSql migration, applied by the Runner project) can be found in the [Examples.Migrations](Examples/FluentHelper.EntityFrameworkCore.Examples.Migrations) project. 
Migrations are provider specific, so the ones of the example work with PostgreSql only. 
To try it, `docker compose up -d` in the [Examples](Examples) folder starts a PostgreSql database already configured for the Runner, which applies the migrations when it starts.
