# Event Patterns

Event lifetimes can be tricky when a handler is only meant to live for a brief, well-defined scope.  
`DHostEventHandlerClass` applies the disposable-token pattern to event wiring, creating temporary subscriptions that clean themselves up automatically.

---

### Why It Matters

Some events exist only to signal a short-lived condition: a test waiting for a notification, a control responding to one state change, or an async operation confirming completion.  
These are *ephemeral connection points* — they exist near the horizon of an operation and should vanish cleanly when that horizon passes.  

`DHostEventHandlerClass` makes those lifetimes explicit.  
Each subscription lasts only as long as its disposable token.  
When the token is disposed, the handler is unsubscribed, guaranteeing cleanup even if the operation ends early or throws.

---

### Canonical Pattern

```csharp
void localOnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
{
    // Do something temporary.
}

using var token =
    DHostEventHandler.GetToken<NotifyCollectionChangedEventHandler>(
        _ => Brisk.CollectionChanged += _,
        _ => Brisk.CollectionChanged -= _,
        localOnCollectionChanged);
```

Here, the `using` block defines the lifetime of the subscription.  
When the block exits, the `remove` delegate runs through the host's cleanup registry, ensuring the event is detached automatically.

---

### Implementation Notes

`DHostEventHandlerClass` inherits from `DisposableHost` but specializes it to track `Action`
