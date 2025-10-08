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

Browsing the library will reveal multiple use patterns, but most are syntactic sugar for a straightforward concept. First - and we've used this a lot in-house - a singleton factory-stype pattern is a clean way to set up the events that you want in an encapsulated manner.

```

```

###
