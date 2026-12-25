using System.Text.Json;
using System.Text.Json.Serialization;
using MyERP.Application.ReadModels.Auditing;

namespace MyERP.Infrastructure.Persistence.Auditing
{
    internal static class AuditJson
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            Converters = { new JsonStringEnumConverter() }
        };

        public static string? Serialize(object? values)
            => values is null ? null : JsonSerializer.Serialize(values, Options);

        /// <summary>Turns the stored before/after JSON into one row per field.</summary>
        public static IReadOnlyList<AuditFieldChangeReadModel> BuildChanges(
            string? oldJson,
            string? newJson)
        {
            var oldValues = Flatten(oldJson);
            var newValues = Flatten(newJson);

            return oldValues.Keys
                .Concat(newValues.Keys)
                .Distinct()
                .Select(field => new AuditFieldChangeReadModel
                {
                    Field = field,
                    Old = oldValues.TryGetValue(field, out var oldValue) ? oldValue : null,
                    New = newValues.TryGetValue(field, out var newValue) ? newValue : null
                })
                .ToList();
        }

        private static Dictionary<string, string> Flatten(string? json)
        {
            var result = new Dictionary<string, string>();
            if (string.IsNullOrWhiteSpace(json))
            {
                return result;
            }

            try
            {
                using var document = JsonDocument.Parse(json);
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    return result;
                }

                foreach (var property in document.RootElement.EnumerateObject())
                {
                    result[property.Name] = property.Value.ValueKind switch
                    {
                        JsonValueKind.String => property.Value.GetString() ?? string.Empty,
                        JsonValueKind.Null => "(empty)",
                        _ => property.Value.GetRawText()
                    };
                }
            }
            catch (JsonException)
            {
                // Not JSON we wrote — show nothing rather than fail the page.
            }

            return result;
        }
    }
}
