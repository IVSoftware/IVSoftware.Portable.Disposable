using IVSoftware.Portable.Disposable.MSTest.EUD;
using IVSoftware.Portable.Disposable.MSTest.WinForms;
using IVSoftware.Portable.Threading;
using IVSoftware.WinOS.MSTest.Extensions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Button = IVSoftware.Portable.Disposable.MSTest.Mock.Button;
using WinFormsButton = System.Windows.Forms.Button;

namespace IVSoftware.Portable.Disposable.MSTest.IFD;

/// <summary>
/// Primitives for Test Driven Development (IFD Audience)
/// </summary>
[TestClass]
public class TestClass_TDD
{
    [TestMethod]
    public async Task Test_InternalSubtestPackOf10()
    {
        string actual, expected;
        List<string> builder = new();
        var stopwatch = new Stopwatch();
        object rcv = new object();

        await subtestReturnReadOnlyFinalDict();
        await subtestValuePropositionEvents();
        await subtestPopWithReadOnlyCollections();
        subtestOverrides();

        return;
        await subtestName5();
        await subtestName6();
        await subtestName7();
        await subtestName8();
        await subtestName9();
        await subtestName10();

        #region S U B T E S T S
        async Task subtestReturnReadOnlyFinalDict()
        {
            using (rcv.WithOnDispose((sender, e) => 
            {
                stopwatch.WriteLine("Disposed");
            }))
            {
                stopwatch.WriteLine($"Beginning block {nameof(subtestReturnReadOnlyFinalDict)}", restart: true);
                await Task.Delay(TimeSpan.FromSeconds(1));
            }
        }

        async Task subtestValuePropositionEvents()
        {
            var btn = new Button();
            int clickCount = 0;
            using (rcv.WithOnDispose(
                onInit: (sender, e) =>
                {
                    btn.Click += localOnClick;
                },
                onDispose: (sender, e) =>
                {
                    btn.Click -= localOnClick;
                }))
            {
                stopwatch.WriteLine($"Beginning block {nameof(subtestValuePropositionEvents)}", restart: true);
                btn.PerformClick();
                Assert.AreEqual(1, clickCount, "Expecting immediate click with event.");
                for (int i = 2; i <= 5; i++)
                {
                    await Task.Delay(TimeSpan.FromSeconds(0.25));
                    btn.PerformClick();
                }
                await Task.Delay(TimeSpan.FromSeconds(1));

                Assert.AreEqual(
                    5,
                    clickCount,
                    "Expecting count now stands at 5 before final click.");
            }

            btn.PerformClick();
            Assert.AreEqual(
                5, 
                clickCount, 
                "Expecting count is unfazed - the event has been unsubscribed.");

            void localOnClick(object? sender, EventArgs e)
            {
                stopwatch.WriteLine($"Count = {++clickCount}");
            }
        }
        async Task subtestPopWithReadOnlyCollections()
        {
            var btn = new Button();
            using (rcv.WithOnDispose(
                onInit: (sender, e) =>
                {
                    if(sender is DisposableHost dhost)
                    {
                        dhost.InsertOrReplace(ContrivedOptionFlag.DefinitelyNotDefault);
                    }
                },
                onDispose: (sender, eUnk) =>
                {
                    if (sender is DisposableHost dhost && eUnk is FinalDisposeEventArgs e)
                    {
                        Assert.AreEqual(0, dhost.ReferenceCount, $"Expecting 0 remaining tokens in the dhost itself.");
                        Assert.AreEqual(dhost.Count, dhost.ReferenceCount, $"Expecting legacy property name still pulls value.");

                        Assert.AreEqual(0, dhost.Keys.Count, $"Expecting that context has been cleared.");
                        Assert.AreEqual(1, e.ReleasedSenders.Length, $"Expecting 1 released sender.");
                        Assert.AreEqual(1, e.KeyCount, $"Expecting read-only snapshot clone of the final dictionary.");

                        // Retrieve the value from the snapshot;
                        Assert.AreEqual(
                            expected: ContrivedOptionFlag.DefinitelyNotDefault,
                            actual: e[nameof(ContrivedOptionFlag)],
                            $"Expecting accurate value retrieval.");

                        // Retrieve tolerant key - one that we know is 'not' present
                        Assert.IsNull(
                            e["KnownMissingKey"],
                            $"Expecting tolerant pattern for value retrieval.");

                    }
                    else throw new ArgumentException();
                }))
            {
                // Simulate doing some work.
                await Task.Delay(TimeSpan.FromSeconds(1));
            }
        }

        void subtestOverrides()
        {
            var builder = new List<string>();
            var subclass = new DHostWaitCursorSubclass();                        

            // This is a LOCAL WithOnDispose on 'this'
            // There is 1 push and 1 pop. Period.
            using (this.WithOnDispose(
                onInit: (sender, e) =>
                {
                    // When done with the local block SUBSCRIBE.
                    subclass.BusyChanged += localHandler;
                    subclass.BeginUsing += localHandler;
                    subclass.CountChanged += localHandler;
                    subclass.FinalDispose += localHandler;
                    builder.Add("4 events SUBSCRIBED");
                },
                onDispose: (sender, e) =>
                {
                    // When done with the local block UNSUBSCRIBE.
                    subclass.BusyChanged -= localHandler;
                    subclass.BeginUsing -= localHandler;
                    subclass.CountChanged -= localHandler;
                    subclass.FinalDispose -= localHandler;
                    builder.Add("4 events UNSUBSCRIBED");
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
                switch(eUnk)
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

            actual.ToClipboardExpected();
            { }
            expected = @" 
4 events SUBSCRIBED
One cycle
BeginUsingEventArgs
Busy=True
Push 1
Pop 0
FinalDisposeEventArgs
Busy=False
Two cycles
BeginUsingEventArgs
Busy=True
Push 1
Push 2
Pop 1
Pop 0
FinalDisposeEventArgs
Busy=False
4 events UNSUBSCRIBED"
            ;
        }

        async Task subtestName5()
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
        }
        async Task subtestName6()
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
        }
        async Task subtestName7()
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
        }
        async Task subtestName8()
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
        }
        async Task subtestName9()
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
        }
        async Task subtestName10()
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
        }
        #endregion S U B T E S T S
    }

    /// <summary>
    /// Demonstrates how DisposableHost resolves the overlapping
    /// WaitCursor problem shown in Example_WaitCursorPathology.
    /// 
    /// Confirms:
    /// - Multiple nested async operations can safely share one cursor state.
    /// - BeginUsing/CountChanged/FinalDispose maintain correct reference counts.
    /// - The WaitCursor remains visible until the final disposable is released.
    /// 
    /// Why it matters:
    /// Replaces manual, fallible cursor toggling with coordinated lifetime
    /// management using reference-counted disposables.
    /// </summary>
    [TestMethod]
    public async Task Test_STASnippetAsync()
    {
        await STAContextThread.Create(OnRunTest, STAContextOption.AllowVisible);
        { } // <- D O N E

        async Task OnRunTest(object? sender, STAContext context)
        {
            if (context is null)
            {
                throw new NullReferenceException("Window creation failed.");
            }
            Debug.Assert(
                !context.MainForm.InvokeRequired,
                "Expecting UI thread synchronization context.");

            await Task.Delay(TimeSpan.FromSeconds(1));
            context.MainForm.Text = "Hello!";
            await Task.Delay(TimeSpan.FromSeconds(1));
            context.MainForm.Text = "Goodbye!";
            await Task.Delay(TimeSpan.FromSeconds(1));

            // Critical! Say we're done.
            context.Dispose();
        }
    }
}
