using System.Diagnostics;
using System.Text;

namespace CelloManager.Windows;

public static class Program
{
    [STAThread]
    public static async Task Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException +=
            (_0, e) =>
            {
                if (!e.IsTerminating)
                {
                    return;
                }

                if (Debugger.IsAttached)
                {
                    Console.WriteLine(ToString(e.ExceptionObject, new StringBuilder()));
                    Debugger.Break();
                }
                else
                {
                    File.WriteAllText("crash.txt", ToString(e.ExceptionObject, new StringBuilder()));
                }
            };
        
        Thread thread = Thread.CurrentThread;
        if (thread.GetApartmentState() == ApartmentState.STA)
        {
            await ActullyStartApp(args).ConfigureAwait(false);
        }
        else
        {
            Thread staThread = new(() => _ = ActullyStartApp(args));
            staThread.SetApartmentState(ApartmentState.STA);
            staThread.Start();
            staThread.Join();
        }
    }

    private static string ToString(object e, StringBuilder stringBuilder)
    {
        if (e is AggregateException aggregateException)
        {
            foreach (Exception innterException in aggregateException.InnerExceptions)
            {
                stringBuilder.AppendLine();
                ToString(innterException, stringBuilder);
            }
        }

        if (e is Exception exception)
        {
            stringBuilder.Append(exception);
        }
        
        return e.ToString() ?? "Unbekannter Fehler";
    }
    
    private static async Task ActullyStartApp(string[] args) => await Bootstrapper.StartApp(args).ConfigureAwait(true);
}