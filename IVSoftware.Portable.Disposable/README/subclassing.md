# [<](../../README.md)

## Subclassing `DisposableHost`

When you need to expose a semantic event that reflects your domain - like "busy", "connected", or "recording" - without revealing the internal reference-count mechanics, subclassing DisposableHost lets you translate lifecycle changes into meaningful signals that match how users experience your feature (while hiding how the sausage is made).

```
class DHostWaitCursorSubclass : DisposableHost
{
    protected override void OnBeginUsing(BeginUsingEventArgs e)
    {
        base.OnBeginUsing(e);
        BusyChanged?.Invoke(this, new BusyChangedEventArgs(true));
    }
    protected override void OnCountChanged(CountChangedEventArgs e)
    {
        base.OnCountChanged(e);
    }
    protected override void OnFinalDispose(FinalDisposeEventArgs e)
    {
        base.OnFinalDispose(e);
        BusyChanged?.Invoke(this, new BusyChangedEventArgs(false));
    }
    public event EventHandler<BusyChangedEventArgs>? BusyChanged;
}

class BusyChangedEventArgs : EventArgs
{
    public BusyChangedEventArgs(bool busy) => Busy = busy;

    public bool Busy { get; }
}
```

### Example - Translating Reference Counts into Meaningful Signals

This example verifies that a subclass can publish a single, domain-specific event ("BusyChanged") while the underlying push/pop mechanics of DisposableHost remain invisible to the consumer.

```csharp
[ExampleMethod, Expected(@"
1 events SUBSCRIBED for TEST
One cycle
Busy=True
Busy=False
Two cycles
Busy=True
Busy=False
1 events UNSUBSCRIBED for TEST")]
public void Test_DHostWaitCursorSubclass()
{
    string actual, expected;
    var builder = new List<string>();
    var subclass = new DHostWaitCursorSubclass();

    // A local WithOnDispose block controls event subscription lifetime.
    using (this.WithOnDispose(
        onInit: (s, e) =>
        {
            subclass.BusyChanged += localHandler;
            builder.Add("1 events SUBSCRIBED for TEST");
        },
        onDispose: (s, e) =>
        {
            subclass.BusyChanged -= localHandler;
            builder.Add("1 events UNSUBSCRIBED for TEST");
        }))
    {
        builder.Add("One cycle");
        using (subclass.GetToken()) { }

        builder.Add("Two cycles");
        using (subclass.GetToken())
        {
            using (subclass.GetToken()) { }
        }
    }

    void localHandler(object? sender, EventArgs e)
    {
        if (e is BusyChangedEventArgs bc)
        {
            builder.Add($"Busy={bc.Busy}");
        }
    }

    actual = string.Join(Environment.NewLine, builder);
}
```

This small test demonstrates that your subclass can signal "busy" transitions in a natural, high-level way while the underlying token reference logic remains out of sight.  
The result is a clear and declarative contract between internal lifecycle management and the external state your users observe.

___

### Vibe Subclassing

I### Vibe Subclassing

It's actually pretty easy to do this same thing right out of the box.  
We'll close this section with a handy singleton factory style pull. Many will recognize it as a kind of `Lazy` init pattern, but that's not really the point.

What it gives you is a tidy little package that wires up all the events in one block. The only thing that doesn't self-contain is the event itself. Around here we've noticed it encourages good habits — you can spin up complex protected contexts (remember, it's just a temporary dictionary) without ever writing a formal subclass.

```
static DisposableHost DHostVibeSubclass
{
    get
    {
        if (_dhostVibeSubclass is null)
        {
            _dhostVibeSubclass = new DisposableHost(nameof(DHostVibeSubclass));
            _dhostVibeSubclass.BeginUsing += (sender, e) =>
            {
                BusyChangedVibe?.Invoke(DHostVibeSubclass, new BusyChangedEventArgs(true));
            };
            _dhostVibeSubclass.FinalDispose += (sender, e) =>
            {
                BusyChangedVibe?.Invoke(DHostVibeSubclass, new BusyChangedEventArgs(false));
            };
        }
        return _dhostVibeSubclass;
    }
}
static DisposableHost? _dhostVibeSubclass = null;
static event EventHandler<BusyChangedEventArgs>? BusyChangedVibe;
```

___

# Test driver

This functions in a very similar manner.

```


[ExampleMethod, Expected(@"
1 events SUBSCRIBED for TEST
One cycle
Busy=True
Busy=False
Two cycles
Busy=True
Busy=False
1 events UNSUBSCRIBED for TEST")]
public void Test_DHostWaitCursorVibeSubclass()
{
    string actual, expected;

    var builder = new List<string>();

    // This is a LOCAL WithOnDispose on 'this'
    // There is 1 push and 1 pop. Period.
    using (this.WithOnDispose(
        onInit: (sender, e) =>
        {
            // When done with the local block SUBSCRIBE.
            BusyChangedVibe += localHandler;
            builder.Add("1 events SUBSCRIBED for TEST");
        },
        onDispose: (sender, e) =>
        {
            // When done with the local block UNSUBSCRIBE.
            BusyChangedVibe -= localHandler;
            builder.Add("1 events UNSUBSCRIBED for TEST");
        }
        ))
    {
        builder.Add("One cycle");
        using (DHostVibeSubclass.GetToken()) { }

        builder.Add("Two nested cycles");
        using (DHostVibeSubclass.GetToken())
        {
            using (DHostVibeSubclass.GetToken()) { }
        }
    }

    void localHandler(object? sender, EventArgs eUnk)
    {
        switch (eUnk)
        {
            case CountChangedEventArgs e:
                builder.Add($"{e.Action} {e.ReferenceCount}");
                break;
            case BusyChangedEventArgs e:
                builder.Add($"Busy={e.Busy}");
                break;
            default:
                builder.Add(eUnk.GetType().Name);
                break;z
        }
    }
    actual = string.Join(Environment.NewLine, builder);
}
```



