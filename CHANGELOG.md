# Changelog

All notable changes to this project are documented in this file.

## [11.0.0] - 2026-12-22

### Breaking changes

- **`IDbContext.QueryRaw<T>` has been renamed to `FromSqlRaw<T>`**, to match the EntityFrameworkCore naming
  (`FromSqlRaw`/`FromSql` return entities of the model, `SqlQueryRaw`/`SqlQuery` return any type).
  Parameters and behaviour are unchanged: replace `dbContext.QueryRaw<T>(...)` with `dbContext.FromSqlRaw<T>(...)`.
- The packages target **.NET 11 only** (`net11.0`) and depend on EntityFrameworkCore 11 (and Npgsql 11 for the PostgreSql provider).
  Applications still on .NET 10 must keep using the 10.x packages.

### Added

- Support for EntityFrameworkCore migrations:
  - `EfDbDesignTimeContextFactory`, base class to let the `dotnet ef` tools create the context (`dotnet ef migrations add ... --context EfDbModel`).
  - `WithMigrationsAssemblyOf<T>()` / `WithMigrationsAssembly(Assembly)` on `EfDbConfigBuilder`, working with every relational provider.
  - `Migrate`, `MigrateAsync`, `GetPendingMigrations(Async)` and `GetAppliedMigrations(Async)` extension methods on `IDbContext`.
- Interpolated sql methods on `IDbContext`, where the interpolated values are sent as database parameters (safe from sql injection):
  `FromSql<T>(FormattableString)`, `SqlQuery<T>(FormattableString)`, `ExecuteSql(FormattableString)`, `ExecuteSqlAsync(FormattableString)`.
- `SqlQueryRaw<T>` on `IDbContext`, to read types not mapped in the model (dtos, scalar values) with a raw sql query.
- The new sql methods throw `NotSupportedException` in the InMemory provider, like the existing raw sql methods.
- `ExecuteInTransaction` / `ExecuteInTransactionAsync` on `IDbContext`, with overloads returning a value: they run an operation in a transaction
  using the execution strategy of the provider, so they work with `EnableRetryOnFailure` (where `BeginTransaction` is not allowed).
  Pending changes are saved and committed at the end, the transaction is rolled back if the operation throws,
  and the whole operation is executed again after a transient failure. Supported by the InMemory provider too.
- `WithConventions(Action<ModelConfigurationBuilder>)` on `EfDbConfigBuilder`, to configure conventions for the whole model
  (e.g. a default max length for every string or a precision for every decimal).
- `WithModelConfiguration(Action<ModelBuilder>)` on `EfDbConfigBuilder`, to configure the model after the mappings
  (e.g. a default schema, sequences, database functions, or overriding a mapping).
- Support for disconnected entities (e.g. received by an api) on `IDbContext`: `Update`/`UpdateRange`, `Attach`/`AttachRange`, `Entry`,
  `Find` and `FindAsync` (with a single key value or with the values of a composite key, plus a `CancellationToken`).
- The InMemory provider supports them too (except `Entry`), finding the key like EntityFramework (a property named `Id` or `<TypeName>Id`)
  or with a key selector: `AddMemoryContextSupportTo(initialData, e => e.Code)`, `e => (e.OrderId, e.LineNumber)` for composite keys.
  `Remove` accepts disconnected entities too, matched by key.
- Health check for ASP.NET Core and the hosted services: `services.AddHealthChecks().AddFluentDbContextCheck()` verifies that the database
  of the registered `IDbContext` can be reached, with optional name, failure status, tags and a custom test query.
  The `FluentHelper.EntityFrameworkCore` package now depends on `Microsoft.Extensions.Diagnostics.HealthChecks`.
- Debug symbols (`.snupkg`, published on the nuget.org symbol server) and Source Link for all the packages:
  enabling the NuGet.org symbol server in Visual Studio (and disabling "Just My Code") the debugger can step into the library code, downloaded from GitHub.
- The packages include a readme with a quick start and the documentation of the features, and the release notes of their version taken from this changelog.

### Changed

- `IDbContext` has new members (`FromSql`, `SqlQuery`, `SqlQueryRaw`, `ExecuteSql`, `ExecuteSqlAsync`, `ExecuteInTransaction`, `ExecuteInTransactionAsync`,
  `Update`, `UpdateRange`, `Attach`, `AttachRange`, `Entry`, `Find`, `FindAsync`)
  and `IDbConfig` has new members (`MigrationsAssembly`, `ConventionsConfiguration`, `ModelConfiguration`).
  Nothing changes for code using the library; only custom implementations of these interfaces (other than mocks) must implement the new members.
- EntityFrameworkCore messages logged through `ILogger` use a constant message template (`{Message}`) and now include the EF `EventId`.
  The text of the messages is unchanged.
- `EfDbModel` is now public (needed by the migrations), with an internal constructor.
- `EfDbMap.SetModelBuilder` accepts a new `ModelBuilder`, so the same maps can be applied again when EntityFrameworkCore builds the model again;
  setting the same `ModelBuilder` twice still throws.
- The examples reference the published NuGet packages instead of the source projects, and include a PostgreSql migration and a `docker-compose.yml`.
  The solutions use the `.slnx` format.

### Fixed

- The `FluentHelper.EntityFrameworkCore` assembly declared version 10.0.0.0 regardless of the package version.
- `IsTransactionOpen()` always returned false in the InMemory provider.
- InMemory provider transactions: a rollback without `SaveChanges` removed all the data, and after more `SaveChanges` it undid only the last one.
  The rollback now restores the data as it was when the transaction began.
- `SaveChanges()` / `SaveChangesAsync()` of the InMemory provider always returned 0: they now return the number of saved items, like EntityFramework.
- EntityFrameworkCore cached a single model for the `EfDbModel` type: with more configurations in the same process (e.g. different mapping assemblies)
  every context used the model of the first one. Now each configuration has its own model.

## [10.0.0] - 2026-01-27

- Upgraded .NET to version 10
- Upgraded EntityFrameworkCore to version 10
- Removed support for savepoints
- Added support to warnings configurations
- Added support to detailed errors
- Slightly refactored the code

## [8.0.3] - 2025-03-17

- Upgraded packages to the latest v8 available

## [8.0.2] - 2024-09-06

- Added method to configure sensitive data logging separately from the log action

## [8.0.1] - 2024-09-04

- Upgraded NuGet dependencies
- Updated the log action to use an internal log as default logger when an action is not provided

## [8.0.0] - 2024-02-26

- Upgraded to .NET 8
- Added `GetConnectionString` method
- Added comments on classes and methods to help users
- Added support to opt out of `NonVirtualNavigations` when using lazy loading proxies

## [7.0.1] - 2024-02-09

- Upgraded external dependencies to fix some external vulnerabilities

## [7.0.0] - 2023-10-12

- Version numbering matching the EntityFrameworkCore version
- Changed some accessors of classes, fields, properties and thrown exceptions
- Replaced Moq library with NSubstitute
- Added async methods
- Replaced the "ForTesting" project with a custom InMemory provider
- Added support to new methods available in EntityFrameworkCore 7

## [1.7.2] - 2023-07-01

- License changed to MIT

## [1.7.1] - 2023-06-13

- Fixed a bug that prevented `EnableSensitiveLogging` from being turned off properly

## [1.7.0] - 2023-05-08

- Upgraded EntityFrameworkCore to 7.0
- DbContext is now initialized using dependency injection
- Separated the Sql provider from the Core package
- Added support to PostgreSql provider
- Added support to the new `ExecuteUpdate` and `ExecuteDelete` from EntityFrameworkCore 7

## [1.6.0] - 2023-03-04

- Slight change to the logging function: removed filterability and added `LogLevel`, `EventId` and `Message` to the parameters
- Renamed some functions so that all configuration functions use the "With" prefix

## [1.5.0] - 2023-03-02

- Upgraded to .NET 6 (the release was published later than the actual change)

## [1.4.0] - 2022-03-12

- Refactored code to allow proper unit tests

## [1.3.1] - 2022-02-27

No release notes.

[11.0.0]: https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/releases/tag/11.0.0
[10.0.0]: https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/releases/tag/10.0.0
[8.0.3]: https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/releases/tag/8.0.3
[8.0.2]: https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/releases/tag/8.0.2
[8.0.1]: https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/releases/tag/8.0.1
[8.0.0]: https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/releases/tag/8.0.0
[7.0.1]: https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/releases/tag/7.0.1
[7.0.0]: https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/releases/tag/7.0.0
[1.7.2]: https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/releases/tag/1.7.2
[1.7.1]: https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/releases/tag/1.7.1
[1.7.0]: https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/releases/tag/1.7.0
[1.6.0]: https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/releases/tag/1.6.0
[1.5.0]: https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/releases/tag/1.5.0
[1.4.0]: https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/releases/tag/1.4.0
[1.3.1]: https://github.com/MrSeekino/FluentHelper.EntityFrameworkCore/releases/tag/1.3.1
