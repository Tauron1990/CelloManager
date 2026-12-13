using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Material.Dialog;
using Material.Dialog.Interfaces;

namespace CelloManager.Views.Controls;

public partial class LoadingDialog : UserControl
{
    public LoadingDialog()
    {
        InitializeComponent();
    }

    public static async Task ShowLoadingDialogAsync(MainWindow window, StartUpTask startUpTask)
    {
        IDialogWindow<DialogResult> dialogWrapper = DialogHelper.CreateCustomDialog(new CustomDialogBuilderParams
                                                                                    {
                                                                                        ContentHeader = "Starte",
                                                                                        Content = new LoadingDialog(),
                                                                                        StartupLocation = WindowStartupLocation.CenterOwner,
                                                                                        Borderless = true,
                                                                                    });
        Window dialog = dialogWrapper.GetWindow();
        dialog.CanResize = false;
        dialog.ShowInTaskbar = false;
        dialog.Closing += (_, args) =>
                          {
                              if(!args.IsProgrammatic)
                              {
                                  args.Cancel = true;
                              }
                          };
        TaskCompletionSource dialogClosed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        dialog.Closed += (_, _) => dialogClosed.TrySetResult();

        dialog.Show(window);
        
        Task dialogTask = dialogClosed.Task;
        try
        {
            await startUpTask.HostStartUpTask.ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            if (startUpTask.StartupFailureHandler is not null)
            {
                await startUpTask.StartupFailureHandler(exception).ConfigureAwait(true);
                return;
            }

            throw;
        }

        dialog.Close();
        await dialogTask.ConfigureAwait(true);
    }
}