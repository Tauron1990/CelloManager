using Scriban;
using Scriban.Parsing;
using Scriban.Runtime;
using Scriban.Syntax;

namespace CelloManager.Core.Logic.Mails;

/// <summary>Renders the Scriban templates of mails with limits, so that a template cannot block the server.</summary>
internal static class TemplateText
{
    public const int MaxLength = 100_000;

    public static readonly TimeSpan MaxDuration = TimeSpan.FromSeconds(2);

    private const int MaxIterations = 10_000;

    // Only explicitly added values are reachable from the template; it has no access to .NET objects or files.
    public static TemplateContext CreateContext(ScriptObject variables, CancellationToken cancellationToken)
    {
        TemplateContext context = new(StringComparer.Ordinal)
                                  {
                                      StrictVariables = true,
                                      EnableRelaxedMemberAccess = false,
                                      LoopLimit = MaxIterations,
                                      OutputLimit = MaxLength,
                                      OnOutputLimit = ScriptLimitBehavior.Throw,
                                      CancellationToken = cancellationToken,
                                      // A running regular expression ignores the cancellation.
                                      RegexTimeOut = MaxDuration,
                                  };
        context.PushGlobal(variables);
        return context;
    }

    /// <summary>Returns the text with <c>\n</c> as line end. With a <paramref name="name" /> each error starts with it.</summary>
    public static string Render(string template, TemplateContext context, string? name = null)
    {
        Template parsed = Template.Parse(template);
        if(parsed.HasErrors)
        {
            throw new TemplateTextException(string.Join(
                Environment.NewLine,
                parsed.Messages.Where(message => message.Type == ParserMessageType.Error).Select(message => Describe(name, message.Span, message.Message))));
        }

        try
        {
            return parsed.Render(context).ReplaceLineEndings("\n");
        }
        catch (ScriptAbortException error)
        {
            string prefix = name is null ? string.Empty : $"{name}: ";
            throw new TemplateTextException($"{prefix}Das Erzeugen des Textes dauert zu lange.", error);
        }
        catch (ScriptRuntimeException error)
        {
            throw new TemplateTextException(Describe(name, error.Span, error.OriginalMessage), error);
        }
    }

    private static string Describe(string? name, SourceSpan span, string message)
    {
        string prefix = name is null ? string.Empty : $"{name}, ";
        return $"{prefix}Zeile {span.Start.Line + 1}, Spalte {span.Start.Column + 1}: {message}";
    }
}
