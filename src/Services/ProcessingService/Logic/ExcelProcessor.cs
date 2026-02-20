using Dapper;
using ExcelDataReader;
using Microsoft.Data.SqlClient;
using System.Data;

namespace ProcessingService.Logic;

public class ExcelProcessor
{
    private readonly string _connectionString;
    private readonly ILogicValidator _validator;

    public ExcelProcessor(IConfiguration configuration, ILogicValidator validator)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        _validator = validator;
    }

    public async Task<bool> ProcessExcelAsync(int idCarga, string filePath, string userEmail)
    {
        using var db = new SqlConnection(_connectionString);
        await db.OpenAsync();

        try
        {
            // 1. Update status to "En proceso"
            await db.ExecuteAsync("UPDATE CargaArchivo SET Estado = 'En proceso' WHERE Id = @Id", new { Id = idCarga });

            // 2. Stream Real download from SeaweedFS
            using var httpClient = new HttpClient();
            using var response = await httpClient.GetAsync(filePath, HttpCompletionOption.ResponseHeadersRead); 
            response.EnsureSuccessStatusCode();
            
            // ExcelDataReader requires a seekable stream. NetworkStream does not support Seek.
            // Copy to a memory stream first to allow format detection.
            using var networkStream = await response.Content.ReadAsStreamAsync();
            using var memoryStream = new MemoryStream();
            await networkStream.CopyToAsync(memoryStream);
            memoryStream.Position = 0;
            
            using var reader = ExcelReaderFactory.CreateReader(memoryStream);
            
            // 3. Setup Bulk Copy for massive performance
            using var bulkCopy = new SqlBulkCopy(db)
            {
                DestinationTableName = "DataProcesada",
                BatchSize = 25000,
                BulkCopyTimeout = 600
            };
            bulkCopy.ColumnMappings.Add("IdCarga", "IdCarga");
            bulkCopy.ColumnMappings.Add("Periodo", "Periodo");
            bulkCopy.ColumnMappings.Add("Codigo", "CodigoProducto");
            bulkCopy.ColumnMappings.Add("Nombre", "NombreProducto");
            bulkCopy.ColumnMappings.Add("Precio", "Precio");
            bulkCopy.ColumnMappings.Add("Stock", "Stock");

            var dataTable = new DataTable();
            dataTable.Columns.Add("IdCarga", typeof(int));
            dataTable.Columns.Add("Periodo", typeof(string));
            dataTable.Columns.Add("Codigo", typeof(string));
            dataTable.Columns.Add("Nombre", typeof(string));
            dataTable.Columns.Add("Precio", typeof(decimal));
            dataTable.Columns.Add("Stock", typeof(int));

            bool isHeader = true;
            string? firstPeriod = null;

            // 4. Stream and process rows
            while (reader.Read())
            {
                if (isHeader) { isHeader = false; continue; }

                var periodo = reader.GetValue(0)?.ToString()?.Trim() ?? "";
                var codigo = reader.GetValue(1)?.ToString()?.Trim() ?? "";
                var nombre = reader.GetValue(2)?.ToString()?.Trim() ?? "PRODUCTO SIN NOMBRE";
                
                if (string.IsNullOrWhiteSpace(periodo) || string.IsNullOrWhiteSpace(codigo)) continue;

                // Validate period once
                if (firstPeriod == null)
                {
                    firstPeriod = periodo;
                    var existingStatus = await db.QueryFirstOrDefaultAsync<string>(
                        @"SELECT Estado FROM CargaArchivo 
                          WHERE Id IN (SELECT IdCarga FROM DataProcesada WHERE Periodo = @Periodo) 
                          AND Estado IN ('Cargado', 'Finalizado', 'Notificado')",
                        new { Periodo = firstPeriod });

                    var periodValidation = _validator.ValidatePeriodDuplicity(firstPeriod, existingStatus);
                    if (!periodValidation.IsValid)
                    {
                        await RejectCarga(db, idCarga, periodValidation.ErrorType!, periodValidation.ErrorMessage!);
                        return false;
                    }
                }

                var pStr = reader.GetValue(3)?.ToString();
                var sStr = reader.GetValue(4)?.ToString();

                dataTable.Rows.Add(
                    idCarga,
                    periodo,
                    codigo,
                    string.IsNullOrWhiteSpace(nombre) ? "PRODUCTO SIN NOMBRE" : nombre,
                    decimal.TryParse(pStr, out var p) ? p : 0m,
                    int.TryParse(sStr, out var s) ? s : 0
                );

                if (dataTable.Rows.Count >= 25000)
                {
                    await bulkCopy.WriteToServerAsync(dataTable);
                    dataTable.Clear();
                }
            }

            if (dataTable.Rows.Count > 0)
            {
                await bulkCopy.WriteToServerAsync(dataTable);
            }

            // 5. Finalize
            await db.ExecuteAsync("UPDATE CargaArchivo SET Estado = 'Finalizado', FechaFin = GETDATE() WHERE Id = @Id", new { Id = idCarga });
            return true;
        }
        catch (Exception ex)
        {
            await db.ExecuteAsync("UPDATE CargaArchivo SET Estado = 'Error', FechaFin = GETDATE() WHERE Id = @Id", new { Id = idCarga });
            await db.ExecuteAsync("INSERT INTO AuditoriaTrazabilidad (IdCarga, TipoError, Detalle) VALUES (@IdCarga, 'ErrorTecnico', @Detalle)", 
                new { IdCarga = idCarga, Detalle = ex.Message });
            return false;
        }
    }

    private async Task RejectCarga(IDbConnection db, int idCarga, string type, string detail)
    {
        await db.ExecuteAsync("UPDATE CargaArchivo SET Estado = 'Rechazado', FechaFin = GETDATE() WHERE Id = @Id", new { Id = idCarga });
        await db.ExecuteAsync("INSERT INTO AuditoriaTrazabilidad (IdCarga, TipoError, Detalle) VALUES (@IdCarga, @Tipo, @Detalle)", 
            new { IdCarga = idCarga, Tipo = type, Detalle = detail });
    }
}
