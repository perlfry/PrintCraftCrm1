using Microsoft.EntityFrameworkCore;
using PrintCraft.domain.entities;
using PrintCraft.infrastructure.data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<MasterCrmDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("MasterCrm")));

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.MapPost("/companies", async (Company company, MasterCrmDbContext db) =>
{
    db.Companies.Add(company);
    await db.SaveChangesAsync();
    return Results.Created($"/companies/{company.CompanyId}", company);
});

app.Run();
