using IVSoftware.Portable.Disposable;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MauiAppWithBusy
{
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
}
