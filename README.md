# IVSoftware.Portable.Disposable

This library addresses a family of problems that ordinary `using` blocks and `try-catch-finally` patterns only partially solve.

It is designed for developers who work with contextual lifetimes - moments when code needs to share a temporary state across overlapping scopes, event subscriptions, or asynchronous workflows.

Common examples include:

- Overlapping wait cursors that linger too long or disappear too soon.  
- Ephemeral event subscriptions (especially in test code) that quietly remain attached after their scope ends.  
- Figuratively, the "Three-Body Problem" of UI flows - where multiple entry points all perform work on a shared logical context, creating tangled static references and thread-safety risks.

In these cases, what is needed is not just another try-finally, but a coordinated lifetime - a single shared scope that knows when the first participant arrives and the last one leaves.

That is the service that `DisposableHost` provides - a static dispenser of non-static contexts.  
Each host manages its own short-lived world: reference counted, event aware, and automatically self-cleaning.

___

### The Case of the Vanishing Wait Cursor

Let us begin with a familiar mystery: a wait cursor that blinks off too soon.

When both an outer and an inner routine manage the same cursor flag in their own try-finally blocks, the inner one inevitably finishes first and resets the cursor, even though the outer work is still running.  
The result feels random - a flickering cursor that disappears while the task is still in progress.

```
async Task Outer()
{
    try
    {
        Cursor = Cursors.WaitCursor;
        await Inner();
        await Task.Delay(1000); // still working...
    }
    finally
    {
        Cursor = Cursors.Default;
    }
}

async Task Inner()
{
    try
    {
        Cursor = Cursors.WaitCursor;
        await Task.Delay(250);
    }
    finally
    {
        Cursor = Cursors.Default; // cursor disappears here
    }
}
```

You can think of this as trying to project a flat boolean into a world that needs depth.  
A simple "busy or not busy" flag cannot handle overlap. What is really needed is a small, intelligent counter that knows how many concurrent operations are still active.

___

### Enter `DisposableHost`

`DisposableHost` provides that counter automatically.  
It tracks overlapping scopes using disposable tokens. When the first token enters, the host fires `BeginUsing`. As more tokens overlap, it increments its count. When the final token exits, it fires `FinalDispose`.

In practical terms, this means the cursor (or any shared resource) remains active until every participant has completed its work - no flicker, no race, and no guesswork.

___

### The Singleton Factory Pattern

While `DisposableHost` does not have to be a singleton, a factory-style instance makes it easy to centralize events and keep code clean.

The following canonical example is representative of internal usage. For demonstration, it wires `BeginUsing`, `CountChanged`, and `FinalDispose` to a notifier from `IVSoftware.Portable.Threading`, allowing you to observe the host's lifecycle in real time.

```
public static DisposableHost DHostFactoryDemo
{
    get
    {
        if (_dhost is null)
        {
            _dhost = new DisposableHost();
            _dhost.BeginUsing += (sender, e) =>
                _dhost.OnAwaited(caller: nameof(DisposableHost.BeginUsing));
            _dhost.CountChanged += (sender, e) =>
                _dhost.OnAwaited(caller: nameof(DisposableHost.CountChanged));
            _dhost.FinalDispose += (sender, e) =>
                _dhost.OnAwaited(caller: nameof(DisposableHost.FinalDispose));
        }
        return _dhost;
    }
}
static DisposableHost? _dhost = null;
```

With that host in place, any overlapping operation can simply do:

```
using (DHostFactoryDemo.GetToken())
{
    // Perform work here.
    // The first token turns the cursor on; the last one turns it off.
}
```

No special locking, no extra flags - just deterministic cleanup based on participation in the shared lifetime.

___

### Demonstration: `DisposableHost` in Action

This MSTest sample uses `IVSoftware.WinOS.MSTest.Extensions` for inline test-limit generation.  
When the debugger pauses at `{ }`, the clipboard automatically contains escaped `expected` output ready for pasting.

```
[TestMethod]
public async Task Demo_DisposableHostBehavior()
{
    STAMethod dlgt = () => RunDemoAsync();
    await dlgt.RunInSTAThreadAsync();

    async Task RunDemoAsync()
    {
        string actual, expected;
        var stopwatch = Stopwatch.StartNew();
        List<string> builder = new(), wcBuilder = new();

        var DHostDemo = new DisposableHost(nameof(DHostDemo));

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

        var controlUT = new System.Windows.Forms.Control();
        _ = controlUT.Handle; // Force handle creation.

        controlUT.CursorChanged += (sender, e) =>
        {
            string state = controlUT.Cursor == Cursors.WaitCursor
                ? "WaitCursor"
                : "Default";
            wcBuilder.Add($"{stopwatch.Elapsed:mm\\:ss\\.ffff}  CursorChanged -> {state}");
        };

        async Task OuterWork()
        {
            try
            {
                using var waitCursor = DHostDemo.GetToken();
                controlUT.Invoke(() => controlUT.Cursor = Cursors.WaitCursor);
                await Task.Delay(TimeSpan.FromSeconds(0.25));
                await InnerWork();
                await Task.Delay(TimeSpan.FromSeconds(1.0));
            }
            finally
            {
                controlUT.Invoke(() => controlUT.Cursor = Cursors.Default);
                wcBuilder.Add($"{stopwatch.Elapsed:mm\\:ss\\.ffff}  DONE");
            }
        }

        async Task InnerWork()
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

        await OuterWork();
        stopwatch.Stop();

        actual = string.Join(Environment.NewLine, builder);
        actual.ToClipboardExpected();
        { }
        expected = @" 
00:00.0096  WAIT CURSOR BEGINS
00:00.0131  Name = DHostDemo Count = 1
00:00.2822  Name = DHostDemo Count = 2
00:00.7896  Name = DHostDemo Count = 1
00:02.0421  Name = DHostDemo Count = 0
00:02.0425  WAIT CURSOR ENDS";

        actual = string.Join(Environment.NewLine, wcBuilder);
        actual.ToClipboardExpected();
        { }
        expected = @" 
00:00.0141  CursorChanged -> WaitCursor
00:00.7899  CursorChanged -> Default
00:02.0426  DONE";

        #region L o c a l F x

        void localOnBeginUsing(object? sender, BeginUsingEventArgs e)
        {
            builder.Add($"{stopwatch.Elapsed:mm\\:ss\\.ffff}  WAIT CURSOR BEGINS");
        }

        void localOnCountChanged(object? sender, CountChangedEventArgs e)
        {
            builder.Add($"{stopwatch.Elapsed:mm\\:ss\\.ffff}  {e}");
        }

        void localOnFinalDispose(object? sender, FinalDisposeEventArgs e)
        {
            builder.Add($"{stopwatch.Elapsed:mm\\:ss\\.ffff}  WAIT CURSOR ENDS");
        }

        #endregion
    }
}
```

Typical test output:

```
00:00.0096  WAIT CURSOR BEGINS
00:00.0131  Name = DHostDemo Count = 1
00:00.2822  Name = DHostDemo Count = 2
00:00.7896  Name = DHostDemo Count = 1
00:02.0421  Name = DHostDemo Count = 0
00:02.0425  WAIT CURSOR ENDS

00:00.0141  CursorChanged -> WaitCursor
00:00.7899  CursorChanged -> Default
00:02.0426  DONE
```

In the output, the cursor's visible behavior aligns perfectly with the host's lifetime events:
the wait cursor stays active until every overlapping scope completes - no flicker, no race, and no premature reset.

___

This is the essence of IVSoftware.Portable.Disposable:  
make temporary shared contexts behave predictably, no matter how many hands touch them.

___

## We've barely scratched the surface

There’s a lot more going on beneath the simple token pattern you saw above.  
The following continuations unpack the deeper mechanics and use-cases that add more value than just a smarter `using` block.

### Event Patterns  
We used them above but did not explain them. A specialized `DHostEventHandlerClass` is now available to save us all from the tedious and error prone try-finally patterns for event add and remove, especially for the ephemeral uses often found in mstest.

[Event Patterns](./IVSoftware.Portable.Disposable/README/event-patterns.md)

___

### Dictionary as Context  
Every host doubles as a lightweight key–value store that exists only for the duration of its scope. This enables temporary, shared state (like a “current instance” reference) to travel safely across async or nested operations. 

[Dictionary as Context](./IVSoftware.Portable.Disposable/README/dictionary-as-context.md)

___

### Subclassing  
`DisposableHost` is not sealed. You can extend it to express domain-specific lifetimes — disposable databases, test sandboxes, connection pools, or any shared resource that needs clean teardown without leaks. 


[Subclassing](./IVSoftware.Portable.Disposable/README/subclassing.md)
___

### Batch Collection Updates  
The same lifetime logic powers `AutoObservableCollection<T>`, letting you batch or suppress notifications while bulk-updating items. This keeps your UI reactive but calm under load. 

[Batch Collection Updates](./IVSoftware.Portable.Disposable/README/batch-collection-updates.md)

___