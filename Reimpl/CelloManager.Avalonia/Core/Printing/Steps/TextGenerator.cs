using System;
using System.IO;
using Avalonia.Platform;
using Scriban;
using Scriban.Runtime;

#pragma warning disable S1075

namespace CelloManager.Core.Printing.Steps;

public static class TextGenerator
{
    private static readonly Lazy<Template> DefaultTemplate = new(CreateTemplate);

    private static Template CreateTemplate()
    {
        using Stream stream = AssetLoader.Open(new Uri("avares://CelloManager.Avalonia/Assets/DefaultTemplate.txt"));
        
        return Template.Parse(new StreamReader(stream).ReadToEnd());
    }

    private static TemplateContext ConfigurateContext(PrinterContext printerContext)
    {
        ScriptObject scriptObject = new(StringComparer.Ordinal)
                                    {
                                        { "order", printerContext.Order },
                                        { "pages", printerContext.Pages },
                                        { "uimodel", printerContext.PrintUiModel },
                                    };

        return new TemplateContext(scriptObject, StringComparer.Ordinal);
    }
    
    public static string RenderOrder(PrinterContext context, Template? template = null)
    {
        template ??= DefaultTemplate.Value;
        TemplateContext templateContext = ConfigurateContext(context);
        return template.Render(templateContext);
    }
}