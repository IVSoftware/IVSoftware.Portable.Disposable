# IVSoftware.Portable.Disposable

This library addresses a family of problems that ordinary `using` blocks and `try-catch-finally` patterns only partially solve.

It is designed for developers who work with contextual lifetimes — moments when code needs to share a temporary state across overlapping scopes, event subscriptions, or asynchronous workflows.

Common examples include:

- Overlapping wait cursors that linger too long or disappear too soon.  
- Ephemeral event subscriptions (especially in test code) that quietly remain attached after their scope ends.  
- Figuratively, the "Three-Body Problem" of UI flows — where multiple entry points all perform work on a shared logical context, creating tangled static references and thread-safety risks.

In these cases, what is needed is not just another try-finally, but a coordinated lifetime — a single shared scope that knows when the first participant arrives and the last one leaves.

That is the service that `DisposableHost` provides — a static dispenser of non-static contexts.  
Each host manages its own short-lived world: reference counted, event aware, and automatically self-cleaning.

___

### The Case of the Vanishing Wait Cursor

Let us begin with a familiar mystery: a wait cursor that blinks off too soon.

When both an outer and an inner routine manage the same cursor flag in their own try-finally blocks, the inner one inevitably finishes first and resets the cursor, even though the outer work is still running.  
The result feels random — a flickering cursor that disappears while the task is still in progress.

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

In practical terms, this means the cursor (or any shared resource) remains active until every participant has completed its work — no flicker, no race, and no guesswork.

___

### The Singleton Factory Pattern

While `DisposableHost` does not have to be a singleton, a factory-style instance makes it easy to centralize events and keep code clean.

The following canonical example is representative of internal usage. For demonstration, it wires `BeginUsing`, `CountChanged`, and `FinalDispose` to a notifier from `IVSoftware.Portable.Threading`, allowing you to observe the host’s lifecycle in real time.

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

No special locking, no extra flags — just deterministic cleanup based on participation in the shared lifetime.

___

This is the essence of IVSoftware.Portable.Disposable:  
make temporary shared contexts behave predictably, no matter how many hands touch them.
