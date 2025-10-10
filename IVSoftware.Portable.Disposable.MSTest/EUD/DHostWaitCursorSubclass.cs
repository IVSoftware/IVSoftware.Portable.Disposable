namespace IVSoftware.Portable.Disposable.MSTest.EUD
{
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
}
