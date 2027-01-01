using System.Collections.Frozen;
using System.Text;
using System.Text.RegularExpressions;
using ColloManager.Services.Logic.Mails;

namespace CelloManager.UI.ViewModels.Mails;

/// <summary>Finds the placeholders in the texts of a template. Scriban itself is only available on the server.</summary>
public static partial class MailPlaceholderReferences
{
    private const int TimeoutMilliseconds = 1000;

    // The members of these are functions of Scriban or belong to the list itself, not to a position.
    private static readonly FrozenSet<string> ForeignOwners = FrozenSet.Create(
        StringComparer.Ordinal,
        MailRules.PositionListPlaceholder, "array", "date", "html", "math", "object", "regex", "string", "timespan");

    /// <summary>Renames all placeholders together, so that they can also be exchanged.</summary>
    /// <param name="text">The text of the template.</param>
    /// <param name="variables">The new names of placeholders like <c>{{ name }}</c>.</param>
    /// <param name="members">The new names of placeholders like <c>{{ position.name }}</c>.</param>
    public static string Rename(string text, IReadOnlyDictionary<string, string> variables, IReadOnlyDictionary<string, string> members)
    {
        StringBuilder result = new();
        int end = 0;
        foreach (Reference reference in Find(text))
        {
            if(!(reference.IsMember ? members : variables).TryGetValue(reference.Name, out string? name))
            {
                continue;
            }

            result.Append(text, end, reference.Index - end).Append(name);
            end = reference.Index + reference.Name.Length;
        }

        return result.Append(text, end, text.Length - end).ToString();
    }

    public static bool UsesVariable(string text, string name) => Uses(text, name, isMember: false);

    public static bool UsesMember(string text, string name) => Uses(text, name, isMember: true);

    private static bool Uses(string text, string name, bool isMember)
        => Find(text).Any(reference => reference.IsMember == isMember && string.Equals(reference.Name, name, StringComparison.Ordinal));

    private static IEnumerable<Reference> Find(string text) => BlockPattern().Matches(text).SelectMany(FindInBlock);

    private static IEnumerable<Reference> FindInBlock(Match block)
    {
        bool isMember = false;
        string owner = string.Empty;
        foreach (Capture token in block.Groups["token"].Captures)
        {
            char first = token.Value[0];
            if(char.IsWhiteSpace(first))
            {
                continue;
            }

            if(first == '.')
            {
                // Two dots are a range.
                isMember = !isMember;
                continue;
            }

            if(IsNameStart(first) && !(isMember && ForeignOwners.Contains(owner)))
            {
                yield return new Reference(token.Index, token.Value, isMember);
            }

            // "?." also accesses a member.
            if(first != '?')
            {
                owner = token.Value;
            }

            isMember = false;
        }
    }

    private static bool IsNameStart(char character) => character == '_' || char.IsLetter(character);

    // Literal blocks, then blocks with code. Strings and comments are tokens of their own, so that nothing in them is a name
    // or the end of the block. A local variable of Scriban starts with a dollar sign.
    [GeneratedRegex(
        """
        \{%\{ .*? (\}%\} | \z)
        | \{\{ (?<token>
              (?!\}\})
              (?> "(\\. | [^"\\])*("|\z) | '(\\. | [^'\\])*('|\z) | `[^`]*(`|\z)
                | \#\# .*? (\#\#|(?=\}\})|\z) | \# .*? (?=\n|\}\}|\z)
                | [$@]*\w+ | \s+ | . )
          )*
        """,
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture | RegexOptions.IgnorePatternWhitespace | RegexOptions.Singleline,
        TimeoutMilliseconds)]
    private static partial Regex BlockPattern();

    private readonly record struct Reference(int Index, string Name, bool IsMember);
}
