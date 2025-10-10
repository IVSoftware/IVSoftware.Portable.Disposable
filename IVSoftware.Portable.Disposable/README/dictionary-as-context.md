# [<](../../README.md)

## Dictionary as Context

`DisposableHost` is not just *like* a dictionary — it **is** one.  
It inherits directly from `Dictionary<string, object>` and behaves exactly as such for the lifetime of its scope.

During that lifetime, any participating object can freely inspect, add, remove, or replace values.  
This allows cooperating components to share short-lived state without resorting to static variables or global services.

### Context as a living dictionary

Each active host represents a small world of transient information.  
A common pattern is a **request–response exchange** within that world:

```csharp
// One component expresses a request.
dhost["DataRequest"] = new DataRequest(key: "UserProfile");

// Later in the same scope another component fulfills it.
dhost["DataRequest"] = userProfile;
```

#### Special accommodations for values that are `enum` — especially option flags

Because `DisposableHost` inherits from `Dictionary<string, object>`, you can store anything,  
but enums are a natural fit: they’re lightweight, self-describing, and easy to retrieve by name.

The `InsertOrReplace` helpers introduced in version 2.0 make this especially concise.

```csharp
// Treats 'ContrivedFlags.Option' as { key = "ContrivedFlags" } while storing the enum intact.
public void InsertOrReplace(Enum enumVal)
{
    this[enumVal.GetType().Name] = enumVal;
}
```

##### Example

```csharp
// Store an option enum under its type name.
dhost.InsertOrReplace(ContrivedOptionFlag.DefinitelyNotDefault);

// Retrieve it later.
if (dhost.TryGetValue(nameof(ContrivedOptionFlag), out var value) &&
    value is ContrivedOptionFlag option)
{
    Debug.WriteLine($"Option is {option}");
}
```

You can also call this as a declarative way to set _and retract_ state based on the boolean option for whether to store the null or remove the key.

```csharp
// Normal dictionary sugar helper
public void InsertOrReplace(string key, object value, bool removeNullValue = false)
{
    if (value is null && removeNullValue)
        Remove(key);
    else
        this[key] = value;
}
```

##### Example

```csharp
dhost.InsertOrReplace("Status", OperationState.InProgress);
dhost.InsertOrReplace("Status", null, removeNullValue: true); // cleanly retracts
```

This pattern turns the dictionary into a **contextual enum hub** —  
a space where small option values can express what’s happening right now without heavy machinery.  
It’s ideal for signaling modes, user actions, or feature flags that only need to live for the lifetime of a token.

Under the hood it’s still key–value storage,  
but at runtime it reads like a dialogue of enums describing the system’s moment-to-moment state.

Every participant in the lifetime sees the same context, and all mutations remain isolated to that scope.

### The Final Dispose - The transition from ref count 1 to ref count 0

When the last token is disposed, `DisposableHost` takes a final snapshot of its live dictionary - cloning it into a sandboxed `ReadOnlyDictionary<string, object>` before clearing itself entirely to ensure that no lingering references survive. That immutable snapshot, together with a read-only collection of released senders, is then delivered through `FinalDisposeEventArgs`.

```csharp
private void Pop(DisposableToken token)
{
    lock (_criticalSection)
    {
        _tokens.Remove(token);
        CountChanged?.Invoke(this,
            new CountChangedEventArgs(token, CountChangedAction.Pop,
                name: Name, tokenCount: Count, keyCount: Keys.Count));

        if (_tokens.Count == 0)
        {
            var safeCopyOfSenders =
                new ReadOnlyCollection<object>(_releasedSenders.ToArray());
            _releasedSenders.Clear();

            // Take a final snapshot before clearing.
            var safeCopyOfContext = new ReadOnlyDictionary<string, object>(
                this.ToDictionary(_ => _.Key, _ => _.Value));

            Clear();

            FinalDispose?.Invoke(this,
                new FinalDisposeEventArgs(
                    releasedSenders: safeCopyOfSenders,
                    snapshot: safeCopyOfContext));
        }
    }
}
```

The result is a clean separation between the **live mutable context** and its **immutable historical record**.  
Objects within the scope can cooperate freely, and observers at teardown can still inspect what the context contained — without risking a race or a memory leak.

### Why it matters

This design makes `DisposableHost` a powerful coordination primitive.  
It provides a safe, discoverable, and automatically self-cleaning space for shared state:

- While active, it behaves like any other dictionary.  
- At disposal, it becomes a read-only snapshot of itself.  
- After disposal, it leaves no trace.

It’s a small but profound idea: a dictionary that knows when its story is over.
