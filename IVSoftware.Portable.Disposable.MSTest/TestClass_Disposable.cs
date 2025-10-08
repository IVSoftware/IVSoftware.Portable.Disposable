
using IVSoftware.Portable.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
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
        public async Task Test_FactoryPattern()
        {
            // For the test result
            var eventCountByCaller = new Dictionary<string, int>();

            // Note! This try finally is exactly the kind of
            // thing we don't really have to do anymore. But
            // for clarity of the demo we'll hook and unhook
            // events manually.
            try
            {
                Threading.Extensions.Awaited += localOnAwaited;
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
            void localOnAwaited(object? sender, AwaitedEventArgs e)
            {
                eventCountByCaller[e.Caller]++;
            }
            #endregion L o c a l F x
        }

        public DisposableHost DHostFactoryDemo
        {
            get
            {
                if (_dhost is null)
                {
                    _dhost = new DisposableHost();
                    _dhost.BeginUsing += (sender, e) =>
                    {
                        _dhost.OnAwaited(caller: nameof(DisposableHost.BeginUsing));
                    };
                    _dhost.CountChanged += (sender, e) =>
                    {
                        _dhost.OnAwaited(caller: nameof(DisposableHost.CountChanged));
                    };
                    _dhost.FinalDispose += (sender, e) =>
                    {
                        _dhost.OnAwaited(caller: nameof(DisposableHost.FinalDispose));
                    };
                }
                return _dhost;
            }
        }
        DisposableHost? _dhost = null;
    }
}
