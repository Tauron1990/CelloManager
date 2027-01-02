namespace CelloManager.UI.Hosting.Services;

/// <summary>
///     The frame of the German pages that the server creates itself. A page needs no other file, so that it also works while
///     every other request is rejected.
/// </summary>
public static class NoticePage
{
    private const string Style = """
                                 :root { color-scheme: light dark; --text: #1b1b1f; --back: #f4f4f7; --card: #ffffff; --link: #0b57d0; --line: #c8c8d0; }
                                 @media (prefers-color-scheme: dark) { :root { --text: #e6e6ea; --back: #131316; --card: #1f1f24; --link: #a8c7fa; --line: #45454d; } }
                                 body { margin: 0; padding: 1rem; background: var(--back); color: var(--text); font: 1rem/1.5 system-ui, sans-serif; }
                                 main { max-width: 42rem; margin: 2rem auto; padding: 1rem 1.5rem; background: var(--card); border: 1px solid var(--line); border-radius: .75rem; }
                                 h1 { font-size: 1.4rem; line-height: 1.3; }
                                 h2 { font-size: 1.1rem; }
                                 a { color: var(--link); overflow-wrap: anywhere; }
                                 li { margin: .4rem 0; }
                                 code { overflow-wrap: anywhere; }
                                 """;

    /// <param name="title">Shown as title of the tab and as heading.</param>
    /// <param name="content">HTML below the heading. All values in it must already be encoded.</param>
    public static string Create(string title, string content)
        => $"""
            <!DOCTYPE html>
            <html lang="de">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{title}</title>
            <style>
            {Style}
            </style>
            </head>
            <body>
            <main>
            <h1>{title}</h1>
            {content}</main>
            </body>
            </html>

            """;
}
