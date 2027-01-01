// ReSharper disable All

using System.Diagnostics;
using CelloManager.Core.Logic.Mails;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Mails;
using Xunit;

namespace CelloManager.Core.Tests;

public sealed class MailTemplateLimitTests
{
    /// <summary>A regular expression ignores the cancellation of the template and needs its own limit.</summary>
    [Fact]
    public void SlowRegularExpressionIsStopped()
    {
        MailTemplate template = MailTemplate.CreateExample() with { Text = $"{{{{ positionen }}}}{{{{ '{new string('a', 40)}!' | regex.match '^(a+)+$' }}}}" };
        Stopwatch watch = Stopwatch.StartNew();

        Assert.IsType<ErrorMessage>(MailTemplateRenderer.Preview(template, new DateOnly(2027, 1, 5)).Value);

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(6), $"{watch.Elapsed}");
    }
}
