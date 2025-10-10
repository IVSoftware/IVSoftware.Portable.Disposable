# [<](../../README.md)

## The Case of the Vanishing Wait Cursor

Let us begin with a familiar mystery: a wait cursor that blinks off too soon.

When both an outer and an inner routine manage the same cursor flag in their own try-finally blocks, the inner one inevitably finishes first and resets the cursor, even though the outer work is still running. The result feels random - a flickering cursor that disappears while the task is still in progress.

This gives a first peek at `using` contexts at a static or shared scope.

___

### Before

This illustrates the problem and leads to questions:

- How do I know if the indicator is already running, and who requested it to begin with?
- What if the first caller drops off before the second, or the other way around?

___

```csharp
async Task Outer()
{
    try
    {
        // The outer task begins the long-running work.
        Cursor = Cursors.WaitCursor;
        await Inner();
        await Task.Delay(1000); // still working...
    }
    finally
    {
        // Being the responsible coder that you are, you
        // make sure to end the activity indication no matter what.
        Cursor = Cursors.Default;
    }
}

async Task Inner()
{
    try
    {
        // The inner subtask also signals long running work.
        // It must do this - there is simply no guarantee that 
        // it will always be called from Outer method.
        Cursor = Cursors.WaitCursor;
        await Task.Delay(250);
    }
    finally
    {
        // COLLISION:
        // - End it responsibly here and you disappear it with much
        //   more long-running work still to go in the Outer caller.
        // - But if you leave it running based on "Outer started it" 
        //   then you leave open the possibility of hanging.
        Cursor = Cursors.Default; // cursor disappears here
    }
}
```
___

_Now, we entertain that we might need something that is both static **and** thread-safe._

_We notice a twinge of pain as we enter that thought..._ 

___

### Solution with `DisposableHost`


```
// For the test results
string actual, expected;
var wcBuilder = new List<string>();
var stopwatch = Stopwatch.StartNew();

context.MainForm.Text = "The Vanishing Cursor Mystery Solved!";
await Task.Delay(TimeSpan.FromSeconds(2));

// DHost: Visible to both methods (and often a static dispenser of non-static tokens).
// Create With Events: Using the provided factory method.
var dhostWaitCursor = DisposableHost.Create(
    onInit: (sender, e) =>
    {
        // Whenever count goes from 0 to 1, SET THE CURSOR TO SPIN
        context.MainForm.Cursor = Cursors.WaitCursor;
    },
    onDispose: (sender, e) =>
    {
        // Whenever the count finally returns to nothing, RESTORE NORMAL CURSOR
        context.MainForm.Cursor = Cursors.Default;
        context.MainForm.NudgeCursor(revert: true);
    },
    name: "DHost for Wait Cursor");

// For testing, we listen for cursor to change on Main Form
context.MainForm.CursorChanged += (sender, e) =>
{
    // Record elapsed time and current cursor state
    string state = context.MainForm.Cursor == Cursors.WaitCursor
        ? "WaitCursor"
        : "Default";

    wcBuilder.Add(stopwatch.WriteLine($"CursorChanged: {state}"));
};
var tasks = new List<Task>();

// Using the same overlap scenario as before.
async Task OuterMethod()
{
    // try-finally no longer needed for wait cursor

    wcBuilder.Add((context.MainForm.Text = stopwatch.WriteLine($"Main Form (Not Busy)", restart: true)));
    await Task.Delay(TimeSpan.FromSeconds(1));

    // Now, CHECK OUT A TOKEN for activity indicator
    // It begins to spin when the reference count is first incremented.
    // No longer needed:
    // context.MainForm.Cursor = Cursors.WaitCursor;
    using (var token = dhostWaitCursor.GetToken())
    {

        wcBuilder.Add(context.MainForm.Text = stopwatch.WriteLine($"Busy:  {nameof(OuterMethod)}"));
        await Task.Delay(TimeSpan.FromSeconds(1));
        await InnerMethod();
        await Task.Delay(TimeSpan.FromSeconds(2));
    }
    // No longer busy
    wcBuilder.Add(context.MainForm.Text = stopwatch.WriteLine($"Main Form (Not Busy)  {nameof(OuterMethod)}"));
    await Task.Delay(TimeSpan.FromSeconds(2));
}

async Task InnerMethod()
{
    // try-finally no longer needed for wait cursor
    
    // (Shown declaration style for the block)
    // Check out a SECOND token.
    using var token = dhostWaitCursor.GetToken();

    wcBuilder.Add(context.MainForm.Text = stopwatch.WriteLine($"Still busy:  {nameof(InnerMethod)}"));
    await Task.Delay(TimeSpan.FromSeconds(0.5));
}

// Run the test
await OuterMethod();

actual = string.Join(Environment.NewLine, wcBuilder);
{ } // <- L O O K
```

The debugging log now shows, in particular, that we are spinning for the full 4 seconds of the overlapped work.

```plaintext
00:00.0000 Main Form (Not Busy)
00:01.0241 CursorChanged: WaitCursor
00:01.0273 Busy:  OuterMethod
00:02.0394 Still busy:  InnerMethod
00:04.5684 CursorChanged: Default
00:04.5731 Main Form (Not Busy)  OuterMethod
```

## Taking it Further

Now suppose in your Maui app, you don't want the spinner to stop just because you change the view. After all, the new view might be a list that is still loading from the data store.



[Common Static Activity Indicator](https://github.com/IVSoftware/IVSoftware.Portable.Disposable/blob/master/IVSoftware.Portable.Disposable/README/common-static-activity-indicator.md)
___