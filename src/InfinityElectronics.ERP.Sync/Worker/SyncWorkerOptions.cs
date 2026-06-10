namespace InfinityElectronics.ERP.Sync.Worker;

public sealed class SyncWorkerOptions
{
    public const string SectionName = "Sync";

    /// <summary>
    /// Interval between periodic ERP synchronizations.
    /// </summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// When true, runs a sync immediately on service startup.
    /// </summary>
    public bool RunOnStartup { get; set; } = true;
}
