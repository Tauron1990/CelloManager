using System.Globalization;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;

namespace ColloManager.Services;

public static class ReadySpoolSorter
{
    public static readonly IComparer<SpoolName> NameSorter = new NameComparer();

    public static readonly IComparer<ReadySpoolModel> ModelSorter = Comparer<ReadySpoolModel>.Create(Comparison);

    public static readonly IComparer<SpoolCategory> CategorySorter = Comparer<SpoolCategory>.Create((x, y) => x.CompareTo(y));

    public static readonly IComparer<ReadySpoolModel> CategoryModelSorter = Comparer<ReadySpoolModel>.Create(CatComparison);

    private static int Comparison(ReadySpoolModel x, ReadySpoolModel y)
        => NameSorter.Compare(x.Name, y.Name);

    private static int CatComparison(ReadySpoolModel x, ReadySpoolModel y)
        => CategorySorter.Compare(x.Category, y.Category);
    
    private sealed class NameComparer : IComparer<SpoolName>, IComparer<string>
    {
        public int Compare(SpoolName? x, SpoolName? y) => Compare(x?.ToString(CultureInfo.InvariantCulture), y?.ToString(CultureInfo.InvariantCulture));
        
        public int Compare(string? x, string? y)
        {
            if (ReferenceEquals(x, y))
            {
                return 0;
            }

            if (x is null)
            {
                return -1;
            }

            if (y is null)
            {
                return 1;
            }

            double digit1 = ExtractDigit(x);
            double digit2 = ExtractDigit(y);

            // ReSharper disable CompareOfFloatsByEqualityOperator
            #pragma warning disable S1244
            if (digit1 != -1 && digit2 != -1)
                #pragma warning restore S1244
                // ReSharper restore CompareOfFloatsByEqualityOperator
            {
                return digit2.CompareTo(digit1);
            }

            // ReSharper disable once StringCompareToIsCultureSpecific
            return x.CompareTo(y);
        }

        private static double ExtractDigit(string name)
        {
            int count = name.Count(c => char.IsDigit(c) || c == ',');
            if (count == 0)
            {
                return -1;
            }

            if (double.TryParse(name.AsSpan()[..count], NumberStyles.Any, CultureInfo.CurrentUICulture, out double result))
            {
                return result;
            }

            return -1;
        }
    }
}