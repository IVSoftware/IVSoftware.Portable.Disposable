
using IVSoftware.Portable.Threading;
using IVSoftware.WinOS.MSTest.Extensions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using static IVSoftware.Portable.Disposable.DHostEventHandlerClass;
using static System.Windows.Forms.AxHost;

namespace IVSoftware.Portable.Disposable.MSTest
{
    [TestClass]
    public sealed class TestClass_Disposable
    {
        [TestMethod]
        public void Test_EventSubscription()
        {

            int clickEventCount = 0;
            void localOnClick(object? sender, EventArgs e)
            {
                // Respond to event for this session only
                clickEventCount++;
            }

            System.Windows.Forms.Button btn = new();
            using (var token =
                DHostEventHandler.GetToken<EventHandler>(
                    _ => btn.Click += _,
                    _ => btn.Click -= _,
                    localOnClick)) 
            {
                // For example:
                for (int i = 1; i <= 5; i++)
                {
                    btn.PerformClick();
                    Assert.AreEqual(
                        i,
                        clickEventCount,
                        $"Expecting event count increment because of successful subscription");
                }                
            }

            for (int i = 1; i <= 5; i++)
            {
                btn.PerformClick();
                Assert.AreEqual(
                    5,
                    clickEventCount,
                    $"Expecting event count to stay the same because of successful unsubscription");
            }
        }


        [TestMethod]
        public async Task Demo_WithPathology()
        {
            STAMethod dlgt = () => test_FactoryPattern();
            await dlgt.RunInSTAThreadAsync();

            // Running in STA thread
            async Task test_FactoryPattern()
            {
                string actual, expected;
                var stopwatch = Stopwatch.StartNew();
                // For the test result
                List<string>
                    builder = new(),
                    wcBuilder = new();

                // Use a real WinForms control for this test
                var controlUT = new System.Windows.Forms.Control();
                // Force a handle so that we can BeginInvoke.
                _ = controlUT.Handle;

                controlUT.CursorChanged += (sender, e) =>
                {
                    // Record elapsed time and current cursor state
                    string state = controlUT.Cursor == Cursors.WaitCursor
                        ? "WaitCursor"
                        : "Default";

                    wcBuilder.Add(
                        $"{stopwatch.Elapsed:mm\\:ss\\.ffff}  CursorChanged → {state}");
                };
                var tasks = new List<Task>();

                async Task localOuterMethod()
                {
                    try
                    {
                        controlUT.Invoke(() => controlUT.Cursor = Cursors.WaitCursor);
                        await Task.Delay(TimeSpan.FromSeconds(0.25));
                        await localInnerMethod();
                        await Task.Delay(TimeSpan.FromSeconds(1.25));
                    }
                    finally
                    {
                        controlUT.Invoke(() => controlUT.Cursor = Cursors.Default);
                        wcBuilder.Add(
                            $"{stopwatch.Elapsed:mm\\:ss\\.ffff}  DONE");
                    }
                }
                async Task localInnerMethod()
                {
                    try
                    {
                        controlUT.Invoke(() => controlUT.Cursor = Cursors.WaitCursor);
                        await Task.Delay(TimeSpan.FromSeconds(0.5));
                    }
                    finally
                    {
                        controlUT.Invoke(() => controlUT.Cursor = Cursors.Default);
                    }
                }

                // Run the test
                await localOuterMethod();

                stopwatch.Stop();

                actual = string.Join(Environment.NewLine, builder);
                actual.ToClipboardExpected();
                { } // <- L O O K
                expected = @""
                ;

                actual = string.Join(Environment.NewLine, wcBuilder);
                actual.ToClipboardExpected();
                { } // <- L O O K
                expected = @" 
00:00.0089  CursorChanged → WaitCursor
00:00.7896  CursorChanged → Default
00:02.0517  DONE"
                ;
            }
        }

        [TestMethod]
        public async Task Test_FullWithPathology()
        {
            STAMethod dlgt = () => test_FactoryPattern();
            await dlgt.RunInSTAThreadAsync();


            // Running in STA thread
            async Task test_FactoryPattern()
            {
                string actual, expected;
                var stopwatch = Stopwatch.StartNew();
                // For the test result
                List<string>
                    builder = new(),
                    wcBuilder = new();

                DisposableHost DHostDemo = new(nameof(DHostDemo));
                using var dsub1 =
                    DHostEventHandler.GetToken<BeginUsingEventHandler>(
                        _ => DHostDemo.BeginUsing += _,
                        _ => DHostDemo.BeginUsing -= _,
                        localOnBeginUsing);
                using var dsub2 =
                    DHostEventHandler.GetToken<CountChangedEventHandler>(
                        _ => DHostDemo.CountChanged += _,
                        _ => DHostDemo.CountChanged -= _,
                        localOnCountChanged);
                using var dsub3 =
                    DHostEventHandler.GetToken<FinalDisposeEventHandler>(
                        _ => DHostDemo.FinalDispose += _,
                        _ => DHostDemo.FinalDispose -= _,
                        localOnFinalDispose);

                // Use a real WinForms control for this test
                var controlUT = new System.Windows.Forms.Control();
                // Force a handle so that we can BeginInvoke.
                _ = controlUT.Handle;

                controlUT.CursorChanged += (sender, e) =>
                {
                    // Record elapsed time and current cursor state
                    string state = controlUT.Cursor == Cursors.WaitCursor
                        ? "WaitCursor"
                        : "Default";

                    wcBuilder.Add(
                        $"{stopwatch.Elapsed:mm\\:ss\\.ffff}  CursorChanged → {state}");
                };

                var tasks = new List<Task>();

                async Task localOuterMethod()
                {
                    try
                    {
                        using var waitCursor = DHostDemo.GetToken();
                        controlUT.Invoke(() => controlUT.Cursor = Cursors.WaitCursor);
                        await Task.Delay(TimeSpan.FromSeconds(0.25));
                        await localInnerMethod();
                        await Task.Delay(TimeSpan.FromSeconds(1.25));
                    }
                    finally
                    {
                        controlUT.Invoke(() => controlUT.Cursor = Cursors.Default);
                        wcBuilder.Add(
                            $"{stopwatch.Elapsed:mm\\:ss\\.ffff}  DONE");
                    }
                }
                async Task localInnerMethod()
                {
                    try
                    {
                        using var waitCursor = DHostDemo.GetToken();
                        controlUT.Invoke(() => controlUT.Cursor = Cursors.WaitCursor);
                        await Task.Delay(TimeSpan.FromSeconds(0.5));

                    }
                    finally
                    {
                        controlUT.Invoke(() => controlUT.Cursor = Cursors.Default);
                    }
                }

                // Run the test
                await localOuterMethod();

                stopwatch.Stop();

                actual = string.Join(Environment.NewLine, builder);
                actual.ToClipboardExpected();
                { } // <- L O O K
                expected = @" 
00:00.0096  WAIT CURSOR BEGINS
00:00.0129
00:00.0131  Name = DHostDemo Count = 1
00:00.2822  Name = DHostDemo Count = 2
00:00.7896  Name = DHostDemo Count = 1
00:02.0421  Name = DHostDemo Count = 0
00:02.0425
00:02.0425  WAIT CURSOR ENDS"
                ;
                ;

                actual = string.Join(Environment.NewLine, wcBuilder);
                actual.ToClipboardExpected();
                { } // <- L O O K
                expected = @" 
00:00.0141  CursorChanged → WaitCursor
00:00.7899  CursorChanged → Default
00:02.0426  DONE"
                ;
                #region L o c a l F x


                void localOnBeginUsing(object? sender, BeginUsingEventArgs e)
                {
                    // Respond to event for this session only
                    builder.Add($"{stopwatch.Elapsed.ToString(@"mm\:ss\.ffff")}  WAIT CURSOR BEGINS");
                    builder.Add($"{stopwatch.Elapsed.ToString(@"mm\:ss\.ffff")}");

                }

                void localOnCountChanged(object? sender, CountChangedEventArgs e)
                {
                    // Respond to count changes during this session only
                    builder.Add($"{stopwatch.Elapsed.ToString(@"mm\:ss\.ffff")}  {e}");
                }

                void localOnFinalDispose(object? sender, FinalDisposeEventArgs e)
                {
                    // Respond to final cleanup for this session only
                    builder.Add($"{stopwatch.Elapsed.ToString(@"mm\:ss\.ffff")}");
                    builder.Add($"{stopwatch.Elapsed.ToString(@"mm\:ss\.ffff")}  WAIT CURSOR ENDS");

                }
                #endregion L o c a l F x
            }
        }

        [TestMethod]
        public void Demo_WithDHost()
        {

        }
    }
}
