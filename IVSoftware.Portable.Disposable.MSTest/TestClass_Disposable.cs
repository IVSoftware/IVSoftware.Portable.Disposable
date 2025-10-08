
using IVSoftware.Portable.Threading;
using IVSoftware.WinOS.MSTest.Extensions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;
using System.Runtime.CompilerServices;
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
        public void Test_FactoryPattern()
        {
            string actual, expected;
            var stopwatch = Stopwatch.StartNew();

            // For the test result
            var builder = new List<string>();

            // Note! This try finally is exactly the kind of
            // thing we don't really have to do anymore. But
            // for clarity of the demo we'll hook and unhook
            // events manually.
            try
            {
                Threading.Extensions.Awaited += localOnAwaited;
                var tasks = new List<Task>();

                // Add but don't wait - until the very end.
                
                // First participant: short-lived operation
                tasks.Add(Task.Run(async () =>
                {
                    using var token = DHostDemo.GetToken();
                    // Represents a quick operation
                    await Task.Delay(TimeSpan.FromMilliseconds(200));
                }));

                Task.WaitAll(tasks.ToArray());
                stopwatch.Stop();

                actual = string.Join(Environment.NewLine, builder);
                actual.ToClipboardExpected();
                { }
                expected = @" 
00:00.0114  WAIT CURSOR BEGINS
00:00.0144  BeginUsing
00:00.0146  Name = DHostDemo Count = 1
00:00.2253  Name = DHostDemo Count = 0
00:00.2254  FinalDispose
00:00.2254  WAIT CURSOR ENDS"
                ;
            }
            finally
            {
                // WORKS! But often:
                // - Forget
                // - Inadvertent typoe += which doubles down instead of -= which unsubscribes.
                // We'll revisit this in a moment.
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

        public static DisposableHost DHostDemo
        {
            get
            {
                if (_dhost is null)
                {
                    _dhost = new DisposableHost(name: nameof(DHostDemo));
                    _dhost.BeginUsing += (sender, e) =>
                    {
                        _dhost.OnAwaited(new(args: e, caller: nameof(DisposableHost.BeginUsing)));
                    };
                    _dhost.CountChanged += (sender, e) =>
                    {
                        _dhost.OnAwaited(new(args: e, caller: nameof(DisposableHost.CountChanged)));
                    };
                    _dhost.FinalDispose += (sender, e) =>
                    {
                        _dhost.OnAwaited(new(args: e, caller: nameof(DisposableHost.FinalDispose)));
                    };
                }
                return _dhost;
            }
        }
        static DisposableHost? _dhost = null;
    }
}
