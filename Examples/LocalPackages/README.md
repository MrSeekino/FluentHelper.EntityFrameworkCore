# LocalPackages

Local NuGet feed used by the examples (see `nuget.config`), to try a version of FluentHelper.EntityFrameworkCore
that has not been published on nuget.org yet.

From the repository root:

```
dotnet pack Sources -c Release -o Examples/LocalPackages
```

The examples restore their packages in `Examples/.nuget/packages` instead of the user-wide NuGet cache:
after packing again the same version, delete that folder so the new packages are used.

The `.nupkg` files in this folder are ignored by git.
