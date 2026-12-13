using System;
using Avalonia.Controls;

namespace CelloManager.Views.Controls;

public partial class StartUpError : UserControl
{
    public StartUpError(Exception exception)
    {
        InitializeComponent();
        
        ErrorTextBlock.Text = exception.Message;
        StackTraceBlock.Text = exception.StackTrace;
    }
}