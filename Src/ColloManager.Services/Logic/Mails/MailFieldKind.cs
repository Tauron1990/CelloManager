using System.Text.Json.Serialization;

namespace ColloManager.Services.Logic.Mails;

/// <summary>The kinds of fields. The names are part of the stored data.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<MailFieldKind>))]
public enum MailFieldKind
{
    Text = 0,
    MultilineText = 1,
    Number = 2,
    Choice = 3,
    Date = 4,
    YesNo = 5,
}
