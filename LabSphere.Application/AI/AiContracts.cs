using System.ComponentModel.DataAnnotations;
using LabSphere.Application.Common;
namespace LabSphere.Application.AI;
public sealed record AiProviderOption(string Key, string Name, string Model, bool Enabled, bool External, bool Vision=false, string ProviderType="");
public sealed record AiSource(string Label, string? Kind = null, Guid? RecordId = null, Guid? FileId = null, long? PubChemCid = null);
public sealed record AiTurn(string Question, string Answer, string Provider, string Model, string Scope, DateTimeOffset CreatedAt, IReadOnlyList<AiSource> Sources, string? ProtectedEvidence=null, IReadOnlyList<string>? RetainedNames=null);
public sealed record AiThread(Guid Id, string Title, DateTimeOffset UpdatedAt);
public sealed record AiRecordOption(Guid Id, string Kind, string Label);
public sealed record AiFileOption(Guid Id, string Name);
public sealed record AiPage(IReadOnlyList<AiThread> Threads, Guid? ConversationId, IReadOnlyList<AiTurn> Turns,
    IReadOnlyList<AiProviderOption> Providers, IReadOnlyList<AiRecordOption> Records, IReadOnlyList<AiFileOption> Files, AiRequest Form, bool PubChemEnabled, IReadOnlyList<string> RetainedFiles, bool OcrConfigured);
public sealed class AiRequest
{
    public Guid? ConversationId { get; set; }
    [Required, StringLength(3000)] public string Question { get; set; } = "";
    [Required, StringLength(60)] public string Provider { get; set; } = "ollama";
    [Required, StringLength(20)] public string Scope { get; set; } = "general";
    [Required, StringLength(20)] public string Mode { get; set; } = "answer";
    [StringLength(100)] public string? Search { get; set; }
    public Guid? RecordId { get; set; }
    public Guid? FileId { get; set; }
    [StringLength(100)] public string? Compound { get; set; }
    public bool ExternalConsent { get; set; }
    public bool IncludeHistory { get; set; } = false;
    public bool RememberEvidence { get; set; }
    public bool ReuseEvidence { get; set; }
}
public sealed record AiMessage(string Role, string Content, string? ImageBase64=null, string? ImageMime=null);
public interface IAiProvider
{
    IReadOnlyList<AiProviderOption> Options();
    Task<string> GenerateAsync(string provider, string instructions, IReadOnlyList<AiMessage> messages, CancellationToken ct, Func<string,CancellationToken,Task>? onDelta=null);
}
public interface IAiAssistant
{
    Task<Result<AiPage>> PageAsync(Guid org, Guid? conversation, Guid? recordId, string? search, CancellationToken ct);
    Task<Result<AiThread>> AskAsync(Guid org, AiRequest request, IReadOnlyList<LabSphere.Application.Operations.DocumentBytes> uploads, CancellationToken ct,
        Func<string,CancellationToken,Task>? onDelta=null, Func<string,CancellationToken,Task>? onProgress=null);
    Task<Result<AiThread>> ForgetEvidenceAsync(Guid org, Guid conversation, CancellationToken ct);
    Task<Result<AiThread>> DeleteAsync(Guid org, Guid conversation, CancellationToken ct);
}
