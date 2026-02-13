using CreatureArena.ApiService.Data;
using CreatureArena.ApiService.Services;
using CreatureArena.Shared;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

// Aspire EF Core integration: registers ArenaDbContext with SQL Server
builder.AddSqlServerDbContext<ArenaDbContext>("arenadb");

// Register services with their interfaces for dependency injection.
// This is exactly the pattern that makes NSubstitute mocking possible:
// in tests, we replace these with mock implementations.
builder.Services.AddSingleton<IDiceRoller, DiceRoller>();
builder.Services.AddScoped<ICreatureRepository, CreatureRepository>();
builder.Services.AddScoped<ICreatureService, CreatureService>();
builder.Services.AddScoped<IBattleService, BattleService>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Auto-migrate the database in development
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ArenaDbContext>();
    await db.Database.EnsureCreatedAsync();
}

// ──────────────────────────────────────────
// Creature Endpoints
// ──────────────────────────────────────────

app.MapGet("/api/creatures", async (ICreatureService service) =>
{
    var creatures = await service.GetAllCreaturesAsync();
    return Results.Ok(creatures.Select(c => c.ToDto()));
})
.WithName("GetAllCreatures")
.WithTags("Creatures");

app.MapGet("/api/creatures/{id:int}", async (int id, ICreatureService service) =>
{
    var creature = await service.GetCreatureAsync(id);
    return creature is null ? Results.NotFound() : Results.Ok(creature.ToDto());
})
.WithName("GetCreature")
.WithTags("Creatures");

app.MapPost("/api/creatures", async (CreateCreatureRequest request, ICreatureService service) =>
{
    var creature = await service.CreateCreatureAsync(request.Name, request.Species);
    return Results.Created($"/api/creatures/{creature.Id}", creature.ToDto());
})
.WithName("CreateCreature")
.WithTags("Creatures");

app.MapPost("/api/creatures/{id:int}/levelup", async (int id, ICreatureService service) =>
{
    try
    {
        var creature = await service.LevelUpAsync(id);
        return Results.Ok(creature.ToDto());
    }
    catch (InvalidOperationException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
})
.WithName("LevelUpCreature")
.WithTags("Creatures");

app.MapDelete("/api/creatures/{id:int}", async (int id, ICreatureService service) =>
{
    try
    {
        await service.DeleteCreatureAsync(id);
        return Results.NoContent();
    }
    catch (InvalidOperationException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
})
.WithName("DeleteCreature")
.WithTags("Creatures");

// ──────────────────────────────────────────
// Battle Endpoints
// ──────────────────────────────────────────

app.MapPost("/api/battles", async (BattleRequest request, IBattleService service) =>
{
    try
    {
        var result = await service.FightAsync(request.AttackerId, request.DefenderId);
        return Results.Ok(result);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("Fight")
.WithTags("Battles");

app.MapGet("/api/battles/history", async (IBattleService service) =>
{
    var history = await service.GetBattleHistoryAsync();
    return Results.Ok(history);
})
.WithName("GetBattleHistory")
.WithTags("Battles");

app.MapGet("/api/leaderboard", async (IBattleService service) =>
{
    var leaderboard = await service.GetLeaderboardAsync();
    return Results.Ok(leaderboard);
})
.WithName("GetLeaderboard")
.WithTags("Leaderboard");

app.MapDefaultEndpoints();

app.Run();
