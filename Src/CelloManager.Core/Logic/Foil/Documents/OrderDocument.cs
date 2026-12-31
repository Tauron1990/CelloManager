using ColloManager.Services.Data;
using MigraDoc.DocumentObjectModel;

namespace CelloManager.Core.Logic.Foil.Documents;

/// <summary>Shows orders, each on a page of its own and the newest first.</summary>
public static class OrderDocument
{
    public static Document Create(IReadOnlyCollection<PendingOrder> orders, TimeZoneInfo timeZone) => throw new NotImplementedException();
}
