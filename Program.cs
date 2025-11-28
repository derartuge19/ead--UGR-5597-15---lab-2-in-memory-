// Program.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using PizzaStore.Data;
using PizzaStore.Models;

var builder = WebApplication.CreateBuilder(args);

// Load connection string from appsettings (fallback to SQLITE optional)
var connectionString = builder.Configuration.GetConnectionString("Pizzas")
                       ?? builder.Configuration["PizzasConnection"]
                       ?? "Data Source=Pizzas.db";

// Add swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo {
        Title = "PizzaStore API",
        Description = "Making the Pizzas you love",
        Version = "v1"
    });
});

// Toggle between InMemory (default) and SQLite based on ENV variable USE_SQLITE=true
var useSqlite = Environment.GetEnvironmentVariable("USE_SQLITE") == "true";

if (useSqlite)
{
    builder.Services.AddDbContext<PizzaDb>(options => options.UseSqlite(connectionString));
}
else
{
    builder.Services.AddDbContext<PizzaDb>(options => options.UseInMemoryDatabase("pizzas"));
}

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "PizzaStore API V1"));
}

app.MapGet("/", () => "Hello World!");

// GET all pizzas
app.MapGet("/pizzas", async (PizzaDb db) => await db.Pizzas.ToListAsync());

// GET single pizza by id
app.MapGet("/pizza/{id}", async (PizzaDb db, int id) =>
{
    var pizza = await db.Pizzas.FindAsync(id);
    return pizza is null ? Results.NotFound() : Results.Ok(pizza);
});

// POST new pizza
app.MapPost("/pizza", async (PizzaDb db, Pizza pizza) =>
{
    await db.Pizzas.AddAsync(pizza);
    await db.SaveChangesAsync();
    return Results.Created($"/pizza/{pizza.Id}", pizza);
});

// PUT update existing pizza
app.MapPut("/pizza/{id}", async (PizzaDb db, int id, Pizza updatePizza) =>
{
    var pizza = await db.Pizzas.FindAsync(id);
    if (pizza is null) return Results.NotFound();
    pizza.Name = updatePizza.Name;
    pizza.Description = updatePizza.Description;
    await db.SaveChangesAsync();
    return Results.NoContent();
});

// DELETE pizza
app.MapDelete("/pizza/{id}", async (PizzaDb db, int id) =>
{
    var pizza = await db.Pizzas.FindAsync(id);
    if (pizza is null) return Results.NotFound();
    db.Pizzas.Remove(pizza);
    await db.SaveChangesAsync();
    return Results.Ok();
});

app.Run();
