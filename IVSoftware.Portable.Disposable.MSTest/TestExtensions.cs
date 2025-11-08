using System.Diagnostics;
using Application = System.Windows.Forms.Application;

namespace IVSoftware.Portable.Disposable.MSTest
{
    public delegate Task STAMethod();
    internal static class TestExtensions
    {
        public static string WriteLine(this Stopwatch @this, string msg, bool restart = false, bool composeOnly = false)
        {
            if (restart)
            {
                Debug.WriteLine(string.Empty); // New Line
                @this.Restart();
            }
            msg = $"{@this.Elapsed.ToString(@"mm\:ss\.ffff")} {msg}";
            if(!composeOnly)
            {
                Debug.WriteLine(msg);
            }
            return msg;
        }
    }
}

namespace IVSoftware.Portable.Disposable.MSTest.WinForms
{
    using System.Drawing;
    internal static class TestExtensions
    {
        public static void CenterCursorInClient(this Form form)
        {
            if (form is null)
                throw new ArgumentNullException(nameof(form));

            var rect = form.ClientRectangle;
            var center = new Point(rect.Left + rect.Width / 2,
                                   rect.Top + rect.Height / 2);

            Cursor.Position = form.PointToScreen(center);
        }


        /// <summary>
        /// Nudges the cursor position by a small offset in pixels, relative
        /// to its current screen position.
        ///
        /// Why it matters:
        /// Some systems or drivers only refresh the WaitCursor state
        /// when the pointer moves. This optional move-refresh-move
        /// cycle forces a repaint without disturbing focus.
        /// </summary>
        public static void NudgeCursor(this Form form, int deltaX = 1, int deltaY = 1, bool revert = false)
        {
            if (form is null)
                throw new ArgumentNullException(nameof(form));

            var original = Cursor.Position;
            var nudged = new Point(original.X + deltaX, original.Y + deltaY);

            Cursor.Position = nudged;


            if (revert)
            {
                // Invalidate a minimal area beneath the original cursor to prompt a repaint.
                var client = form.PointToClient(original);
                var rect = new Rectangle(client.X, client.Y, 2, 2);
                form.Invalidate(rect, invalidateChildren: false);
                form.Update(); // force paint now
                Cursor.Position = original;
            }
        }

        /// <summary>
        /// Supports a narrow unit test case:
        /// - "I want ONE control and I want it CENTERED."
        /// </summary>
        public static async Task<T> AddCenteredControl<T>(this Control parent, T child)
            where T : Control
        {
            var tcs = new TaskCompletionSource();

            child.Left = (parent.ClientSize.Width - child.Width) / 2;
            child.Top = (parent.ClientSize.Height - child.Height) / 2;
            child.Anchor = AnchorStyles.None;
            parent.Controls.Add(child);

            // Yield once so the UI thread can process the ControlAdded message.
            if (parent.IsHandleCreated)
            {
                parent.BeginInvoke(() => tcs.TrySetResult());
            }
            else
            {
                Debug.Fail($@"ADVISORY - First Time NEEDS VERIFICATION.");
                tcs.SetResult();
            }
            await tcs.Task;
            return child;
        }
    }
}
