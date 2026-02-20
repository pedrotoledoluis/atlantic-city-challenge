using ProcessingService.Logic;
using Xunit;

namespace ProcessingService.Tests;

public class LogicValidatorTests
{
    private readonly LogicValidator _validator;

    public LogicValidatorTests()
    {
        _validator = new LogicValidator();
    }

    [Fact]
    public void ValidateFile_EmptyList_ReturnsFalse()
    {
        var result = _validator.ValidateFile(new List<ExcelRow>());
        Assert.False(result.IsValid);
        Assert.Equal("ArchivoVacio", result.ErrorType);
    }

    [Fact]
    public void ValidateFile_InvalidPeriodFormat_ReturnsFalse()
    {
        var rows = new List<ExcelRow>
        {
            new ExcelRow("2024-13", "P001", "Prod 1", 10, 5) // Invalid month
        };
        var result = _validator.ValidateFile(rows);
        Assert.False(result.IsValid);
        Assert.Equal("FormatoInvalido", result.ErrorType);
    }

    [Fact]
    public void ValidateFile_ValidPeriodFormat_ReturnsTrue()
    {
        var rows = new List<ExcelRow>
        {
            new ExcelRow("2024-02", "P001", "Prod 1", 10, 5)
        };
        var result = _validator.ValidateFile(rows);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidateFile_DuplicateInFile_ReturnsFalse()
    {
        var rows = new List<ExcelRow>
        {
            new ExcelRow("2024-02", "P001", "Prod 1", 10, 5),
            new ExcelRow("2024-02", "P001", "Prod 1 Duplicate", 15, 2)
        };
        var result = _validator.ValidateFile(rows);
        Assert.False(result.IsValid);
        Assert.Equal("DuplicadoProducto", result.ErrorType);
    }

    [Fact]
    public void ValidatePeriodDuplicity_ExistingStatus_ReturnsFalse()
    {
        var result = _validator.ValidatePeriodDuplicity("2024-02", "Finalizado");
        Assert.False(result.IsValid);
        Assert.Equal("DuplicidadPeriodo", result.ErrorType);
    }

    [Fact]
    public void ValidatePeriodDuplicity_NoExistingStatus_ReturnsTrue()
    {
        var result = _validator.ValidatePeriodDuplicity("2024-02", null);
        Assert.True(result.IsValid);
    }
}
