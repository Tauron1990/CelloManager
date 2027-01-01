using System.Collections.Immutable;

namespace ColloManager.Services.Logic.Mails;

/// <summary>The entry of the templates in the table of options. The type name is part of the stored data.</summary>
public sealed record StoredMailTemplates(ImmutableList<MailTemplate> Templates);
