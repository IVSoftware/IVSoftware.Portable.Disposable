namespace MauiAppWithBusy
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();

            MainPage = new AppShell();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            TopLevelControl = base.CreateWindow(activationState);
#if WINDOWS
            TopLevelControl.Created += (_, _) =>
            {
                if (TopLevelControl.Handler?.PlatformView is Microsoft.UI.Xaml.Window nativeWindow)
                {
                    nativeWindow.Activate();

                    IntPtr hWnd = WinRT.Interop.WindowNative.GetWindowHandle(nativeWindow);
                    var winId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hWnd);

                    var displayArea = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(
                        winId,
                        Microsoft.UI.Windowing.DisplayAreaFallback.Primary
                    );

                    var appWindow = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(winId);
                    appWindow.Resize(new(540, 960));
                    appWindow.Move(new(
                        displayArea.WorkArea.X + (displayArea.WorkArea.Width - 540) / 2,
                        displayArea.WorkArea.Y + (displayArea.WorkArea.Height - 960) / 2
                    ));
                }
            };
#endif

            return TopLevelControl;
        }
        public static Window? TopLevelControl { get; private set; }
    }
}
