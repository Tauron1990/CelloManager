namespace ColloManager.Services.Logic.Jobs;

/// <summary>
///     The rules for the input, shared by the form and the server. Each check returns the reason for the user, or null if
///     the value is valid. The reasons never contain the input, because they may be logged.
/// </summary>
public static class JobRules
{
    public const int MaxNameLength = 50;

    public const int MaxCustomerLength = 100;

    public const int MaxLabelLength = 50;

    public const int MaxParts = 20;

    public const int MinSize = 1;

    public const int MaxSize = 200;

    public const int MaxSheets = 1_000_000;

    /// <summary>Number of completed jobs that are shown at first and added each time.</summary>
    public const int PageSize = 50;

    public static string? CheckName(string? name) => throw new NotImplementedException();

    public static string? CheckCustomer(string? customer) => throw new NotImplementedException();

    public static string? CheckLabel(string? label) => throw new NotImplementedException();

    /// <summary>Checks the width or length of a sheet in centimeters.</summary>
    public static string? CheckSize(decimal size) => throw new NotImplementedException();

    public static string? CheckSheets(int sheets) => throw new NotImplementedException();

    public static string? CheckParts(IReadOnlyCollection<JobPart> parts) => throw new NotImplementedException();

    /// <summary>Removes surrounding spaces; an empty text becomes null.</summary>
    public static string? Normalize(string? text) => throw new NotImplementedException();
}
