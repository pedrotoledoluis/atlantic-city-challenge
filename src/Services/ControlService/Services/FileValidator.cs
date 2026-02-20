using ExcelDataReader;
using System.Data;
using System.Text.RegularExpressions;

namespace ControlService.Services;

public interface IFileValidator
{
    (bool IsValid, string? ErrorMessage) ValidateStructure(Stream fileStream);
}

public class FileValidator : IFileValidator
{
    public (bool IsValid, string? ErrorMessage) ValidateStructure(Stream fileStream)
    {
        try
        {
            if (fileStream.CanSeek)
            {
                fileStream.Position = 0;
            }

            // Use ExcelReaderFactory to read the stream
            using var reader = ExcelReaderFactory.CreateReader(fileStream);
            var result = reader.AsDataSet();
            
            if (result.Tables.Count == 0 || result.Tables[0].Rows.Count == 0) 
                return (false, "El archivo está vacío o no tiene hojas válidas.");

            var table = result.Tables[0];
            
            // 1. Validate MINIMUM column count
            string[] requiredHeaders = { "Periodo", "CodigoProducto", "NombreProducto", "Precio", "Stock" };
            if (table.Columns.Count < requiredHeaders.Length)
            {
                return (false, $"El archivo tiene {table.Columns.Count} columnas, pero se requieren al menos {requiredHeaders.Length}: {string.Join(", ", requiredHeaders)}.");
            }

            // 2. Validate Headers (Content and Order)
            var headers = table.Rows[0];
            for (int i = 0; i < requiredHeaders.Length; i++)
            {
                var headerValue = headers[i]?.ToString()?.Trim();
                if (!string.Equals(headerValue, requiredHeaders[i], StringComparison.OrdinalIgnoreCase))
                {
                    return (false, $"La columna {i + 1} debe ser '{requiredHeaders[i]}', pero se encontró '{headerValue ?? "vacío"}'.");
                }
            }

            if (table.Rows.Count < 2)
                return (false, "El archivo no contiene filas de datos.");

            // 3. Validate ALL data rows for format requirements
            var periodRegex = new Regex(@"^\d{4}-(0[1-9]|1[0-2])$");
            for (int i = 1; i < table.Rows.Count; i++)
            {
                var row = table.Rows[i];
                var rowNum = i + 1;

                // Validate Periodo
                var periodo = row[0]?.ToString() ?? "";
                if (string.IsNullOrWhiteSpace(periodo))
                    return (false, $"Fila {rowNum}: El periodo no puede estar vacío.");
                if (!periodRegex.IsMatch(periodo))
                    return (false, $"Fila {rowNum}: El formato del periodo '{periodo}' es inválido. Debe ser YYYY-MM.");

                // Validate CodigoProducto
                var codigo = row[1]?.ToString() ?? "";
                if (string.IsNullOrWhiteSpace(codigo))
                    return (false, $"Fila {rowNum}: El CodigoProducto no puede estar vacío.");

                // Validate Precio (Numeric)
                var precioStr = row[3]?.ToString();
                if (!decimal.TryParse(precioStr, out _))
                    return (false, $"Fila {rowNum}: El Precio '{precioStr}' debe ser un valor numérico.");

                // Validate Stock (Integer)
                var stockStr = row[4]?.ToString();
                if (!int.TryParse(stockStr, out _))
                    return (false, $"Fila {rowNum}: El Stock '{stockStr}' debe ser un valor entero.");
            }

            // 4. Validate Duplicity in same file
            var rowsList = new List<(string Periodo, string Codigo)>();
            for (int i = 1; i < table.Rows.Count; i++)
            {
                rowsList.Add((table.Rows[i][0]?.ToString() ?? "", table.Rows[i][1]?.ToString() ?? ""));
            }

            var duplicate = rowsList.GroupBy(r => new { r.Periodo, r.Codigo })
                                    .Where(g => g.Count() > 1)
                                    .Select(g => g.Key)
                                    .FirstOrDefault();

            if (duplicate != null)
            {
                return (false, $"El producto '{duplicate.Codigo}' está duplicado para el periodo '{duplicate.Periodo}' en el mismo archivo.");
            }

            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, $"Error crítico al validar la estructura del archivo: {ex.Message}");
        }
    }
}
