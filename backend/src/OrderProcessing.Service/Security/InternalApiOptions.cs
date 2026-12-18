using System.ComponentModel.DataAnnotations;

namespace OrderProcessing.Service.Security;

public sealed class InternalApiOptions
{
    public const string SectionName = "InternalApi";
    public const int ApiKeyMinLength = 32;

    [Required(ErrorMessage = "InternalApi:ApiKey es obligatoria.")]
    [MinLength(ApiKeyMinLength, ErrorMessage = "InternalApi:ApiKey debe tener al menos 32 caracteres.")]
    public string ApiKey { get; init; } = string.Empty;
}
