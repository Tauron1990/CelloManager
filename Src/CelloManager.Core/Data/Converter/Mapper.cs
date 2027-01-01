using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.StockHistory;
using Riok.Mapperly.Abstractions;

namespace CelloManager.Core.Data.Converter;

[Mapper]
public static partial class Mapper
{
    public static partial OptionEntry FromDatabase(this OptionEntryDb entry);

    public static partial SpoolData FromDatabase(this SpoolDataDb data);

    public static partial PendingOrder FromDatabase(this PendingOrderDb data);

    public static partial PriceDefinition FromDatabase(this PriceDefinitionDb data);

    [MapperIgnoreSource(nameof(StockMovementDb.Reverses))]
    public static partial StockMovement FromDatabase(this StockMovementDb data);

    public static partial SpoolDataDb ToDatabase(this SpoolData data);

    public static partial PendingOrderDb ToDatabase(this PendingOrder order);

    public static partial PriceDefinitionDb ToDatabase(this PriceDefinition data);

    private static SpoolName StringToSpoolName(string input) => input;

    private static EntityId StringToEntityId(string input) => EntityId.Parse(input, CultureInfo.InvariantCulture);

    private static SpoolCategory StringToSpoolCategory(string input) => input;

    private static SpoolAmount StringToSpoolAmount(int value) => value;

    private static int PoolAmountToInt(SpoolAmount amount) => amount;

    private static double SpoolLenghtToDouble(SpoolLenght lenght) => lenght;

    private static SpoolLenght DoubleToSpoolLenght(double lenght) => lenght;

    private static SpoolPrice DoubleToSpoolPrice(double price) => price;

    private static double DoubleToSpoolPrice(SpoolPrice price) => price;

    private static PriceName StringToPriceName(string input) => input;

    private static ImmutableList<OrderedSpoolList> StringToOrderedSpoolList(string input)
        => JsonSerializer.Deserialize<ImmutableList<OrderedSpoolList>>(input, SerializerContext.Instance.ImmutableListOrderedSpoolList) ?? ImmutableList<OrderedSpoolList>.Empty;

    private static string OrderedSpoolListToString(ImmutableList<OrderedSpoolList> input)
        => JsonSerializer.Serialize(input, SerializerContext.Instance.ImmutableListOrderedSpoolList);
}