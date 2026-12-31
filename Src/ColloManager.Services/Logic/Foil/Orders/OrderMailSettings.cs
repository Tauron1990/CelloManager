namespace ColloManager.Services.Logic.Foil.Orders;

/// <summary>The settings of the order mail, shared by all clients. The type name is part of the stored data.</summary>
/// <param name="Recipient">One mail address, or empty to complete it in the mail program.</param>
/// <param name="Subject">The plain subject.</param>
/// <param name="Salutation">The salutation, available to the template as a variable.</param>
/// <param name="Template">The Scriban template of the text.</param>
/// <param name="OpenOnOrder">Opens the mail directly after an order was placed.</param>
public sealed record OrderMailSettings(string Recipient, string Subject, string Salutation, string Template, bool OpenOnOrder)
{
    public const int MaxLineLength = 200;

    public const int MaxTemplateLength = 10_000;

    // The line endings of a raw string follow the source file.
    private static readonly string DefaultTemplate = """
        {{ anrede }}

        bitte liefern Sie:
        {{~ for kategorie in kategorien ~}}

        {{ kategorie.name }}
        {{~ for folie in kategorie.folien ~}}
          {{ folie.name }}: {{ folie.menge }}
        {{~ end ~}}
        {{~ end ~}}

        Mit freundlichen Grüßen
        """.ReplaceLineEndings("\n");

    public static OrderMailSettings Default { get; } = new(string.Empty, "Folienbestellung", "Guten Tag,", DefaultTemplate, false);
}
