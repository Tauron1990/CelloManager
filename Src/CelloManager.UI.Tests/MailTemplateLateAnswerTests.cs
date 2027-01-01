// ReSharper disable All

using System.Reactive.Linq;
using CelloManager.UI.ViewModels.Foil;
using CelloManager.UI.ViewModels.Mails;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Mails;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class MailTemplateLateAnswerTests : MailTemplateTestContext
{
    /// <summary>The user may cancel and open another template while the server is still saving.</summary>
    [Fact]
    public async Task LateAnswerDoesNotCloseAnotherEditor()
    {
        SlowManager manager = new();
        using MailTemplatesViewModel page = new(Dispatcher, manager, Services.GetRequiredService<OrderMailViewModel>());
        await page.EditCommand.Execute(Template("Erste"));
        Task saving = page.Editor!.SaveCommand.Execute().ForEachAsync(_ => { });
        await page.Editor.CancelCommand.Execute();
        await page.EditCommand.Execute(Template("Zweite"));
        MailTemplateEditorViewModel second = page.Editor!;

        manager.Answer.SetResult(null);
        await saving;

        Assert.Same(second, page.Editor);
    }

    private sealed class SlowManager : IMailTemplateManager
    {
        public TaskCompletionSource<ErrorMessage?> Answer { get; } = new();

        public IObservable<MailTemplateList> Templates => Observable.Return(new MailTemplateList([], true)).Concat(Observable.Never<MailTemplateList>());

        public Task<ErrorMessage?> Save(MailTemplate template) => Answer.Task;

        public Task<bool> Delete(EntityId id) => throw new NotSupportedException();

        public Task<MailPreviewResult> Preview(MailTemplate template) => throw new NotSupportedException();

        public Task<OrderMailResult> CreateMail(EntityId templateId, MailInput input) => throw new NotSupportedException();
    }
}
