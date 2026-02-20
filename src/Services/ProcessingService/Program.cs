using Dapper;
using Microsoft.Data.SqlClient;
using ProcessingService.Logic;
using ProcessingService.Consumers;

System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Business Logic & Consumers
builder.Services.AddScoped<ILogicValidator, LogicValidator>();
builder.Services.AddScoped<ExcelProcessor>();
builder.Services.AddHostedService<CargaMasivaConsumer>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/api/process/history", async (IConfiguration configuration) =>
{
    var connectionString = configuration.GetConnectionString("DefaultConnection");
    using var db = new SqlConnection(connectionString);
    var sql = @"SELECT c.Id, c.NombreArchivo, c.Usuario, c.FechaRegistro, c.Estado, c.FechaFin, c.RutaSeaweed, a.Detalle as Observacion
                FROM CargaArchivo c 
                LEFT JOIN AuditoriaTrazabilidad a ON c.Id = a.IdCarga 
                ORDER BY c.Id DESC";
    var result = await db.QueryAsync<CargaArchivoDto>(sql);
    return Results.Ok(result);
});

app.MapGet("/api/process/status/{id}", async (int id, IConfiguration configuration) =>
{
    var connectionString = configuration.GetConnectionString("DefaultConnection");
    using var db = new SqlConnection(connectionString);
    var sql = "SELECT Estado, FechaFin FROM CargaArchivo WHERE Id = @Id";
    var result = await db.QueryFirstOrDefaultAsync(sql, new { Id = id });
    return result != null ? Results.Ok(result) : Results.NotFound();
});

app.MapGet("/api/process/detail/{id}", async (int id, IConfiguration configuration) =>
{
    var connectionString = configuration.GetConnectionString("DefaultConnection");
    using var db = new SqlConnection(connectionString);
    var sql = "SELECT * FROM DataProcesada WHERE IdCarga = @Id";
    var result = await db.QueryAsync(sql, new { Id = id });
    return Results.Ok(result);
});

app.Run();

public record CargaArchivoDto(int Id, string NombreArchivo, string Usuario, DateTime FechaRegistro, string Estado, DateTime? FechaFin, string? RutaSeaweed, string? Observacion);
