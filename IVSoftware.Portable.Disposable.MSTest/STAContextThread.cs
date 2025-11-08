using System.Runtime.CompilerServices;

namespace IVSoftware.Portable.Disposable.MSTest.WinForms
{
    using System.Windows.Forms;
    using Size = System.Drawing.Size;

    /// <summary>
    /// Provides an awaitable WinForms STA host for MSTest scenarios.
    /// Accepts either a synchronous or asynchronous delegate and executes
    /// it on a dedicated STA thread once the message loop and Form are ready.
    /// 
    /// Why it matters:
    /// Enables clean, awaitable UI testing without Application.Idle or
    /// cross-thread gymnastics. The test resumes only after the window
    /// closes and the message loop exits.
    /// </summary>
    class STAContextThread
    {
        #region A S Y N C H R O N O U S
        public static STAContextThread Create(RunTestDelegateAsync runTestDlgt, params Enum[] options) => new(runTestDlgt, null, options);
        public static STAContextThread Create(RunTestDelegateAsync runTestDlgt, STAContext context, params Enum[] options) => new(runTestDlgt, context, options);
        #endregion A S Y N C H R O N O U S

        private STAContextThread(Delegate runTestDlgt, STAContext? context, params Enum[] options)
        {
            StartStaThread<STAContextForm>(runTestDlgt, context, options);
        }

        public class STAContextForm : Form
        {
            public STAContextForm(params Enum[] options)
            {
                foreach (var optionUnk in options)
                {
                    switch (optionUnk)
                    {
                        case STAContextOption option:
                            Options = option;
                            break;
                    }
                }
                StartPosition = FormStartPosition.CenterScreen;
                Size = new Size(500, 300);
            }
            protected virtual STAContextOption Options { get; set; }
            protected override void SetVisibleCore(bool value)
            {
                var visibleB4 = Visible;
                base.SetVisibleCore(value && Options.HasFlag(STAContextOption.AllowVisible));
                if(Visible != visibleB4)
                {
                    BeginInvoke(() => 
                    { 
                        TopMost = true;
                        // Sending a benign keystroke gives our window just enough
                        // credential for the activation visuals (and focus) to engage.
                        // Otherwise, Windows is somewhat likely to ignore the request.
                        SendKeys.SendWait("{ESC}"); 
                        TopMost = false;
                        this.CenterCursorInClient();
                    });
                }
            }
            public bool AllowVisible
            {
                get => Options.HasFlag(STAContextOption.AllowVisible);
                set
                {
                    if (!Equals(Options.HasFlag(STAContextOption.AllowVisible), value))
                    {
                        if (value)
                        {
                            Options |= STAContextOption.AllowVisible;
                            BeginInvoke(() => Show());
                        }
                        else
                        {
                            Options &= ~STAContextOption.AllowVisible;
                            BeginInvoke(() => Hide());
                        }
                    }
                }
            }
        }

        private void StartStaThread<T>(Delegate runTestDlgt, STAContext? context, params Enum[] options)
            where T : STAContextForm
        {
            var thread = new Thread(() =>
            {
                var mainWnd =
                    (STAContextForm?)Activator.CreateInstance(typeof(T), [options])
                    ?? throw new NullReferenceException($"Failed to create {typeof(T)}");

                mainWnd.HandleCreated += async (sender, e) =>
                {
                    if (mainWnd.AllowVisible)
                    {   /* G T K */
                    }
                    else
                    {   /* G T K */
                    }

                    if (runTestDlgt is RunTestDelegateAsync asyncDlgt)
                        await asyncDlgt(sender, context ?? new STAContext(sender, options));
                    else
                        throw new NotSupportedException($"Unsupported delegate type {runTestDlgt.GetType().Name}");
                };
                mainWnd.Disposed += (sender, e) =>
                {
                    Application.ExitThread();
                    _tcs.TrySetResult();
                };

                // Now create the handle to launch the form
                // regardless of whether it's hidden or shown.
                _ = mainWnd.Handle;
                Application.Run(mainWnd);
                { }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();
        }
        public TaskAwaiter GetAwaiter() => _tcs.Task.GetAwaiter();
        private readonly TaskCompletionSource _tcs = new(
            // Critical option
            creationOptions: TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>
    /// Flags that modify how the STAContextThread host behaves.
    /// 
    /// The default value (implicit 0) represents None - meaning
    /// the Form is created hidden and runs headless for automated tests.
    /// 
    /// When AllowVisible is set, the message loop permits normal
    /// show-hide-close behavior, allowing the Form to appear
    /// during interactive or visual debugging sessions.
    /// </summary>
    public enum STAContextOption
    {
        /// <summary>
        /// The Form will be shown on screen instead of running hidden.
        /// </summary>
        AllowVisible = 1 << 0,
    }

    /// <summary>
    /// Represents the runtime context passed to delegates executed
    /// within an STAContextThread. Provides access to the live
    /// WinForms Form and any configuration options that shaped
    /// the thread's behavior.
    ///
    /// Why it matters:
    /// Gives test delegates a stable handle to the running Form,
    /// enabling UI interaction and deterministic teardown through
    /// Dispose, without requiring direct ownership of the message loop.
    /// </summary>
    public class STAContext : EventArgs
    {
        public STAContext(object? sender, params Enum[] options)
        {            
            if(sender is Form)
            {
                MainForm = (Form)sender;
                Options = options;
            }
            else throw new NullReferenceException("Window creation failed");
        }

        public Form MainForm { get; internal set; }
        public Enum[] Options { get; }

        /// <summary>
        /// Manually clean up the object, keeping in mind that 
        /// this may trigger a dispose (e.g. by closing the 
        /// MainForm) but is not itself IDisposable.
        /// </summary>
        public virtual void Dispose()
        {
            if(MainForm.Visible)
            {
                MainForm.Close();
            }
            else
            {
                MainForm.Dispose();
            }
        }
    }

    /// <summary>
    /// Canonical delegate for executing tests or setup logic inside a
    /// single-threaded apartment (STA) context.
    ///
    /// This asynchronous form supports awaitable tests and setup routines
    /// that run on a dedicated STA thread with a live WinForms message loop.
    ///
    /// Why it matters:
    /// Provides a uniform, type-safe entry point for asynchronous test methods
    /// launched by STAContextThread or similar UI-bound frameworks, ensuring
    /// thread-safe interaction with WinForms controls.
    /// </summary>
    public delegate Task RunTestDelegateAsync(object? sender, STAContext e);
}
