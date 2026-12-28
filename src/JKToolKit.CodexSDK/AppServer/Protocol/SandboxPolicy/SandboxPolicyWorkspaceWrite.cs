using System.Text.Json.Serialization;
using System.IO;
using JKToolKit.CodexSDK.Infrastructure.Json;

namespace JKToolKit.CodexSDK.AppServer.Protocol.SandboxPolicy;

public abstract partial record class SandboxPolicy
{
    /// <summary>
    /// Sandbox policy that allows writes to a limited set of roots ("workspace write").
    /// </summary>
    public sealed record class WorkspaceWrite : SandboxPolicy
    {
        private IReadOnlyList<string> _writableRoots = Array.Empty<string>();

        /// <inheritdoc />
        [JsonPropertyName(JsonFieldNames.Type)]
        public override string Type => "workspaceWrite";

        /// <summary>
        /// Gets the explicit writable root directories.
        /// </summary>
        /// <remarks>
        /// The server augments this list with default writable roots such as the current working directory, <c>/tmp</c>
        /// on Unix (unless excluded), and the per-user <c>TMPDIR</c> path (unless excluded).
        /// <para>
        /// Even under writable roots, Codex may force some subpaths to remain read-only for safety (for example <c>.git</c>,
        /// <c>.codex</c>, and <c>.agents</c> under the workspace).
        /// </para>
        /// </remarks>
        [JsonPropertyName("writableRoots")]
        public IReadOnlyList<string> WritableRoots
        {
            get => _writableRoots;
            init => _writableRoots = ValidateAbsolutePaths(value, nameof(WritableRoots));
        }

        /// <summary>
        /// Gets a value indicating whether network access is allowed while this policy is active.
        /// </summary>
        [JsonPropertyName(JsonFieldNames.NetworkAccess)]
        public bool NetworkAccess { get; init; }

        /// <summary>
        /// Gets a value indicating whether the server should exclude the <c>TMPDIR</c> environment variable path
        /// from the set of writable roots.
        /// </summary>
        [JsonPropertyName("excludeTmpdirEnvVar")]
        public bool ExcludeTmpdirEnvVar { get; init; }

        /// <summary>
        /// Gets a value indicating whether the server should exclude <c>/tmp</c> (on Unix) from the set of writable roots.
        /// </summary>
        [JsonPropertyName("excludeSlashTmp")]
        public bool ExcludeSlashTmp { get; init; }

        /// <summary>
        /// Gets optional read-only access controls applied to reads while this policy is active (upstream feature).
        /// </summary>
        /// <remarks>
        /// When set, older Codex app-server builds may reject this field as invalid params.
        /// </remarks>
        [JsonPropertyName("readOnlyAccess")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ReadOnlyAccess? ReadOnlyAccess { get; init; }

        private static IReadOnlyList<string> ValidateAbsolutePaths(IReadOnlyList<string>? paths, string parameterName)
        {
            if (paths is null)
            {
                return Array.Empty<string>();
            }

            foreach (var path in paths)
            {
                if (string.IsNullOrWhiteSpace(path))
                    throw new ArgumentException("Writable roots cannot contain null, empty, or whitespace paths.", parameterName);

                if (!PathCompatibility.IsFullyQualified(path))
                    throw new ArgumentException($"Writable root '{path}' must be an absolute path.", parameterName);
            }

            return paths;
        }
    }
}
