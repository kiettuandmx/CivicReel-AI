using CivicReel.API.Data;
using CivicReel.API.Configuration;
using CivicReel.API.Services;
using CivicReel.API.Repositories;
using CivicReel.API.Exceptions;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 20 * 1024 * 1024;
});
builder.Services.AddCors(options =>
{
    options.AddPolicy("ViteDevelopment", policy =>
    {
        policy.WithOrigins(
                "http://localhost:5173",
                "http://127.0.0.1:5173")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});
builder.Services.Configure<DocumentUploadOptions>(
    builder.Configuration.GetSection(DocumentUploadOptions.SectionName));
builder.Services.Configure<OpenRouterOptions>(
    builder.Configuration.GetSection(OpenRouterOptions.SectionName));
builder.Services.AddSingleton<IFileStorageService, FileStorageService>();
builder.Services.AddSingleton<IPdfTextExtractionService, PdfTextExtractionService>();
builder.Services.AddSingleton<IPdfTextCleaningService, PdfTextCleaningService>();
builder.Services.AddSingleton<IAnalysisResponseValidator, AnalysisResponseValidator>();
builder.Services.AddHttpClient<IOpenRouterAnalysisService, OpenRouterAnalysisService>();
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
builder.Services.AddScoped<IDocumentAnalysisService, DocumentAnalysisService>();
builder.Services.AddDbContext<CivicReelDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("CivicReelDb");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "ConnectionStrings:CivicReelDb is not configured. Use .NET User Secrets.");
    }

    options.UseMySQL(connectionString);
});
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

if (builder.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<CivicReelDbContext>();
    await dbContext.Database.MigrateAsync();
}

// Configure the HTTP request pipeline.
app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseCors("ViteDevelopment");
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program;
