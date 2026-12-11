namespace JKToolKit.CodexSDK.AppServer;

internal static class ExperimentalApiGuards
{
    internal static void ValidateThreadList(ThreadListOptions options, bool experimentalApiEnabled)
    {
        if (options.AttachedToThreadId is null)
            return;
        if (string.IsNullOrWhiteSpace(options.AttachedToThreadId))
            throw new ArgumentException("AttachedToThreadId cannot be empty or whitespace.", nameof(options));
        if (!experimentalApiEnabled)
            throw new CodexExperimentalApiRequiredException("thread/list.attachedToThreadId");
    }

    internal static void ValidateThreadStart(ThreadStartOptions options, bool experimentalApiEnabled)
    {
        if (!experimentalApiEnabled && options.UseSearchMcp is not null)
            throw new CodexExperimentalApiRequiredException("thread/start.useSearchMcp");

        if (options.Sandbox is not null && !string.IsNullOrWhiteSpace(options.PermissionProfileId))
        {
            throw new ArgumentException("Sandbox and PermissionProfileId cannot both be set.", nameof(options));
        }

        if (options.ProjectId is not null && string.IsNullOrWhiteSpace(options.ProjectId))
        {
            throw new ArgumentException("ProjectId cannot be empty or whitespace.", nameof(options));
        }

        if (!experimentalApiEnabled)
        {
            if (options.AskForApproval is { Granular: not null })
            {
                throw new CodexExperimentalApiRequiredException("askForApproval.granular");
            }

            if (options.ExperimentalRawEvents)
            {
                throw new CodexExperimentalApiRequiredException("thread/start.experimentalRawEvents");
            }

            if (options.DynamicTools is not null)
            {
                throw new CodexExperimentalApiRequiredException("thread/start.dynamicTools");
            }

            if (options.RuntimeWorkspaceRoots is not null)
            {
                throw new CodexExperimentalApiRequiredException("thread/start.runtimeWorkspaceRoots");
            }

            if (options.Environments is not null)
            {
                throw new CodexExperimentalApiRequiredException("thread/start.environments");
            }

            if (!string.IsNullOrWhiteSpace(options.ProjectId))
            {
                throw new CodexExperimentalApiRequiredException("thread/start.projectId");
            }

            if (options.DaybreakEnabled is not null)
            {
                throw new CodexExperimentalApiRequiredException("thread/start.daybreakEnabled");
            }

            if (!string.IsNullOrWhiteSpace(options.PermissionProfileId))
            {
                throw new CodexExperimentalApiRequiredException("thread/start.permissions");
            }
        }
    }

    internal static void ValidateThreadResume(ThreadResumeOptions options, bool experimentalApiEnabled)
    {
        if (!experimentalApiEnabled && options.UseSearchMcp is not null)
            throw new CodexExperimentalApiRequiredException("thread/resume.useSearchMcp");

        if (options.Sandbox is not null && !string.IsNullOrWhiteSpace(options.PermissionProfileId))
        {
            throw new ArgumentException("Sandbox and PermissionProfileId cannot both be set.", nameof(options));
        }

        if (!experimentalApiEnabled)
        {
            if (options.AskForApproval is { Granular: not null })
            {
                throw new CodexExperimentalApiRequiredException("askForApproval.granular");
            }

            if (options.History is not null)
            {
                throw new CodexExperimentalApiRequiredException("thread/resume.history");
            }

            if (!string.IsNullOrWhiteSpace(options.Path))
            {
                throw new CodexExperimentalApiRequiredException("thread/resume.path");
            }

            if (options.RuntimeWorkspaceRoots is not null)
            {
                throw new CodexExperimentalApiRequiredException("thread/resume.runtimeWorkspaceRoots");
            }

            if (options.InitialTurnsPage is not null)
            {
                throw new CodexExperimentalApiRequiredException("thread/resume.initialTurnsPage");
            }

            if (!string.IsNullOrWhiteSpace(options.PermissionProfileId))
            {
                throw new CodexExperimentalApiRequiredException("thread/resume.permissions");
            }
        }
    }

    internal static void ValidateThreadFork(ThreadForkOptions options, bool experimentalApiEnabled)
    {
        if (!experimentalApiEnabled && options.UseSearchMcp is not null)
            throw new CodexExperimentalApiRequiredException("thread/fork.useSearchMcp");

        var hasThreadId = !string.IsNullOrWhiteSpace(options.ThreadId);
        var hasPath = !string.IsNullOrWhiteSpace(options.Path);

        if (!hasThreadId && !hasPath)
        {
            throw new ArgumentException("Either ThreadId or Path must be specified.", nameof(options));
        }

        if (options.Sandbox is not null && !string.IsNullOrWhiteSpace(options.PermissionProfileId))
        {
            throw new ArgumentException("Sandbox and PermissionProfileId cannot both be set.", nameof(options));
        }

        if (!experimentalApiEnabled && hasPath)
        {
            throw new CodexExperimentalApiRequiredException("thread/fork.path");
        }

        if (!experimentalApiEnabled && options.ExperimentalPredictionMode)
        {
            throw new CodexExperimentalApiRequiredException("thread/fork.experimentalPredictionMode");
        }

        if (!experimentalApiEnabled && options.ExperimentalDisablePredictionMcp)
        {
            throw new CodexExperimentalApiRequiredException("thread/fork.experimentalDisablePredictionMcp");
        }

        if (options.ExperimentalDisablePredictionMcp && !options.ExperimentalPredictionMode)
        {
            throw new ArgumentException("ExperimentalDisablePredictionMcp requires ExperimentalPredictionMode to be true.", nameof(options));
        }

        if (options.ExperimentalPredictionMode && options.Ephemeral is not true)
        {
            throw new ArgumentException("ExperimentalPredictionMode requires Ephemeral to be true.", nameof(options));
        }

        if (options.AttachToSource && options.Ephemeral is true)
        {
            throw new ArgumentException("AttachToSource cannot be combined with Ephemeral set to true.", nameof(options));
        }

        if (!experimentalApiEnabled && options.AttachToSource)
        {
            throw new CodexExperimentalApiRequiredException("thread/fork.attachToSource");
        }

        if (options.ExperimentalPredictionMode && (hasPath || !string.IsNullOrWhiteSpace(options.LastTurnId)))
        {
            throw new ArgumentException("ExperimentalPredictionMode cannot be combined with Path or LastTurnId.", nameof(options));
        }

        if (!experimentalApiEnabled && options.AskForApproval is { Granular: not null })
        {
            throw new CodexExperimentalApiRequiredException("askForApproval.granular");
        }

        if (!experimentalApiEnabled && options.RuntimeWorkspaceRoots is not null)
        {
            throw new CodexExperimentalApiRequiredException("thread/fork.runtimeWorkspaceRoots");
        }

        if (!experimentalApiEnabled && !string.IsNullOrWhiteSpace(options.PermissionProfileId))
        {
            throw new CodexExperimentalApiRequiredException("thread/fork.permissions");
        }
    }

    internal static void ValidateTurnStart(TurnStartOptions options, bool experimentalApiEnabled)
    {
        if (options.SandboxPolicy is not null && !string.IsNullOrWhiteSpace(options.PermissionProfileId))
        {
            throw new ArgumentException("SandboxPolicy and PermissionProfileId cannot both be set.", nameof(options));
        }

        if (!experimentalApiEnabled && options.AskForApproval is { Granular: not null })
        {
            throw new CodexExperimentalApiRequiredException("askForApproval.granular");
        }

        if (!experimentalApiEnabled && options.CollaborationMode is not null)
        {
            throw new CodexExperimentalApiRequiredException("turn/start.collaborationMode");
        }

        if (!experimentalApiEnabled && options.CyberAccessProgram is not null)
        {
            throw new CodexExperimentalApiRequiredException("turn/start.cyberAccessProgram");
        }

        if (!experimentalApiEnabled && options.ResponsesApiClientMetadata is not null)
        {
            throw new CodexExperimentalApiRequiredException("turn/start.responsesapiClientMetadata");
        }

        if (!experimentalApiEnabled && options.ResponsesApiClientMetadataPatch is not null)
        {
            throw new CodexExperimentalApiRequiredException("turn/start.responsesapiClientMetadataPatch");
        }

        if (!experimentalApiEnabled && options.AdditionalContext is not null)
        {
            throw new CodexExperimentalApiRequiredException("turn/start.additionalContext");
        }

        if (!experimentalApiEnabled && options.RuntimeWorkspaceRoots is not null)
        {
            throw new CodexExperimentalApiRequiredException("turn/start.runtimeWorkspaceRoots");
        }

        if (!experimentalApiEnabled && options.Environments is not null)
        {
            throw new CodexExperimentalApiRequiredException("turn/start.environments");
        }

        if (!experimentalApiEnabled && !string.IsNullOrWhiteSpace(options.PermissionProfileId))
        {
            throw new CodexExperimentalApiRequiredException("turn/start.permissions");
        }
    }

    internal static void ValidateTurnSteer(TurnSteerOptions options, bool experimentalApiEnabled)
    {
        if (!experimentalApiEnabled && options.ResponsesApiClientMetadata is not null)
        {
            throw new CodexExperimentalApiRequiredException("turn/steer.responsesapiClientMetadata");
        }

        if (!experimentalApiEnabled && options.ResponsesApiClientMetadataPatch is not null)
        {
            throw new CodexExperimentalApiRequiredException("turn/steer.responsesapiClientMetadataPatch");
        }

        if (!experimentalApiEnabled && options.AdditionalContext is not null)
        {
            throw new CodexExperimentalApiRequiredException("turn/steer.additionalContext");
        }
    }
}
