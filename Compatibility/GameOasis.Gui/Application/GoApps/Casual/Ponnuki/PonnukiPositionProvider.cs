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
        var options = await PonnukiProviderProtocol.GetGameSettingSpecsAsync(CreateSettings(profile));
        return options.Select(ToGuiOptionSpec).ToArray();
    }

    public static async Task<GameSettingsEvaluation> EvaluateGameSettingsAsync(
        GtpEngineProfile profile,
        IReadOnlyDictionary<string, string> tentativeValues)
    {
        var evaluation = await PonnukiProviderProtocol.EvaluateGameSettingsAsync(CreateSettings(profile), tentativeValues);
        var specs = evaluation.Options?.Select(ToGuiOptionSpec).ToArray() ?? GtpEngineGuiOptions.PonnukiProviderSpecs;
        return new GameSettingsEvaluation(specs, evaluation.Values, evaluation.Adjustments);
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
