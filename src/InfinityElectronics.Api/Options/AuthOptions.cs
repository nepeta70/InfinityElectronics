using System.ComponentModel.DataAnnotations;

namespace InfinityElectronics.Api.Options;

public record AuthOptions
{
    public const string SectionName = "Auth";

    [Required(AllowEmptyStrings = false)]
    [Url]
    public string Authority { get; init; } = default!;

    [Required(AllowEmptyStrings = false)]
    public string Audience { get; init; } = default!;
}