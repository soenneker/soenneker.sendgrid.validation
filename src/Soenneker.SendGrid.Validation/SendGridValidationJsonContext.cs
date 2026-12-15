using System.Text.Json;
using System.Text.Json.Serialization;
using Soenneker.SendGrid.Validation.Requests;
using Soenneker.SendGrid.Validation.Responses;

namespace Soenneker.SendGrid.Validation;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, GenerationMode = JsonSourceGenerationMode.Metadata,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, ReadCommentHandling = JsonCommentHandling.Skip, UseStringEnumConverter = true)]
[JsonSerializable(typeof(SendGridValidationRequest))]
[JsonSerializable(typeof(EmailValidationResult))]
internal partial class SendGridValidationJsonContext : JsonSerializerContext
{
}
