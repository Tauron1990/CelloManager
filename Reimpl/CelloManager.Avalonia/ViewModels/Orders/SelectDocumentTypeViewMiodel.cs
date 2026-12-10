using System;
using CelloManager.Core.Printing;
using ReactiveUI.SourceGenerators;

namespace CelloManager.ViewModels.Orders;

public sealed partial class SelectDocumentTypeViewMiodel(Action<DocumentType> close) : ViewModelBase
{
    [ReactiveCommand]
    private void NewImage() => close(DocumentType.Image);
    
    [ReactiveCommand]
    private void NewText() => close(DocumentType.Text);
    
    [ReactiveCommand]
    private void NewPdf() => close(DocumentType.Pdf);
    
    [ReactiveCommand]
    private void NewPrint() => close(DocumentType.Print);
    
    [ReactiveCommand]
    private void NewMail() => close(DocumentType.Mail);
    
    [ReactiveCommand]
    private void NewNone() => close(DocumentType.None);
    
    
    
}