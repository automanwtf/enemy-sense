using SPTarkov.Server.Core.Models.Spt.Mod;
using SemanticVersioning;

namespace EnemySense;

/// <summary>
/// SPT 服务器要求的 mod 元数据。每个 mod 必须且只能有一个 IModMetadata 实现。
/// </summary>
public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.wtf.enemysense";

    public string Name { get; init; } = "EnemySense";

    public string Author { get; init; } = "wtf";

    public List<string>? Contributors { get; init; } = new() { "WorkBuddy" };

    public SemanticVersioning.Version Version { get; init; } = new("1.0.0", false);

    public SemanticVersioning.Range SptVersion { get; init; } = new(">=5.0.1 <5.1.0", false);

    public bool HasPrepatcher { get; init; }

    public List<string>? Incompatibilities { get; init; }

    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }

    public string? Url { get; init; }

    public string License { get; init; } = "MIT";
}
