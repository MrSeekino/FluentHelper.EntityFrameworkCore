# FluentHelper.EntityFrameworkCore

FluentHelper.EntityFrameworkCore is an extension for Code-first EntityFrameworkCore's projects

They provide some simple interfaces and methods that allows you to make mappings using EF FluentApi and to generate a context with some default useful methods already defined.

### Build & Tests Status
![Build & Tests](https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/actions/workflows/dotnet.yml/badge.svg)

### SonarCloud Scan
[![SonarCloud](https://sonarcloud.io/images/project_badges/sonarcloud-white.svg)](https://sonarcloud.io/project/overview?id=MrSeekino_FluentHelper.EntityFrameworkCore)

## Latest Version
The best and quickest way to get the latest release of EntityFramework.FluentHelper is to add it to your project using 
NuGet (https://www.nuget.org/packages/FluentHelper.EntityFrameworkCore)

Alternatively binaries can be builded by opening "FluentHelper.EntityFrameworkCore.sln" available in current repository under [Sources](https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/tree/master/Sources) folder

## Bug Reports
If you find any bugs, please report them using the [GitHub issue tracker](https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/issues) with as much details as you can.

## Licenses
This software is distributed under the terms of the [MIT License](LICENSE).

## Examples
Example projects that uses FluentHelper.EntityFrameworkCore can be found under the [Examples](https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/tree/master/Examples) folder in current repository.

The examples reference the published NuGet packages, like any application using the library. The version is set once in `Examples/Directory.Packages.props` (`FluentHelperVersion`).

To run them against a version that is not published yet, pack the sources into the local feed of the examples and build them as usual:
```
dotnet pack Sources -c Release -o Examples/LocalPackages
dotnet build Examples/FluentHelper.EntityFrameworkCore.Example.sln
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