using Microsoft.EntityFrameworkCore;
using PrintCraft.api.Services;
using PrintCraft.domain.entities;
using PrintCraft.infrastructure.data;

var builder = WebApplication.CreateBuilder(args);
var configuredMasterConnection = builder.Configuration.GetConnectionString("PrintCraft_local");
var masterConnectionString = DatabaseBootstrapper.BuildMasterConnectionString(configuredMasterConnection);

DatabaseBootstrapper.EnsureDatabaseAndSeed(masterConnectionString);

builder.Services.AddDbContext<MasterCrmDbContext>(options => options.UseSqlServer(masterConnectionString));
builder.Services.AddHttpContextAccessor();
builder.Services.AddDbContext<TenantCrmDbContext>((services, options) =>
{
    var context = services.GetRequiredService<IHttpContextAccessor>().HttpContext;
    var companyHeader = context?.Request.Headers["X-Company-Id"].FirstOrDefault();
    var companyId = string.IsNullOrWhiteSpace(companyHeader) ? DatabaseBootstrapper.DefaultCompanyId : int.Parse(companyHeader);
    options.UseSqlServer(DatabaseBootstrapper.ResolveTenantConnectionString(masterConnectionString, companyId));
});

builder.Services.AddControllers();
builder.Services.AddHostedService<CloudReplicationWorker>();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapPost("/companies", async (Company company, MasterCrmDbContext db) =>
{
    db.Companies.Add(company);
    await db.SaveChangesAsync();
    return Results.Created($"/companies/{company.CompanyId}", company);
});

app.Run();
