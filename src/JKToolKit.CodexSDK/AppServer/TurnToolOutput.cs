using System.Text.Json;
using System.Text.Json.Serialization;
using JKToolKit.CodexSDK.Infrastructure.Json;

namespace JKToolKit.CodexSDK.AppServer;

/// <summary>
/// Represents standalone tool output submitted through <c>turn/start</c>.
/// </summary>
/// <remarks>
/// Upstream accepts <see cref="Output"/> as either a string or an array of function-call output content items.
/// </remarks>
public sealed class TurnToolOutput
{
    /// <summary>
    /// Gets or sets the tool name.
    /// </summary>
    [JsonPropertyName(JsonFieldNames.Name)]
    public required string Name { get; set; }

    /// <summary>
    /// Gets or sets the optional tool namespace.
    /// </summary>
    [JsonPropertyName(JsonFieldNames.Namespace)]
    public string? Namespace { get; set; }

    /// <summary>
    /// Gets or sets the raw output body.
    /// </summary>
    [JsonPropertyName(JsonFieldNames.Output)]
    public required JsonElement Output { get; set; }

    /// <summary>
    /// Gets or sets the sender-provided output classification. Null preserves legacy detection.
    /// </summary>
    [JsonPropertyName("kind")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FunctionCallOutputKind? Kind { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the server should retain this output in model history.
    /// </summary>
    [JsonPropertyName("retain")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Retain { get; set; }

    /// <summary>
    /// Creates text tool output.
    /// </summary>
    public static TurnToolOutput Text(string name, string output, string? @namespace = null) =>
        new()
        {
            Name = name,
            Namespace = @namespace,
            Output = JsonSerializer.SerializeToElement(output)
        };
}
