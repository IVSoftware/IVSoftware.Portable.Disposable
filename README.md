# IVSoftware.Portable.Disposable

This library addresses a family of problems that ordinary `using` blocks and `try-catch-finally` patterns only partially solve.

It is designed for developers who deal with contextual lifetimes — moments when code needs to share a temporary state across overlapping scopes, event subscriptions, or asynchronous workflows.

Common examples include:

- Overlapping wait cursors that linger too long or disappear too soon.  
- Ephemeral event subscriptions (especially in test code) that quietly remain attached after their scope ends.  
- Figuratively, the Three-Body Problem of UI flows — where multiple entry points all perform work on a shared logical context, creating tangled static references and thread-safety risks.

In these cases, what is needed is not another try-finally, but a coordinated lifetime — a single shared scope that knows when the first participant arrives and the last one leaves.

That is the service that `DisposableHost` offers: a static dispenser of non-static contexts.  
Each host manages its own short-lived world — reference counted, event aware, and automatically self-cleaning.

___

## Quick Start

Browsing the library will reveal multiple use patterns, but most are syntactic sugar for a straightforward concept. 

First - and we've used this a lot in-house - a singleton factory-style pattern is a clean way to set up the events that you want in an encapsulated manner.

Second - for *test purposes only* - we're going to borrow the `OnAwaited` static notifier from the`IVSoftware.Portable.Threading` NuGet package in order to count events in the test that follows.

```
public static DisposableHost DHostFactoryDemo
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
static DisposableHost? _dhost = null;
```
### The Case of the Vanishing Wait Cursor

Now that the setup is in place, let’s look at a simple real-world problem: a wait cursor controlled by a plain boolean flag. When both an outer and an inner routine manage that flag in their own try–finally blocks, the inner one inevitably finishes first and switches the cursor off even though the outer work is still running. The result feels random — a flickering cursor that vanishes while the task isn’t done.

Think of it as turning a flat on/off switch into a small, intelligent counter. Instead of a single boolean that can only say “busy” or “not busy,” DisposableHost keeps track of how many overlapping operations are active. When the first one starts, the host turns the cursor on; when the last one finishes, it turns it off — no flicker, no race.

```

```
