using System.Text.Json.Serialization;

namespace JKToolKit.CodexSDK.AppServer;

/// <summary>
/// Classifies tool output for display without granting authority.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<FunctionCallOutputKind>))]
public enum FunctionCallOutputKind
{
    /// <summary>Ordinary tool output.</summary>
    [JsonStringEnumMemberName("toolResult")]
    ToolResult,

    /// <summary>A delegation prompt, requiring string output.</summary>
    [JsonStringEnumMemberName("delegation")]
    Delegation,

    /// <summary>An automation prompt, requiring string output.</summary>
    [JsonStringEnumMemberName("automation")]
    Automation
}
