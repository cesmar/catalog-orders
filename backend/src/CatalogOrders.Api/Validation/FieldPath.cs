using System.Text.Json;

namespace CatalogOrders.Api.Validation;

internal static class FieldPath
{
    /// <summary>
    /// Converts a property path to camelCase per segment, keeping indexers:
    /// <c>Items[0].ProductId</c> becomes <c>items[0].productId</c>. A leading <c>$.</c> (JSON path) is removed.
    /// </summary>
    public static string ToCamelCase(string path)
    {
        if (string.IsNullOrEmpty(path))
            return string.Empty;

        if (path.StartsWith("$.", StringComparison.Ordinal))
            path = path[2..];

        var segments = path.Split('.');

        for (var i = 0; i < segments.Length; i++)
        {
            var segment = segments[i];
            var bracket = segment.IndexOf('[');

            var name = bracket >= 0 ? segment[..bracket] : segment;
            var indexer = bracket >= 0 ? segment[bracket..] : string.Empty;

            segments[i] = JsonNamingPolicy.CamelCase.ConvertName(name) + indexer;
        }

        return string.Join('.', segments);
    }
}
