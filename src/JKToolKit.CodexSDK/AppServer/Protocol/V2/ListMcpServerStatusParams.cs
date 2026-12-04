using System.Text.Json.Serialization;
using JKToolKit.CodexSDK.Infrastructure.Json;

namespace JKToolKit.CodexSDK.AppServer.Protocol.V2;

/// <summary>
/// Wire parameters for the <c>mcpServerStatus/list</c> request (v2 protocol).
/// </summary>
public sealed record class ListMcpServerStatusParams
{
    /// <summary>
    /// Gets an optional pagination cursor returned by a previous call.
    /// </summary>
    [JsonPropertyName(JsonFieldNames.Cursor)]
    public string? Cursor { get; init; }

    /// <summary>
    /// Gets an optional page size; defaults to a server-defined value.
    /// </summary>
    [JsonPropertyName(JsonFieldNames.Limit)]
    public int? Limit { get; init; }

    /// <summary>
    /// Gets the optional MCP inventory detail level.
    /// </summary>
    [JsonPropertyName(JsonFieldNames.Detail)]
    public string? Detail { get; init; }

    /// <summary>
    /// Gets an optional thread id used to include thread/project-scoped MCP configuration.
    /// </summary>
    [JsonPropertyName(JsonFieldNames.ThreadId)]
    public string? ThreadId { get; init; }

    /// <summary>
    /// Gets an optional server name used to limit discovery to one MCP server.
    /// </summary>
    [JsonPropertyName(JsonFieldNames.ServerName)]
    public string? ServerName { get; init; }

    /// <summary>Gets the optional connector ID used to filter tools within selected servers.</summary>
    [JsonPropertyName("connectorId")]
    public string? ConnectorId { get; init; }

    /// <summary>Gets the registration scope, requiring a server name and thread id.</summary>
    [JsonPropertyName(JsonFieldNames.EnvironmentId)]
    public string? EnvironmentId { get; init; }
}
