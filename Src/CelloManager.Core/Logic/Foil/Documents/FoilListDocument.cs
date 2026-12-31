using ColloManager.Services.Data;
using MigraDoc.DocumentObjectModel;

namespace CelloManager.Core.Logic.Foil.Documents;

/// <summary>Lists the stock of all foils, on request with an empty column for counting.</summary>
public static class FoilListDocument
{
    public static Document Create(IReadOnlyCollection<SpoolData> foils, DateTimeOffset created, bool forCounting) => throw new NotImplementedException();
}
