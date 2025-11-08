### Batch Collection Updates

> **Note (2.0 context)**  
> This section first appeared in the 1.x documentation and remains valid in 2.0.  
> The core behavior is unchanged: `AutoObservableCollection<T>` still uses a
> `DisposableHost` under the hood to manage batched `CollectionChanged` events.  
> In 2.0, that internal host now follows the new event model - fully thread-safe,
> with all events raised outside internal locks - and the same lifetime logic
> that powers `WithOnDispose` also drives the batch refresh token.

The same lifetime logic powers `AutoObservableCollection<T>`, letting you batch or suppress notifications while bulk-updating items. This keeps your UI reactive but calm under load.

```csharp
public AutoObservableCollection<MyObservableItem> DataSource { get; } =
    new AutoObservableCollection<MyObservableItem>();

public void RunDemo()
{
    var stopwatch = Stopwatch.StartNew();
    string[] testData = new[]
    {
        "vivid",
        "radiant",
        "sapphire",
        "magnificent",
        "fiery",
        "splendid",
        "enchanting",
        "brilliant",
        "luminous",
        "vibrant"
    };

    // Subscribe to CollectionChanged event.
    DataSource.CollectionChanged += (sender, e) =>
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                if (e.NewItems != null)
                {
                    Debug.WriteLine(string.Empty);
                    Debug.WriteLine($"Elapsed {stopwatch.Elapsed:ss\\.fff}");
                    foreach (MyObservableItem item in e.NewItems)
                    {
                        Debug.WriteLine($"{nameof(TestClass.DataSource.CollectionChanged)} - {e.Action}: {item.Text}");
                    }
                }
                break;
            case NotifyCollectionChangedAction.Reset:
                if (e is NotifyCollectionResetEventArgs ePlus)
                {
                    Debug.WriteLine(string.Empty);
                    Debug.WriteLine($"Elapsed {stopwatch.Elapsed:ss\\.fff}");
                    foreach (MyObservableItem item in ePlus.OldItems)
                    {
                        Debug.WriteLine($"{nameof(TestClass.DataSource.CollectionChanged)} - {e.Action}: {item.Text}");
                    }
                }
                else
                {
                    Debug.WriteLine(string.Empty);
                    Debug.WriteLine($"Elapsed {stopwatch.Elapsed:ss\\.fff}");
                    Debug.WriteLine($"{nameof(TestClass.DataSource.CollectionChanged)} - {e.Action}: And that's all we know...");
                }
                break;
        }
    };

    DataSource.CollectionChangedBatch += (sender, e) =>
    {
        Debug.WriteLine(string.Empty);
        Debug.WriteLine($"Batch Update @ Elapsed {stopwatch.Elapsed:ss\\.fff}");
        var newItemsBatch =
            e.CollectionChangedEvents
             .Where(_ => _.Action == NotifyCollectionChangedAction.Add && _.NewItems != null)
             .SelectMany(_ => _.NewItems!.OfType<MyObservableItem>())
             .Distinct().ToList();

        foreach (MyObservableItem newItem in newItemsBatch)
        {
            Debug.WriteLine($"{nameof(TestClass.DataSource.CollectionChangedBatch)} - {NotifyCollectionChangedAction.Add}: {newItem.Text}");
        }
    };

    // Add ten items with events in real time.
    foreach (var text in testData)
    {
        DataSource.Add(text);
    }

    DataSource.Clear();

    // Now do the same thing, this time wrapping with IDisposable batch token.
    using (DataSource.GetBatchRefreshToken())
    {
        foreach (var text in testData)
        {
            DataSource.Add(text);
        }
    }
}
```

#### Analysis

The first block of input indicates that `CollectionChanged` fires in real time for every item added to the collection.

```text
Elapsed 00:002
CollectionChanged - Add: vivid
...
```

The second block shows `NotifyCollectionResetEventArgs` including information on items removed as a result of `Clear()`.

```text
Elapsed 00:045
CollectionChanged - Reset: vivid
...
```

The third block shows that the `CollectionChanged` events which occurred inside the `using` block were delivered together as a single batch when the scope ended.

```text
Batch Update @ Elapsed 00:059
CollectionChangedBatch - Add: vivid
...
```
