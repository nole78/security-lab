using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Platform.Authoring.Domain;
using Platform.Authoring.Infrastructure.Persistence;

return await SeedAsync(args);

static async Task<int> SeedAsync(string[] arguments)
{
    var rawConnectionString = Environment.GetEnvironmentVariable("TEAM11_DEMO_POSTGRES");
    if (string.IsNullOrWhiteSpace(rawConnectionString))
    {
        Console.Error.WriteLine("Nedostaje TEAM11_DEMO_POSTGRES konfiguracija izolovane demo baze.");
        return 2;
    }

    var connection = new NpgsqlConnectionStringBuilder(rawConnectionString);

    if (connection.Host != "127.0.0.1" || connection.Port <= 0 ||
        string.IsNullOrWhiteSpace(connection.Username) ||
        connection.Database is not { } database || !database.StartsWith("team11_demo_", StringComparison.Ordinal) ||
        arguments.Length != 1)
    {
        Console.Error.WriteLine("Seed je dozvoljen samo u namenskoj loopback team11_demo_* bazi.");
        return 2;
    }

    var primaryOwnerId = Guid.Parse("22222222-2222-2222-2222-222222222201");
    var secondaryOwnerId = Guid.Parse("22222222-2222-2222-2222-222222222202");

    var drafts = new[]
    {
        Fixture(
            "11111111-1111-1111-1111-111111111101",
            primaryOwnerId,
            "33333333-3333-3333-3333-333333333301",
            "AUT-01 — Osnove bezbednih zaglavlja",
            "Proveriti osnovna HTTP bezbednosna zaglavlja i osnovni nacrt vežbe.",
            LabType.WebSecurity,
            "Draft",
            1,
            """[{"order":1,"title":"Pregled zaglavlja","instructions":"Proveriti odgovore servera i polise pristupa."}]"""),
        Fixture(
            "11111111-1111-1111-1111-111111111102",
            primaryOwnerId,
            "33333333-3333-3333-3333-333333333302",
            "AUT-01 — Analiza bezbednosnih zapisa",
            "Identifikovati sumnjive zahteve u primeru dnevnika i proveriti korake.",
            LabType.LogAnalysis,
            "Draft",
            2,
            """[{"order":1,"title":"Filtriranje dogaðaja","instructions":"Pronaæi neuspešne pokušaje pristupa."}]"""),
        Fixture(
            "11111111-1111-1111-1111-111111111103",
            secondaryOwnerId,
            "33333333-3333-3333-3333-333333333303",
            "AUT-06 — Nacrt drugog autora i koraka",
            "Proveriti rad sa drugim vlasnikom, verzijom i praznim ili popunjenim koracima.",
            LabType.ThreatModeling,
            "Draft",
            1,
            "[]")
    };

    var ids = drafts.Select(d => d.Id).ToArray();

    await using var db = new AuthoringDbContext(new DbContextOptionsBuilder<AuthoringDbContext>()
        .UseNpgsql(connection.ConnectionString, options => options.MigrationsHistoryTable("__EFMigrationsHistory", AuthoringDbContext.Schema))
        .Options);

    await db.Database.MigrateAsync();
    await using var transaction = await db.Database.BeginTransactionAsync();

    if (await db.Drafts.AnyAsync(d => !ids.Contains(d.Id)))
    {
        Console.Error.WriteLine("Baza sadrži zapise van ovog demo skupa; seed nije primenjen.");
        return 3;
    }

    foreach (var draft in drafts)
    {
        var existing = await db.Drafts.FindAsync(draft.Id);
        if (existing is null)
        {
            db.Drafts.Add(draft);
        }
        else if (existing.OwnerId != draft.OwnerId ||
                 existing.LabId != draft.LabId ||
                 existing.Title != draft.Title ||
                 existing.Goal != draft.Goal ||
                 existing.LabType != draft.LabType ||
                 existing.Status != draft.Status ||
                 existing.Version != draft.Version ||
                 existing.StepsJson != draft.StepsJson)
        {
            Console.Error.WriteLine("Postojeæi demo zapis je izmenjen; seed ga neæe prepisati.");
            return 3;
        }
    }

    await db.SaveChangesAsync();
    await transaction.CommitAsync();

    var manifest = new
    {
        database,
        scopes = new[] { "AUT-01", "AUT-06" },
        owners = new[] { primaryOwnerId, secondaryOwnerId },
        drafts = drafts.Select(d => new { d.Id, d.OwnerId, d.LabId, d.Title, d.Status, d.LabType, d.Version, d.StepsJson })
    };

    await File.WriteAllTextAsync(arguments[0], JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine("Demo seed završen (AUT-01 i AUT-06): 3 nacrta proverena bez prepisivanja postojeæih zapisa.");
    return 0;

    static DraftRow Fixture(
        string id,
        Guid owner,
        string labId,
        string title,
        string goal,
        LabType labType,
        string status,
        int version,
        string stepsJson) => new()
        {
            Id = Guid.Parse(id),
            OwnerId = owner,
            LabId = Guid.Parse(labId),
            Title = title,
            Goal = goal,
            LabType = labType.ToString(),
            Status = status,
            Version = version,
            StepsJson = stepsJson
        };
}