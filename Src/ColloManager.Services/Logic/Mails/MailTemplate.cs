using System.Collections.Immutable;
using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Mails;

/// <summary>A template for mails, shared by all clients. Its property names are part of the stored data.</summary>
/// <param name="Id">Stays the same when the template is renamed.</param>
/// <param name="Name">Unique without regard to upper and lower case.</param>
/// <param name="Recipient">One mail address, or empty to complete it in the mail program.</param>
/// <param name="Subject">The Scriban template of the subject.</param>
/// <param name="Fields">The general fields.</param>
/// <param name="PositionFields">The fields of each position; without them the mail has no positions.</param>
/// <param name="PositionLine">The Scriban template of the line of each position, empty without position fields.</param>
/// <param name="Text">The Scriban template of the text.</param>
public sealed record MailTemplate(
    EntityId Id,
    string Name,
    string Recipient,
    string Subject,
    ImmutableList<MailField> Fields,
    ImmutableList<MailField> PositionFields,
    string PositionLine,
    string Text) : IHasId
{
    public const int MaxFields = 20;

    public const int MaxPositionFields = 10;

    public const int MaxPositions = 100;

    /// <summary>The start of a new template, which still needs a name.</summary>
    public static MailTemplate CreateExample() => throw new NotImplementedException();

    /// <summary>False if a property was missing in the JSON, which makes it null in spite of its type.</summary>
    public bool IsComplete() => throw new NotImplementedException();

    /// <summary>
    ///     Returns the first reason for the user why the template must not be saved, or null if it is valid. Only the server
    ///     checks the syntax of the texts and compares the name with the other templates.
    /// </summary>
    public string? FindProblem() => throw new NotImplementedException();
}
