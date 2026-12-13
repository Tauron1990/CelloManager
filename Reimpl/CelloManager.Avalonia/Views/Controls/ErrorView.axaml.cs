using System;
using Avalonia.Controls;

namespace CelloManager.Views.Controls;

public partial class ErrorView : UserControl
{
    public ErrorView(Exception exception, bool isStartupFailure)
    {
        InitializeComponent();

        ContextTextBlock.Text = GetContextText(isStartupFailure);
        ErrorTextBlock.Text = exception.Message;
        StackTraceBlock.Text = exception.StackTrace ?? string.Empty;
    }

    public static string GetContextText(bool isStartupFailure)
        => isStartupFailure
            ? "Die Anwendung konnte nicht gestartet werden"
            : "Ein schwerwiegender Fehler ist aufgetreten";
}