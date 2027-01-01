using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Logging;
using DynamicData;

namespace CelloManager.UI.ViewModels.Logging;

public sealed partial class MessagesViewModel : ViewModelBase
{
    public MessagesViewModel(ErrorDispatcher errorDispatcher, ClientMessageLog clientLog, IServerLogManager serverLog)
        : base(errorDispatcher)
    {
        _messagesHelper = clientLog
                         .Entries
                         .Transform(entry => MessageModel.Create(entry, "Browser"))
                         .Merge(serverLog.Entries.Transform(entry => MessageModel.Create(entry, MessageModel.ServerOrigin)))
                         .ObserveOnUserInterface()
                         .ToCollection()
                         .Select(SortByTime)
                         .ToProperty(this, t => t.Messages, [])
                         .DisposeWith(CompositeDisposable);
    }

    [ObservableAsProperty]
    public partial IReadOnlyList<MessageModel> Messages { get; }

    private static IReadOnlyList<MessageModel> SortByTime(IReadOnlyCollection<MessageModel> messages)
        => [.. messages.OrderByDescending(message => message.Time)];
}
