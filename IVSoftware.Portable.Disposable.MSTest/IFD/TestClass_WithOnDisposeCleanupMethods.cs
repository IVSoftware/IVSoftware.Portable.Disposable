using IVSoftware.Portable.Threading;
using IVSoftware.WinOS.MSTest.Extensions;
using static IVSoftware.Portable.Threading.Extensions;

namespace IVSoftware.Portable.Disposable.MSTest.IFD;


[TestClass]
public class TestClass_WithOnDisposeCleanupMethods
{
    static DisposableHost DHostStatic { get; } = new DisposableHost(nameof(DHostStatic));
    [TestMethod]
    public void Test_WithOnDisposeCleanupMethods()
    {
        string actual, expected;
        List<string> builder = new();
        #region L o c a l F x 
        void localOnEvent(object? sender, AwaitedEventArgs e)
        {
            builder.Add(nameof(Awaited));
        }
        void localClear()
        {
            builder.Clear();
        }
        #endregion L o c a l F x
        try
        {
            Awaited += localOnEvent;


            subtestLocalOnDispose();
            subtestLocalOnInitOnDispose();
            subtestOnInitOnCountOnDispose();
            subtestStaticOnDispose();
            subtestStaticOnInitOnDispose();
            subtestStaticOnInitOnCountOnDispose();
            subtestStaticOnDisposeWithSender();
            subtestStaticOnInitOnDisposeWithSender();
            subtestStaticOnInitOnCountOnDisposeWithSender();

            #region S U B T E S T S
            void subtestLocalOnDispose()
            {
                localClear();

                using (this.WithOnDispose(
                    onDispose: (sender, e) =>
                    {
                        builder.Add($"{e}");
                    }))
                {
                    // No explicit asserts here - ephemeral host has no external count.
                }

                actual = string.Join(Environment.NewLine, builder);
                actual.ToClipboardExpected();
                { }

                expected = @" 
IVSoftware.Portable.Disposable.FinalDisposeEventArgs
Awaited"
                ;

                Assert.AreEqual(
                    expected.NormalizeResult(),
                    actual.NormalizeResult(),
                    "Expecting builder content to match."
                );
            }

            void subtestLocalOnInitOnDispose()
            {
                localClear();

                using (this.WithOnDispose(
                    onInit: (sender, e) =>
                    {
                        builder.Add($"{e}");
                    },
                    onDispose: (sender, e) =>
                    {
                        builder.Add($"{e}");
                    }))
                {
                    // No external assertions - ephemeral host exists only inside the block.
                }

                actual = string.Join(Environment.NewLine, builder);
                actual.ToClipboardExpected();
                { }
                expected = @" 
IVSoftware.Portable.Disposable.BeginUsingEventArgs
IVSoftware.Portable.Disposable.FinalDisposeEventArgs
Awaited"
                ;

                Assert.AreEqual(
                    expected.NormalizeResult(),
                    actual.NormalizeResult(),
                    "Expecting builder content to match."
                );
            }

            void subtestOnInitOnCountOnDispose()
            {
                localClear();

                using (this.WithOnDispose(
                    onInit: (sender, e) =>
                    {
                        builder.Add($"{e}");
                    },
                    onCountChanged: (sender, e) =>
                    {
                        if(sender is DisposableHost dhost)
                        {
                            builder.Add($"{e} Count={dhost.ReferenceCount}");
                        }
                    },
                    onDispose: (sender, e) =>
                    {
                        builder.Add($"{e}");
                    }))
                {
                    // No external assertions - the ephemeral host handles its own lifetime.
                }

                actual = string.Join(Environment.NewLine, builder);
                actual.ToClipboardExpected();
                { }
                expected = @" 
IVSoftware.Portable.Disposable.BeginUsingEventArgs
IVSoftware.Portable.Disposable.DisposableHost+DisposableToken Count=1
IVSoftware.Portable.Disposable.DisposableHost+DisposableToken Count=0
IVSoftware.Portable.Disposable.FinalDisposeEventArgs
Awaited"
                ;

                Assert.AreEqual(
                    expected.NormalizeResult(),
                    actual.NormalizeResult(),
                    "Expecting builder content to match."
                );
            }

            void subtestStaticOnDispose()
            {
                localClear();
                using (DHostStatic.WithOnDispose(
                    onDispose: (sender, e) =>
                    {
                        builder.Add($"{e}");
                    }))
                {
                    Assert.AreEqual(1, DHostStatic.ReferenceCount);
                }

                actual = string.Join(Environment.NewLine, builder);
                actual.ToClipboardExpected();
                { }
                expected = @" 
IVSoftware.Portable.Disposable.FinalDisposeEventArgs
Awaited"
                ;

                Assert.AreEqual(
                    expected.NormalizeResult(),
                    actual.NormalizeResult(),
                    "Expecting builder content to match."
                );
                Assert.AreEqual(0, DHostStatic.ReferenceCount);
            }
            void subtestStaticOnInitOnDispose()
            {
                localClear();
                using (DHostStatic.WithOnDispose(
                    onInit: (sender, e) =>
                    {
                        builder.Add($"{e}");
                    },
                    onDispose: (sender, e) =>
                    {
                        builder.Add($"{e}");
                    }))
                {
                    Assert.AreEqual(1, DHostStatic.ReferenceCount);
                }

                actual = string.Join(Environment.NewLine, builder);
                actual.ToClipboardExpected();
                { }
                expected = @" 
IVSoftware.Portable.Disposable.BeginUsingEventArgs
IVSoftware.Portable.Disposable.FinalDisposeEventArgs
Awaited"
                ;
                Assert.AreEqual(
                    expected.NormalizeResult(),
                    actual.NormalizeResult(),
                    "Expecting builder content to match."
                );
            }
            void subtestStaticOnInitOnCountOnDispose()
            {
                localClear();

                using (DHostStatic.WithOnDispose(
                    onInit: (sender, e) =>
                    {
                        builder.Add($"{e}");
                    },
                    onCountChanged: (sender, e) =>
                    {
                        if (sender is DisposableHost dhost)
                        {
                            builder.Add($"{e} Count={dhost.ReferenceCount}");
                        }
                    },
                    onDispose: (sender, e) =>
                    {
                        builder.Add($"{e}");
                    }))
                {
                    // Verify that the static host now has one active token.
                    Assert.AreEqual(1, DHostStatic.ReferenceCount);
                }

                actual = string.Join(Environment.NewLine, builder);
                actual.ToClipboardExpected();
                { }
                expected = @" 
IVSoftware.Portable.Disposable.BeginUsingEventArgs
IVSoftware.Portable.Disposable.DisposableHost+DisposableToken Count=1
IVSoftware.Portable.Disposable.DisposableHost+DisposableToken Count=0
IVSoftware.Portable.Disposable.FinalDisposeEventArgs
Awaited"
                ;

                Assert.AreEqual(
                    expected.NormalizeResult(),
                    actual.NormalizeResult(),
                    "Expecting builder content to match."
                );
                Assert.AreEqual(0, DHostStatic.ReferenceCount);
            }

            void subtestStaticOnDisposeWithSender()
            {
                localClear();
                Assert.AreEqual(0, DHostStatic.ReferenceCount);

                var sender = new object();

                using (DHostStatic.WithOnDispose(
                    sender: sender,
                    onDispose: (eventSender, e) =>
                    {
                        // Confirm the sender was correctly passed through.
                        Assert.AreSame(sender, e.ReleasedSenders.Single());
                        builder.Add($"{e}");
                    }))
                {
                    // During the using block, the reference count should be 1.
                    Assert.AreEqual(1, DHostStatic.ReferenceCount);
                }

                // After disposal, count should return to zero.
                Assert.AreEqual(0, DHostStatic.ReferenceCount);

                actual = string.Join(Environment.NewLine, builder);
                actual.ToClipboardExpected();
                { }
                ;

                expected = @" 
IVSoftware.Portable.Disposable.FinalDisposeEventArgs
Awaited"
                ;

                Assert.AreEqual(
                    expected.NormalizeResult(),
                    actual.NormalizeResult(),
                    "Expecting builder content to match."
                );
            }

            void subtestStaticOnInitOnDisposeWithSender()
            {
                localClear();
                Assert.AreEqual(0, DHostStatic.ReferenceCount);

                var sender = new object();

                using (DHostStatic.WithOnDispose(
                    sender: sender,
                    onInit: (eventSender, e) =>
                    {
                        builder.Add($"{e}");
                    },
                    onDispose: (eventSender, e) =>
                    {
                        Assert.AreSame(sender, e.ReleasedSenders.Single());
                        builder.Add($"{e}");
                    }))
                {
                    // Inside using: host has one token.
                    Assert.AreEqual(1, DHostStatic.ReferenceCount);
                }

                // After disposal: host should be clean.
                Assert.AreEqual(0, DHostStatic.ReferenceCount);

                actual = string.Join(Environment.NewLine, builder);
                actual.ToClipboardExpected();
                { }

                expected = @" 
IVSoftware.Portable.Disposable.BeginUsingEventArgs
IVSoftware.Portable.Disposable.FinalDisposeEventArgs
Awaited"
                ;

                Assert.AreEqual(
                    expected.NormalizeResult(),
                    actual.NormalizeResult(),
                    "Expecting builder content to match."
                );
            }


            void subtestStaticOnInitOnCountOnDisposeWithSender()
            {
                localClear();
                Assert.AreEqual(0, DHostStatic.ReferenceCount);

                var sender = new object();

                using (DHostStatic.WithOnDispose(
                    sender: sender,
                    onInit: (eventSender, e) =>
                    {
                        // Host announces begin use.
                        Assert.AreSame(DHostStatic, eventSender);
                        builder.Add($"{e}");
                    },
                    onCountChanged: (eventSender, e) =>
                    {
                        // Host reports token count transitions.
                        Assert.AreSame(DHostStatic, eventSender);
                        if (eventSender is DisposableHost dhost)
                        {
                            builder.Add($"{e} Count={dhost.ReferenceCount}");
                        }
                    },
                    onDispose: (eventSender, e) =>
                    {
                        // FinalDispose event: host raises, ReleasedSenders contains our participant.
                        Assert.AreSame(DHostStatic, eventSender);
                        Assert.AreSame(sender, e.ReleasedSenders.Single());
                        builder.Add($"{e}");
                    }))
                {
                    // During using block, one active token should exist.
                    Assert.AreEqual(1, DHostStatic.ReferenceCount);
                }

                // After disposal, host count returns to zero.
                Assert.AreEqual(0, DHostStatic.ReferenceCount);

                actual = string.Join(Environment.NewLine, builder);
                actual.ToClipboardExpected();
                { }

                expected = @" 
IVSoftware.Portable.Disposable.BeginUsingEventArgs
IVSoftware.Portable.Disposable.DisposableHost+DisposableToken Count=1
IVSoftware.Portable.Disposable.DisposableHost+DisposableToken Count=0
IVSoftware.Portable.Disposable.FinalDisposeEventArgs
Awaited"
                ;

                Assert.AreEqual(
                    expected.NormalizeResult(),
                    actual.NormalizeResult(),
                    "Expecting builder content to match."
                );
            }

            #endregion S U B T E S T S
        }
        finally
        {
            Awaited -= localOnEvent;
        }
    }
}
