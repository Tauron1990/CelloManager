using System.Collections.Immutable;

namespace ColloManager.Services.Logic.Mails;

/// <summary>All mail templates.</summary>
/// <param name="Templates">In no particular order; empty if the stored templates are unreadable.</param>
/// <param name="IsReadable">False if the stored templates are unreadable. Nothing can be saved then, so that they are not overwritten.</param>
public sealed record MailTemplateList(ImmutableList<MailTemplate> Templates, bool IsReadable)
{
    public const int MaxTemplates = 100;

    // The generated equality would compare only the references of the lists.
    public bool Equals(MailTemplateList? other) => other is not null && IsReadable == other.IsReadable && Templates.SequenceEqual(other.Templates);

    public override int GetHashCode() => Templates.Aggregate(IsReadable.GetHashCode(), HashCode.Combine);
}
