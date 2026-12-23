using System.Text.Json;
using JKToolKit.CodexSDK.Infrastructure.Json;

namespace JKToolKit.CodexSDK.AppServer.Internal;

internal sealed partial class CodexAppServerConfigClient
{
    private static ExperimentalFeatureListEntry ParseExperimentalFeatureEntry(JsonElement item)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException("experimentalFeature/list response contains a non-object feature entry.");
        }

        return new ExperimentalFeatureListEntry
        {
            Name = CodexAppServerClientJson.GetRequiredString(item, JsonFieldNames.Name, "experimentalFeature/list entry"),
            Stage = CodexAppServerClientJson.GetRequiredString(item, "stage", "experimentalFeature/list entry"),
            DisplayName = CodexAppServerClientJson.GetStringOrNull(item, JsonFieldNames.DisplayName),
            Description = CodexAppServerClientJson.GetStringOrNull(item, JsonFieldNames.Description),
            Announcement = CodexAppServerClientJson.GetStringOrNull(item, "announcement"),
            Enabled = CodexAppServerClientJson.GetBoolOrNull(item, JsonFieldNames.Enabled)
                ?? throw new InvalidOperationException("Missing required boolean property 'enabled' on experimentalFeature/list entry."),
            DefaultEnabled = CodexAppServerClientJson.GetBoolOrNull(item, "defaultEnabled")
                ?? throw new InvalidOperationException("Missing required boolean property 'defaultEnabled' on experimentalFeature/list entry."),
            Raw = item.Clone()
        };
    }

    private static IReadOnlyList<ExperimentalFeatureListEntry> ParseExperimentalFeatureStates(JsonElement result)
    {
        if (!result.TryGetProperty("states", out var states))
        {
            return Array.Empty<ExperimentalFeatureListEntry>();
        }

        if (states.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException("experimentalFeature/list 'states' must be an array.");
        }

        var entries = new List<ExperimentalFeatureListEntry>();
        foreach (var state in states.EnumerateArray())
        {
            if (state.ValueKind == JsonValueKind.Object)
            {
                entries.Add(ParseExperimentalFeatureEntry(state));
                continue;
            }

            if (state.ValueKind != JsonValueKind.Array || state.GetArrayLength() != 4 ||
                state[0].ValueKind != JsonValueKind.String || state[1].ValueKind != JsonValueKind.String ||
                state[2].ValueKind is not (JsonValueKind.True or JsonValueKind.False) ||
                state[3].ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            {
                throw new InvalidOperationException("experimentalFeature/list state must be a feature object or [name, stage, enabled, defaultEnabled].");
            }

            entries.Add(new ExperimentalFeatureListEntry
            {
                Name = state[0].GetString()!,
                Stage = state[1].GetString()!,
                Enabled = state[2].GetBoolean(),
                DefaultEnabled = state[3].GetBoolean(),
                Raw = state.Clone()
            });
        }

        return entries;
    }
}
