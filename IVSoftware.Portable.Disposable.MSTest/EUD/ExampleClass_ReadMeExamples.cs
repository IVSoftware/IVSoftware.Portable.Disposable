using IVSoftware.Portable.Disposable.MSTest.WinForms;
using IVSoftware.WinOS.MSTest.Extensions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;

#if (false || USE_MOCK_BUTTON)
using Button = IVSoftware.Portable.Disposable.MSTest.Mock.Button;
#elif (true || USE_WINFORMS_BUTTON)
using Button = System.Windows.Forms.Button;
#endif
using ExampleClass = Microsoft.VisualStudio.TestTools.UnitTesting.TestClassAttribute;
using ExampleMethod = Microsoft.VisualStudio.TestTools.UnitTesting.TestMethodAttribute;

namespace IVSoftware.Portable.Disposable.MSTest.EUD;

[ExampleClass]
public class ExampleClass_ReadMeExamples
{
    /// <summary>
    /// The "Hello World" demo using the simplest syntax: inlining 
    /// the WithOnDispose extension in order to "state from the beginning"
    /// how cleanup will occur.
    /// </summary>
    [ExampleMethod, Expected(expected: @"
00:00.0000 Beginning block
00:01.0118 Hello! - Context disposed.", idempotent: false)]
    public async Task Example_WithOnDispose_Simple()
    {
        string actual, expected;
        var builder = new List<string>();
        var stopwatch = new Stopwatch();

        using (this.WithOnDispose(
            onDispose: ((sender, e) =>
            {
                builder.Add(stopwatch.WriteLine("Hello! - Context disposed."));
            })))
        {
            builder.Add(stopwatch.WriteLine("Beginning block", restart: true));
            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        expected = string.Join(Environment.NewLine, builder);
        { } // <- L O O K
    }

    /// <summary>
    /// Solution for common event lifetime problems:
    /// - Unsubscribing short-lived += handlers, especially in test scopes.
    /// - Repeated try-finally blocks where the -= gets buried or forgotten.
    /// - By leading with the dispose contract, intent and cleanup remain explicit.
    /// </summary>
    [ExampleMethod, Expected(expected: @" 
00:00.0000 Beginning block
00:00.0068 Count = 1
00:00.2776 Count = 2
00:00.5382 Count = 3
00:00.7991 Count = 4
00:01.0661 Count = 5
00:01.0696 Context disposed
00:01.0708 After the additional out-of-scope click the count remains at 5.", idempotent: false)]
    public async Task Example_WithOnDispose_EventsAsync()
    {
        await STAContextThread.Create(OnRunTest, STAContextOption.AllowVisible);
        { } // <- D O N E

        async Task OnRunTest(object? sender, STAContext context)
        {
            Stopwatch stopwatch = new();
            string actual, expected;
            var btn = new Button();
            int clickCount = 0;
            var builder = new List<string>();

            using (this.WithOnDispose(
                onInit: ((sender, e) =>
                {
                    builder.Add(stopwatch.WriteLine("Beginning block", restart: true));
                    btn.Click += localOnClick;
                }),
                onDispose: ((sender, e) =>
                {
                    btn.Click -= localOnClick;
                    builder.Add(stopwatch.WriteLine("Context disposed"));
                })))
            {
                // Simulate multiple clicks within the active lifetime.
                btn.PerformClick();
                for (int i = 2; i <= 5; i++)
                {
                    await Task.Delay(TimeSpan.FromSeconds(0.25));
                    btn.PerformClick();
                }
                Assert.AreEqual(5, clickCount, "Expecting 5 clicks while subscribed.");
            }

            // One extra click after scope should not increment count.
            btn.PerformClick();
            builder.Add(stopwatch.WriteLine(
                $"After the additional out-of-scope click the count remains at {clickCount}."));

            Assert.AreEqual(5, clickCount, "Expecting count is unfazed - the event has been unsubscribed.");

            void localOnClick(object? sender, EventArgs e)
            {
                builder.Add(stopwatch.WriteLine($"Count = {++clickCount}"));
            }
            expected = string.Join(Environment.NewLine, builder);
            { } // <- L O O K

            // Critical! Say we're done.
            context.Dispose();
        }
    }

    /// <summary>
    /// Demonstrates the WaitCursor "pathology" caused by overlapping async
    /// operations that independently set and clear the cursor state.
    ///
    /// Confirms:
    /// - Each nested async method manipulates the cursor without coordination.
    /// - The WaitCursor disappears prematurely when inner scopes complete.
    /// - The UI flickers between busy and idle despite ongoing work.
    ///
    /// Why it matters:
    /// Exposes how naive cursor management across overlapping async scopes
    /// produces race conditions and non-deterministic UI state.
    /// </summary>
    [ExampleMethod, Expected(@" 
00:00.0000 Main Form (Not Busy)
00:01.0145 Busy:  OuterMethod
00:01.0172 CursorChanged: WaitCursor
00:02.0320 Still busy:  InnerMethod
00:02.5392 CursorChanged: Default
00:02.5417 Busy: Lost Wait Cursor:  InnerMethod
00:04.5475 Main Form (Not Busy)  OuterMethod")]
    public async Task Example_WaitCursorPathology()
    {
        await STAContextThread.Create(OnRunTest, STAContextOption.AllowVisible);
        { } // <- D O N E

        async Task OnRunTest(object? sender, STAContext context)
        {
            var stopwatch = Stopwatch.StartNew();

            context.MainForm.Text = "The Case of the Vanishing Cursor";
            await Task.Delay(TimeSpan.FromSeconds(2));

            Debug.Assert(
                !context.MainForm.InvokeRequired,
                "Expecting UI thread synchronization context.");

            string actual, expected;
            // For the test result
            List<string>
                wcBuilder = new();

            context.MainForm.CursorChanged += (sender, e) =>
            {
                // Record elapsed time and current cursor state
                string state = context.MainForm.Cursor == Cursors.WaitCursor
                    ? "WaitCursor"
                    : "Default";

                wcBuilder.Add(stopwatch.WriteLine($"CursorChanged: {state}"));
            };
            var tasks = new List<Task>();

            async Task OuterMethod()
            {
                try
                {
                    wcBuilder.Add((context.MainForm.Text = stopwatch.WriteLine($"Main Form (Not Busy)", restart: true)));
                    await Task.Delay(TimeSpan.FromSeconds(1));
                    wcBuilder.Add(context.MainForm.Text = stopwatch.WriteLine($"Busy:  {nameof(OuterMethod)}"));
                    context.MainForm.Cursor = Cursors.WaitCursor;
                    await Task.Delay(TimeSpan.FromSeconds(1));
                    await InnerMethod();
                    await Task.Delay(TimeSpan.FromSeconds(2));
                }
                finally
                {
                    context.MainForm.Cursor = Cursors.Default;
                    wcBuilder.Add(context.MainForm.Text = stopwatch.WriteLine($"Main Form (Not Busy)  {nameof(OuterMethod)}"));
                    await Task.Delay(TimeSpan.FromSeconds(1));
                }
            }
            async Task InnerMethod()
            {
                try
                {
                    wcBuilder.Add(context.MainForm.Text = stopwatch.WriteLine($"Still busy:  {nameof(InnerMethod)}"));
                    context.MainForm.Cursor = Cursors.WaitCursor;
                    await Task.Delay(TimeSpan.FromSeconds(0.5));
                }
                finally
                {
                    context.MainForm.Cursor = Cursors.Default;
                    wcBuilder.Add(context.MainForm.Text = stopwatch.WriteLine($"Busy: Lost Wait Cursor:  {nameof(InnerMethod)}"));
                }
            }

            // Run the test
            await OuterMethod();

            actual = string.Join(Environment.NewLine, wcBuilder);
            { } // <- L O O K

            // Critical! Say we're done.
            context.Dispose();
        }
    }

    [ExampleMethod, Expected(@"
00:00.0000 Main Form (Not Busy)
00:01.0241 CursorChanged: WaitCursor
00:01.0273 Busy:  OuterMethod
00:02.0394 Still busy:  InnerMethod
00:04.5684 CursorChanged: Default
00:04.5731 Main Form (Not Busy)  OuterMethod")]
    public async Task Example_WaitCursorPathologySolved()
    {
        await STAContextThread.Create(OnRunTest, STAContextOption.AllowVisible);
        { } // <- D O N E

        async Task OnRunTest(object? sender, STAContext context)
        {
            // For the test results
            string actual, expected;
            var wcBuilder = new List<string>();
            var stopwatch = Stopwatch.StartNew();

            context.MainForm.Text = "The Vanishing Cursor Mystery Solved!";
            await Task.Delay(TimeSpan.FromSeconds(2));

            // DHost:
            // - In this case scoped to be visible to both methods.
            // - In practice, is often a static dispenser of non-static contexts.
            var dhostWaitCursor = DisposableHost.Create(
                onInit: (sender, e) =>
                {
                    context.MainForm.Cursor = Cursors.WaitCursor;
                },
                onDispose: (sender, e) =>
                {
                    context.MainForm.Cursor = Cursors.Default;
                    context.MainForm.NudgeCursor(revert: true);
                },
                name: "DHost for Wait Cursor");


            context.MainForm.CursorChanged += (sender, e) =>
            {
                // Record elapsed time and current cursor state
                string state = context.MainForm.Cursor == Cursors.WaitCursor
                    ? "WaitCursor"
                    : "Default";

                wcBuilder.Add(stopwatch.WriteLine($"CursorChanged: {state}"));
            };
            var tasks = new List<Task>();

            async Task OuterMethod()
            {
                // try-finally no longer needed for wait cursor

                wcBuilder.Add((context.MainForm.Text = stopwatch.WriteLine($"Main Form (Not Busy)", restart: true)));
                await Task.Delay(TimeSpan.FromSeconds(1));

                // Busy
                using (var token = dhostWaitCursor.GetToken())
                {

                    wcBuilder.Add(context.MainForm.Text = stopwatch.WriteLine($"Busy:  {nameof(OuterMethod)}"));
                    // No longer needed:
                    // context.MainForm.Cursor = Cursors.WaitCursor;
                    await Task.Delay(TimeSpan.FromSeconds(1));
                    await InnerMethod();
                    await Task.Delay(TimeSpan.FromSeconds(2));
                }
                // No longer busy
                wcBuilder.Add(context.MainForm.Text = stopwatch.WriteLine($"Main Form (Not Busy)  {nameof(OuterMethod)}"));
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
            async Task InnerMethod()
            {
                // try-finally no longer needed for wait cursor

                using var token = dhostWaitCursor.GetToken();

                wcBuilder.Add(context.MainForm.Text = stopwatch.WriteLine($"Still busy:  {nameof(InnerMethod)}"));
                // No longer needed:
                // context.MainForm.Cursor = Cursors.WaitCursor;
                await Task.Delay(TimeSpan.FromSeconds(0.5));
            }

            // Run the test
            await OuterMethod();

            actual = string.Join(Environment.NewLine, wcBuilder);
            { } // <- L O O K

            // Critical! Say we're done.
            context.Dispose();
        }
    }

    [ExampleMethod, Expected(@"
1 events SUBSCRIBED for TEST
One cycle
Busy=True
Busy=False
Two cycles
Busy=True
Busy=False
1 events UNSUBSCRIBED for TEST")]
    public void Test_DHostWaitCursorSubclass()
    {
        string actual, expected;

        var builder = new List<string>();
        var subclass = new DHostWaitCursorSubclass();

        // This is a LOCAL WithOnDispose on 'this'
        // There is 1 push and 1 pop. Period.
        using (this.WithOnDispose(
            onInit: (sender, e) =>
            {
                // When done with the local block SUBSCRIBE.
                subclass.BusyChanged += localHandler;
                builder.Add("1 events SUBSCRIBED for TEST");
            },
            onDispose: (sender, e) =>
            {
                // When done with the local block UNSUBSCRIBE.
                subclass.BusyChanged -= localHandler;
                builder.Add("1 events UNSUBSCRIBED for TEST");
            }
            ))
        {
            builder.Add("One cycle");
            using (subclass.GetToken()) { }

            builder.Add("Two cycles");
            using (subclass.GetToken())
            {
                using (subclass.GetToken()) { }
            }
        }

        void localHandler(object? sender, EventArgs eUnk)
        {
            switch (eUnk)
            {
                case CountChangedEventArgs e:
                    builder.Add($"{e.Action} {e.ReferenceCount}");
                    break;
                case BusyChangedEventArgs e:
                    builder.Add($"Busy={e.Busy}");
                    break;
                default:
                    builder.Add(eUnk.GetType().Name);
                    break;
            }
        }
        actual = string.Join(Environment.NewLine, builder);
    }



    [ExampleMethod, Expected(@"
1 events SUBSCRIBED for TEST
One cycle
Busy=True
Busy=False
Two cycles
Busy=True
Busy=False
1 events UNSUBSCRIBED for TEST")]
    public void Test_DHostWaitCursorVibeSubclass()
    {
        string actual, expected;

        var builder = new List<string>();

        // This is a LOCAL WithOnDispose on 'this'
        // There is 1 push and 1 pop. Period.
        using (this.WithOnDispose(
            onInit: (sender, e) =>
            {
                // When done with the local block SUBSCRIBE.
                BusyChangedVibe += localHandler;
                builder.Add("1 events SUBSCRIBED for TEST");
            },
            onDispose: (sender, e) =>
            {
                // When done with the local block UNSUBSCRIBE.
                BusyChangedVibe -= localHandler;
                builder.Add("1 events UNSUBSCRIBED for TEST");
            }
            ))
        {
            builder.Add("One cycle");
            using (DHostVibeSubclass.GetToken()) { }

            builder.Add("Two nested cycles");
            using (DHostVibeSubclass.GetToken())
            {
                using (DHostVibeSubclass.GetToken()) { }
            }
        }

        void localHandler(object? sender, EventArgs eUnk)
        {
            switch (eUnk)
            {
                case CountChangedEventArgs e:
                    builder.Add($"{e.Action} {e.ReferenceCount}");
                    break;
                case BusyChangedEventArgs e:
                    builder.Add($"Busy={e.Busy}");
                    break;
                default:
                    builder.Add(eUnk.GetType().Name);
                    break;
            }
        }
        actual = string.Join(Environment.NewLine, builder);
    }

    static DisposableHost DHostVibeSubclass
    {
        get
        {
            if (_dhostVibeSubclass is null)
            {
                _dhostVibeSubclass = new DisposableHost(nameof(DHostVibeSubclass));
                _dhostVibeSubclass.BeginUsing += (sender, e) =>
                {
                    BusyChangedVibe?.Invoke(DHostVibeSubclass, new BusyChangedEventArgs(true));
                };
                _dhostVibeSubclass.FinalDispose += (sender, e) =>
                {
                    BusyChangedVibe?.Invoke(DHostVibeSubclass, new BusyChangedEventArgs(false));
                };
            }
            return _dhostVibeSubclass;
        }
    }
    static DisposableHost? _dhostVibeSubclass = null;
    static event EventHandler<BusyChangedEventArgs>? BusyChangedVibe;
}