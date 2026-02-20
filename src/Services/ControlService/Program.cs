using ControlService.Services;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http.Features;

var builder = WebApplication.CreateBuilder(args);

// Configure Kestrel to allow large requests (unlimited or match FileSettings)
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = null; // Uncapped, validated in business logic
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure form limits for large files
builder.Services.Configure<FormOptions>(options =>
{
    options.ValueLengthLimit = int.MaxValue;
    options.MultipartBodyLengthLimit = long.MaxValue;
    options.MemoryBufferThreshold = int.MaxValue;
});

// Infrastructure Services
builder.Services.AddHttpClient<IFileStorageService, SeaweedStorageService>();
builder.Services.AddSingleton<IMessagePublisher, RabbitMQPublisher>();
builder.Services.AddScoped<IFileValidator, FileValidator>();

// Register ExcelDataReader provider
System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapPost("/control/upload", async (
    [FromForm] IFormFile file, 
    [FromHeader(Name = "X-User-Email")] string userEmail,
    IFileStorageService storageService,
    IMessagePublisher publisher,
    IFileValidator fileValidator,
    IConfiguration configuration,
    ILogger<Program> logger) =>
{
    var connectionString = configuration.GetConnectionString("DefaultConnection")!;
    using var db = new SqlConnection(connectionString);
    await db.OpenAsync();

    try
    {
        var maxSizeBytes = configuration.GetValue<long>("FileSettings:MaxSizeBytes");
        var allowedExtensions = configuration.GetSection("FileSettings:AllowedExtensions").Get<string[]>();

        if (file == null || file.Length == 0) return Results.BadRequest(new { Message = "No se ha seleccionado ningún archivo." });
        if (file.Length > maxSizeBytes) return Results.BadRequest(new { Message = "El archivo excede el tamaño máximo permitido." });
        
        var extension = Path.GetExtension(file.FileName).ToLower();
        if (!allowedExtensions!.Contains(extension)) return Results.BadRequest(new { Message = "Extensión de archivo inválida. Solo se permiten archivos .xlsx" });

        // 1. Structural Validation BEFORE anything else
        bool isValid;
        string? errorMessage;
        using (var validationStream = file.OpenReadStream())
        {
            var validation = fileValidator.ValidateStructure(validationStream);
            isValid = validation.IsValid;
            errorMessage = validation.ErrorMessage;
        }
        
        if (!isValid)
        {
            logger.LogWarning("File validation failed for {FileName}: {Error}", file.FileName, errorMessage);
            
            // Register as Rejected immediately in History
            var idRechazo = await db.QuerySingleAsync<int>(
                "INSERT INTO CargaArchivo (NombreArchivo, Usuario, Estado, FechaFin) OUTPUT INSERTED.Id VALUES (@Nombre, @User, 'Rechazado', GETDATE())",
                new { Nombre = file.FileName, User = userEmail });

            await db.ExecuteAsync(
                "INSERT INTO AuditoriaTrazabilidad (IdCarga, TipoError, Detalle) VALUES (@IdCarga, 'FormatoInvalido', @Detalle)",
                new { IdCarga = idRechazo, Detalle = errorMessage });

            return Results.BadRequest(new { Status = "Rechazado", Message = errorMessage });
        }

        // 2. Upload to SeaweedFS - ONLY if valid
        logger.LogInformation($"Uploading validated file {file.FileName} to SeaweedFS...");
        string fileUrl;
        using (var uploadStream = file.OpenReadStream())
        {
            fileUrl = await storageService.UploadFileAsync(uploadStream, file.FileName);
        }

        // 3. Register in SQL Server
        logger.LogInformation($"Registering upload in database for user {userEmail}...");
        
        var sql = @"INSERT INTO CargaArchivo (NombreArchivo, Usuario, Estado, RutaSeaweed) 
                    VALUES (@NombreArchivo, @Usuario, @Estado, @RutaSeaweed);
                    SELECT CAST(SCOPE_IDENTITY() as int)";
        
        var idCarga = await db.ExecuteScalarAsync<int>(sql, new 
        { 
            NombreArchivo = file.FileName,
            Usuario = userEmail,
            Estado = "Pendiente",
            RutaSeaweed = fileUrl
        });

        // 4. Publish to RabbitMQ
        logger.LogInformation($"Publishing message for Carga {idCarga} to RabbitMQ...");
        publisher.Publish(new { IdCarga = idCarga, RutaArchivo = fileUrl, Usuario = userEmail }, "carga_masiva");

        return Results.Ok(new { IdCarga = idCarga, Status = "Pendiente" });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error during file upload process.");
        return Results.Json(new { Message = "Error técnico: " + ex.Message }, statusCode: 500);
    }
}).DisableAntiforgery();

app.Run();
