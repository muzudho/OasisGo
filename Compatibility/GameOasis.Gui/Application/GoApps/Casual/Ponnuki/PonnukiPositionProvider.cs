using KifuwarabeGo2026.GameOasis.Gui.Application.Local.Playing;
using KifuwarabeGo2026.FormalAdapter.Gtp.PlayerEngine;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Casual.Ponnuki;

public static class PonnukiPositionProvider
{
    public sealed record GameSettingsEvaluation(
        IReadOnlyList<GtpEngineGuiOptionSpec> Specs,
        IReadOnlyDictionary<string, string> Values,
        IReadOnlyList<GtpOptionAdjustment> Adjustments);

    public static async Task<IReadOnlyList<GtpEngineGuiOptionSpec>> GetGameSettingSpecsAsync(GtpEngineProfile profile)
    {
        await using var client = new GtpEngineClient(CreateSettings(profile), TimeSpan.FromSeconds(10));
        await client.StartAsync();
        var response = await client.SendCommandAsync("kfw-describe-options ponnuki provider");
        response.ThrowIfError("kfw-describe-options ponnuki provider");
        var schema = GtpOptionSchemaDocument.Parse(response.Payload);
        if (schema.Version != 1 ||
            !schema.App.Equals("ponnuki", StringComparison.OrdinalIgnoreCase) ||
            !schema.Role.Equals("provider", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The App Provider returned an incompatible option schema.");

        return schema.Options.Select(ToGuiOptionSpec).ToArray();
    }

    public static async Task<GameSettingsEvaluation> EvaluateGameSettingsAsync(
        GtpEngineProfile profile,
        IReadOnlyDictionary<string, string> tentativeValues)
    {
        await using var client = new GtpEngineClient(CreateSettings(profile), TimeSpan.FromSeconds(10));
        await client.StartAsync();
        var knownResponse = await client.SendCommandAsync("known_command kfw-evaluate-options");
        var supportsEvaluation = knownResponse.IsSuccess &&
                                 knownResponse.Payload.Trim().Equals("true", StringComparison.OrdinalIgnoreCase);
        if (!supportsEvaluation)
        {
            var legacyValues = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [GtpEngineGuiOptions.BoardSizeId] = "9",
                [GtpEngineGuiOptions.InitialMoveCountId] = Math.Clamp(
                    int.TryParse(tentativeValues.GetValueOrDefault(GtpEngineGuiOptions.InitialMoveCountId), out var count) ? count : 20,
                    0,
                    20).ToString(),
                [GtpEngineGuiOptions.RandomSeedId] = tentativeValues.GetValueOrDefault(GtpEngineGuiOptions.RandomSeedId, "0"),
            };
            return new GameSettingsEvaluation(GtpEngineGuiOptions.PonnukiProviderSpecs, legacyValues, []);
        }

        var typedValues = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var pair in tentativeValues)
        {
            if (pair.Key is GtpEngineGuiOptions.BoardSizeId or GtpEngineGuiOptions.InitialMoveCountId or GtpEngineGuiOptions.RandomSeedId &&
                int.TryParse(pair.Value, out var integerValue))
                typedValues[pair.Key] = integerValue;
        }

        var request = JsonSerializer.Serialize(new { version = 1, values = typedValues });
        const string commandPrefix = "kfw-evaluate-options ponnuki provider ";
        var response = await client.SendCommandAsync(commandPrefix + request);
        response.ThrowIfError("kfw-evaluate-options ponnuki provider");
        var evaluation = GtpOptionEvaluationDocument.Parse(response.Payload);
        if (evaluation.Version != 1 || !evaluation.App.Equals("ponnuki", StringComparison.OrdinalIgnoreCase) ||
            !evaluation.Role.Equals("provider", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The App Provider returned an incompatible option evaluation.");

        var values = evaluation.Values.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.ValueKind == JsonValueKind.String ? pair.Value.GetString() ?? "" : pair.Value.GetRawText(),
            StringComparer.Ordinal);
        return new GameSettingsEvaluation(evaluation.Options.Select(ToGuiOptionSpec).ToArray(), values, evaluation.Adjustments);
    }

    private static GtpEngineGuiOptionSpec ToGuiOptionSpec(GtpOptionSchemaDefinition definition)
    {
        var isBoardSizeBinding = definition.Binding.Equals(GtpEngineGuiOptions.GtpBoardSizeBinding, StringComparison.OrdinalIgnoreCase);
        var type = definition.Type.ToLowerInvariant() switch
        {
            "boolean" => "check",
            "integer" => "spin",
            "enum" => "combo",
            "file" => "filename",
            "action" => "button",
            _ => "string",
        };
        var values = definition.Values;
        if (isBoardSizeBinding && type == "spin" && definition.Minimum is { } minimum && definition.Maximum is { } maximum && maximum >= minimum && maximum - minimum <= 100)
        {
            type = "combo";
            values = Enumerable.Range(minimum, maximum - minimum + 1).Select(value => value.ToString()).ToList();
        }
        var choices = values.Select(value => CreateChoice(value, isBoardSizeBinding)).ToArray();
        var defaultValue = definition.Default.ValueKind switch
        {
            JsonValueKind.String => definition.Default.GetString() ?? "",
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Number => definition.Default.GetRawText(),
            _ => type == "button" ? "false" : "",
        };
        return new GtpEngineGuiOptionSpec(
            definition.Id,
            string.IsNullOrWhiteSpace(definition.Label) ? definition.Id : definition.Label,
            type,
            defaultValue,
            definition.Minimum,
            definition.Maximum,
            values,
            definition.Binding,
            choices);
    }

    private static GtpEngineGuiOptionChoice CreateChoice(string value, bool isBoardSizeBinding)
    {
        if (!isBoardSizeBinding)
            return new(value);
        return int.TryParse(value, out var boardSize) && GtpEngineGuiOptions.IsSupportedBoardSize(boardSize)
            ? new(value)
            : new(value, false, "This board size is not supported by this GUI.");
    }

    public static Task<(bool IsSupported, string Message)> CheckCapabilityAsync(GtpEngineProfile profile)
    {
        if (GtpEngineExecutableGuard.IsGuiApplication(profile))
            return Task.FromResult((false, GtpEngineExecutableGuard.GuiSelectedMessage));
        return PonnukiProviderProtocol.CheckCapabilityAsync(CreateSettings(profile));
    }

    public static Task<GoGameRecord> MakePositionAsync(GtpEngineProfile profile) =>
        PonnukiProviderProtocol.MakePositionAsync(CreateSettings(profile));

    internal static GtpEngineSettings CreateSettings(GtpEngineProfile profile) =>
        new(
            profile.DisplayName,
            profile.ExecutablePath,
            profile.WorkingDirectoryModel.Value,
            profile.Arguments,
            profile.EnableGtpLog,
            "app-provider",
            new Dictionary<string, string>(profile.GuiOptions),
            "ponnuki",
            "provider");

}
