using ColloManager.Services;
using ColloManager.Services.Logic.Https;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Https;

/// <summary>Announces on every page that a certificate expires and somebody has to do something.</summary>
public sealed partial class HttpsNoticeViewModel : ViewModelBase
{
    public HttpsNoticeViewModel(ErrorDispatcher errorDispatcher, IHttpsManager httpsManager)
        : base(errorDispatcher)
        => _statusHelper = httpsManager.Status
                                       .ObserveOnUserInterface()
                                       .ToProperty(this, t => t.Status)
                                       .DisposeWith(CompositeDisposable);

    [ObservableAsProperty]
    public partial HttpsStatus? Status { get; }

    public string? Text => Status?.Expiry is { } expiry ? HttpsTexts.DescribeExpiry(expiry) : null;
}
