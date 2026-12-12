Add a migration (from backend/):

    dotnet tool restore
    dotnet ef migrations add <Name> -p src/ComMP.Infrastructure -s src/ComMP.Infrastructure -o Persistence/Migrations

Apply it with the owner role: `dotnet run --project src/ComMP.Api --launch-profile af -- migrate`.
