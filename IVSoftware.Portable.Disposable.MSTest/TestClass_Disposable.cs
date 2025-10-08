
using IVSoftware.Portable.Threading;
using IVSoftware.WinOS.MSTest.Extensions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using static IVSoftware.Portable.Disposable.DHostEventHandlerClass;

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
        public async Task Test_RunInSTAThreadAsync()
        {
            STAMethod dlgt = () => localTestMethod();
            await dlgt.RunInSTAThreadAsync();

            async Task localTestMethod()
            {
                var controlUT = new System.Windows.Forms.Control();
                await Task.Delay(TimeSpan.FromSeconds(1));
            }
        }

        [TestMethod]
        public async Task Test_FactoryPattern()
        {
           string actual, expected;
            var stopwatch = Stopwatch.StartNew();

            // Use a real WinForms control for this test
            var controlUT = new System.Windows.Forms.Control(); 
            // Force a handle so that we can BeginInvoke.
            // _ = controlUT.Handle;

            //controlUT.CursorChanged += (sender, e) =>
            //{
            //};

            // For the test result
            var builder = new List<string>();

            try
            {
                Threading.Extensions.Awaited += localOnAwaited;
                var tasks = new List<Task>();

                async Task localOuterMethod()
                {
                    try
                    {
                        //controlUT.Invoke(()=>controlUT.UseWaitCursor = true);
                        await Task.Delay(TimeSpan.FromSeconds(0.25));
                        await localInnerMethod();
                        await Task.Delay(TimeSpan.FromSeconds(0.25));
                    }
                    finally
                    {
                       // controlUT.Invoke(() => controlUT.UseWaitCursor = false);
                    }
                }
                async Task localInnerMethod()
                {
                    try
                    {
                        //controlUT.Invoke(() => controlUT.UseWaitCursor = true);
                        await Task.Delay(TimeSpan.FromSeconds(0.5));

                    }
                    finally
                    {
                       // controlUT.Invoke(() => controlUT.UseWaitCursor = false);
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
            }
            finally
            {
                Threading.Extensions.Awaited -= localOnAwaited;
            }

            #region L o c a l F x
            void localOnAwaited(object? sender, AwaitedEventArgs eWrapper)
            {
                switch (eWrapper.Args)
                {
                    case BeginUsingEventArgs e:
                        builder.Add($"{stopwatch.Elapsed.ToString(@"mm\:ss\.ffff")}  WAIT CURSOR BEGINS");
                        builder.Add($"{stopwatch.Elapsed.ToString(@"mm\:ss\.ffff")}  {eWrapper.Caller}");
                        break;
                    case CountChangedEventArgs e:
                        builder.Add($"{stopwatch.Elapsed.ToString(@"mm\:ss\.ffff")}  {e}");
                        break;
                    case FinalDisposeEventArgs e:
                        builder.Add($"{stopwatch.Elapsed.ToString(@"mm\:ss\.ffff")}  {eWrapper.Caller}");
                        builder.Add($"{stopwatch.Elapsed.ToString(@"mm\:ss\.ffff")}  WAIT CURSOR ENDS");
                        break;
                }
            }
            #endregion L o c a l F x
        }

        public static DisposableHost DHostDemo { get; } = new();
    }
}
