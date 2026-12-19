namespace WinAdmin.Core.Security;

public enum BootstrapStatus
{
    /// <summary>API keys already exist.</summary>
    AlreadyConfigured,

    /// <summary>Created the first admin key from a configured preset (plaintext not returned).</summary>
    CreatedFromPreset,

    /// <summary>No keys and no preset — operator must create a user/key via CLI.</summary>
    RequiresManualSetup,
}
