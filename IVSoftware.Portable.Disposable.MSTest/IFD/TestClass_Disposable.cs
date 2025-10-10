using IVSoftware.Portable.Disposable.MSTest.WinForms;
using IVSoftware.WinOS.MSTest.Extensions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;
using Application = System.Windows.Forms.Application;
using Button = IVSoftware.Portable.Disposable.MSTest.Mock.Button;

namespace IVSoftware.Portable.Disposable.MSTest.IFD
{
    namespace Winforms
    {
        using Button = System.Windows.Forms.Button;
        [TestClass]
        public sealed class TestClass_Disposable
        {
            [TestMethod]
            public async Task Test_EventSubscriptionAsync()
            {
                await STAContextThread.Create(OnRunTest, STAContextOption.AllowVisible);
                { } // <- D O N E

                async Task OnRunTest(object? sender, STAContext context)
                {
                    int clickEventCount = 0;
                    void localOnClick(object? sender, EventArgs e)
                    {
                        clickEventCount++;
                    }

                    Button btn = await context.MainForm.AddCenteredControl(new Button());

                    using (this.WithOnDispose(
                        onInit: (sender, e) =>
                        {
                            btn.Click += localOnClick;
                        },
                        onDispose: (sender, e) =>
                        {
                            btn.Click -= localOnClick;
                        }))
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
                    Assert.AreEqual(
                        5,
                        clickEventCount,
                        $"Expecting event count to stand at 5");

                    // What is going on with the STS threading where we
                    // get 6 instead of five (but only when running all tests together). 
                    // It's not a 'parallel' problem either! Workers is set to 1.

                    await Task.Delay(TimeSpan.FromSeconds(1));
                    // The delay at 1, or 2, or 5 seconds doesn't fix it.

                    Application.DoEvents();
                    // Insuring that events in transot are flushed does not help.

                    for (int i = 1; i <= 5; i++)
                    {
                        btn.PerformClick();
                        Assert.AreEqual(
                            5,
                            clickEventCount,
                            // THIS is where we see 6 instead of 5.
                            $"Expecting event count to stay the same because of successful unsubscription");
                    }

                    // These problems make this an alpha release, even
                    // though the problem is problably not the IP itself
                    // but rather the choice to use a real button in an MS
                    // test. And the idea of that was to make things clearer...
                    await Task.CompletedTask;



                    // Critical!
                    // This ends the session but it must be called manually to trigger.
                    // In other words, it's the source, not the consumer, of the signal.
                    context.Dispose();
                }
            }
        }
    }
}
