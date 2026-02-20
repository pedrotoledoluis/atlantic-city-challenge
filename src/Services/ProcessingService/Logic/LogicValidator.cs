namespace ProcessingService.Logic;

using System.Text.RegularExpressions;

public interface ILogicValidator
{
    (bool IsValid, string? ErrorType, string? ErrorMessage) ValidatePeriodDuplicity(string periodo, string? existingStatus);
}

public class LogicValidator : ILogicValidator
{
    public (bool IsValid, string? ErrorType, string? ErrorMessage) ValidatePeriodDuplicity(string periodo, string? existingStatus)
    {
        if (existingStatus != null)
        {
            return (false, "DuplicidadPeriodo", $"Ya existe una carga exitosa para el periodo {periodo}.");
        }
        return (true, null, null);
    }
}
