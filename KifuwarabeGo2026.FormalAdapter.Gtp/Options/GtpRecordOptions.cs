namespace KifuwarabeGo2026.FormalAdapter.Gtp.Options;

using System.Text.Json;
using global::GameOasis.Shared.GameRecords;

/// <summary>Reads the public settings actually reported by an initialized GTP engine.</summary>
public static class GtpRecordOptions
{
    public static async Task<SortedDictionary<string, string>> ReadAsync(
        Func<string, CancellationToken, Task<string?>> command, string app, string role, CancellationToken token)
    {
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        async Task<bool> Supports(string name) => string.Equals(await command("known_command " + name, token), "true", StringComparison.OrdinalIgnoreCase);
        try
        {
            if (await Supports("kfw-get-options") && await Supports("kfw-describe-options"))
            {
                var schemaText = await command($"kfw-describe-options {app} {role}", token);
                var valuesText = await command($"kfw-get-options {app} {role}", token);
                if (schemaText is not null && valuesText is not null)
                {
                    var schema = GtpOptionSchemaDocument.Parse(schemaText);
                    using var document = JsonDocument.Parse(valuesText);
                    if (document.RootElement.TryGetProperty("values", out var values) && values.ValueKind == JsonValueKind.Object)
                        foreach (var definition in schema.Options.Where(option => option.Type is "boolean" or "integer" or "number"))
                            if (values.TryGetProperty(definition.Id, out var value) &&
                                RecordEngineOptions.PublicValue(definition.Id, value.ToString()) is { } safe)
                                result[definition.Id] = safe;
                    return result;
                }
            }
            var list = await Supports("kfw-options") ? "kfw-options" : await Supports("gui_options") ? "gui_options" : null;
            if (list is null) return result;
            var text = await command(list, token);
            if (text is null) return result;
            using var legacy = JsonDocument.Parse(text);
            if (!legacy.RootElement.TryGetProperty("options", out var options) || options.ValueKind != JsonValueKind.Array) return result;
            foreach (var option in options.EnumerateArray())
            {
                if (!option.TryGetProperty("id", out var id) || id.GetString() is not { } name ||
                    !option.TryGetProperty("type", out var type) || type.GetString() is not ("check" or "spin" or "boolean" or "integer" or "number") ||
                    !option.TryGetProperty("value", out var value)) continue;
                if (RecordEngineOptions.PublicValue(name, value.ToString()) is { } safe) result[name] = safe;
            }
        }
        catch (Exception error) when (error is JsonException or FormatException or InvalidOperationException) { }
        return result;
    }
}
