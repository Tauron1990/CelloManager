// ReSharper disable All

using System.Reactive.Subjects;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;

namespace CelloManager.UI.Tests;

/// <summary>Keeps the settings in memory and records every request.</summary>
internal sealed class FakeOrderMailManager : IOrderMailManager, IDisposable
{
    public BehaviorSubject<OrderMailSettings> Current { get; } = new(OrderMailSettings.Default);

    public OrderMailResult Result { get; set; } = new OrderMail("a@example.com", "Folien", "Text", "mailto:a@example.com?subject=Folien&body=Text", true);

    /// <summary>The rejection of the server when the settings are saved.</summary>
    public ErrorMessage? Rejection { get; set; }

    /// <summary>Lets every request fail like an unreachable server.</summary>
    public Exception? RequestError { get; set; }

    public List<EntityId> Requested { get; } = [];

    public List<OrderMailSettings> Saved { get; } = [];

    public IObservable<OrderMailSettings> Settings => Current;

    public void Dispose() => Current.Dispose();

    public Task<ErrorMessage?> SaveSettings(OrderMailSettings settings)
    {
        if(RequestError is not null)
        {
            return Task.FromException<ErrorMessage?>(RequestError);
        }

        if(Rejection is null)
        {
            Saved.Add(settings);
            Current.OnNext(settings);
        }

        return Task.FromResult(Rejection);
    }

    public Task<OrderMailResult> CreateMail(EntityId orderId)
    {
        if(RequestError is not null)
        {
            return Task.FromException<OrderMailResult>(RequestError);
        }

        Requested.Add(orderId);
        return Task.FromResult(Result);
    }
}
