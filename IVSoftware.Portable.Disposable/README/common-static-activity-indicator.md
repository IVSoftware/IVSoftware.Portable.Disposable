# [<](./common-activity-indicator.md)

## Common Static Activity indicator

Now suppose in your Maui app, you don't want the spinner to stop just because you change the view. After all, the new view might be a list that is still loading from the data store.

All you really have to do is declare it static, and this advice holds across platforms.

```
static DisposableHost DHostActivityIndicator { get; } =
        new DisposableHost(nameof(DHostActivityIndicator));
```

### Example - MAUI View Model

You might have various view models for your pages, for example this one for `MainPage`. As a strategy, what you can do next is have `IsBusy` track a non-zero count of `MainPage.DHostActivity` as set up in the ctor of the view model.

```
public class MainPageBindingContext : INotifyPropertyChanged
{
    public MainPageBindingContext()
    {
        var dhostActivity = MainPage.DHostActivity;

        dhostActivity.BeginUsing += (sender, e) =>
        {
            IsBusy = true;
        };

        dhostActivity.FinalDispose += (sender, e) =>
        {
            IsBusy = false;
        };
    }
    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (!Equals(_isBusy, value))
            {
                _isBusy = value;
                OnPropertyChanged();
            }
        }
    }
    bool _isBusy = default;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    public event PropertyChangedEventHandler? PropertyChanged;
}
```
#### XAML

It's common for `MainPage` to already have a binding to `IsBusy` from XAML for the busy spinner.

```
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:local ="clr-namespace:MauiAppWithBusy"
             x:Class="MauiAppWithBusy.MainPage">

    <ContentPage.BindingContext>
        <local:MainPageBindingContext/>
    </ContentPage.BindingContext>
    <Grid>
        <ScrollView>
            <VerticalStackLayout
                Padding="30,0"
                Spacing="25">
                <Image
                    Source="dotnet_bot.png"
                    HeightRequest="185"
                    Aspect="AspectFit"
                    SemanticProperties.Description="dot net bot in a race car number eight" />

                <Button
                    x:Name="CounterBtn"
                    Text="Click me" 
                    SemanticProperties.Hint="Counts the number of times you click"
                    Clicked="OnCounterClicked"
                    HorizontalOptions="Fill" />
            </VerticalStackLayout>
        </ScrollView>
        <!--The local spinner responds to the global count and makes
            the busy hand-off transparent across page changes.-->
        <ActivityIndicator
            IsRunning="{Binding IsBusy}"
            IsVisible="True"
            VerticalOptions="Center"
            HorizontalOptions="Center"
            Scale="2.0"
            Color="Fuchsia" />
    </Grid>

</ContentPage>
```

#### Check out a token from "anywhere"

Here, in the canonical boilerplate MAUI sample code, you can wrap the button click handler
in a using that invokes the spinner.

```
public partial class MainPage : ContentPage
{
    int count = 0;
    public MainPage() => InitializeComponent();
    private async void OnCounterClicked(object sender, EventArgs e)
    {
        // Check out a token each time you click.
        // NOTICE ONE THING:
        // - If you keep clicking within the 1-second latency
        //   set below, the spinner keeps spinning.
        // - Same thing goes if you check out a token
        //   from anywhere else in the app.
        using (DHostActivity.GetToken())
        {
            count++;

            if (count == 1)
                CounterBtn.Text = $"Clicked {count} time";
            else
                CounterBtn.Text = $"Clicked {count} times";

            SemanticScreenReader.Announce(CounterBtn.Text);
            // 1-second latency
            await Task.Delay(TimeSpan.FromSeconds(1));
        }
    }

    internal static DisposableHost DHostActivity = new(nameof(DHostActivity));
}
```
