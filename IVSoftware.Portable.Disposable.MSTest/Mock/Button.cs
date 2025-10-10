using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace IVSoftware.Portable.Disposable.MSTest.Mock
{
    class Button : INotifyPropertyChanged
    {
        public Cursor Cursor
        {
            get => _cursor;
            set
            {
                if (!Equals(_cursor, value))
                {
                    _cursor = value;
                    OnCursorChanged(EventArgs.Empty);
                    OnPropertyChanged();
                }
            }
        }
        private Cursor _cursor = Cursors.Default;

        /// <summary>
        /// Raises the Click event immediately and synchronously.
        /// Mirrors the behavior of Button.PerformClick, but without
        /// depending on a message pump or window handle.
        /// </summary>
        public void PerformClick()
        {
            OnClick(EventArgs.Empty);
        }

        /// <summary>
        /// Fires the Click event if any handlers are attached.
        /// </summary>
        protected virtual void OnClick(EventArgs e)
        {
            Click?.Invoke(this, e);
        }

        /// <summary>
        /// Fires the CursorChanged event if any handlers are attached.
        /// </summary>
        protected virtual void OnCursorChanged(EventArgs e)
        {
            CursorChanged?.Invoke(this, e);
        }

        public event EventHandler? Click;
        public event EventHandler? CursorChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
