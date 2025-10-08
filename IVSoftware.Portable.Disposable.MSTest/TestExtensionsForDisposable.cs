using Application = System.Windows.Forms.Application;

namespace IVSoftware.Portable.Disposable.MSTest
{
    public delegate Task STAMethod();
    internal static class TestExtensionsForDisposable
    {
        /// <summary>
        /// Executes an async delegate on its own STA thread.
        /// Ensures a message pump is available for WinForms/WPF objects.
        /// </summary>
        public static Task RunInSTAThreadAsync(this STAMethod asyncAction)
        {
            var tcs = new TaskCompletionSource<object?>();

            var thread = new Thread(async () =>
            {
                try
                {
                    // Install a message pump for WinForms SynchronizationContext
                    Application.Idle += async (_, __) =>
                    {
                        try
                        {
                            await asyncAction();
                            Application.ExitThread();
                            tcs.SetResult(null);
                        }
                        catch (Exception ex)
                        {
                            tcs.SetException(ex);
                        }
                    };
                    Application.Run(); // start pump
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            });

            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();

            return tcs.Task;
        }
    }
}
