using IVSoftware.Portable.Threading;
using System;
using System.Diagnostics;
using static IVSoftware.Portable.Disposable.DisposableHost;

namespace IVSoftware.Portable.Disposable
{
    /// <summary>
    /// Provides a family of extension methods that coordinate local and shared
    /// disposable lifetimes through the DisposableHost pattern.
    /// </summary>
    /// <remarks>
    /// Each overload wires a predictable sequence of events that mirror the host's
    /// internal reference-count transitions:
    /// 
    ///   1.  When the first token is acquired, the host raises BeginUsing.
    ///   2.  Each token increment or decrement raises CountChanged.
    ///   3.  When the final token is released, the host raises FinalDispose.
    /// 
    /// The extensions guarantee that any user-supplied onDispose handler executes
    /// before the framework's own cleanup. Raising the `Awaited` event is debug hook.
    /// This sequencing ensures that application logic always runs against a
    /// still-intact context, while the host and its event subscriptions self-remove 
    /// deterministically afterward.
    /// 
    /// Local overloads create a short-lived, ephemeral host whose domain is limited
    /// to the current object instance.  Shared overloads operate on a long-lived
    /// static host that manages overlapping lifetimes across multiple callers.
    /// </remarks>

    public static partial class DHostExtensions
    {
        #region L O C A L    S C O P E    O N    ' T H I S '
        /// <summary>
        /// The simplest expression of a disposable lifetime where the domain is 
        /// strictly local and the action is strictly cleanup.
        /// </summary>
        public static IDisposable WithOnDispose(
            this object @this, 
            FinalDisposeEventHandler onDispose)
        {
            Debug.Assert(@this.GetType() != typeof(DisposableHost), "Routing error.");
            var dhost = new DisposableHost(nameof(DHostEphemeral));
            // We still subscribe DHost.FinalDispose even though we
            // "could" in this case subscribe to token.Disposed.
            // The rationale is that the FinalDispose context is richer.
            dhost.FinalDispose += onDispose;

            // Subscribe last
            dhost.FinalDispose += localStaticCleanup;
            return dhost.GetToken(sender: @this);

            #region L o c a l F x 
            void localStaticCleanup(object _, FinalDisposeEventArgs e)
            {
                // Remove this
                dhost.FinalDispose -= localStaticCleanup;
                // Remove orig
                dhost.FinalDispose -= onDispose;
                dhost.OnAwaited();
            }
            #endregion L o c a l F x
        }

        /// <summary>
        /// Initialize and clean up a local scope.
        /// </summary>
        public static IDisposable WithOnDispose(
            this object @this, 
            BeginUsingEventHandler onInit, 
            FinalDisposeEventHandler onDispose)
        {
            Debug.Assert(@this.GetType() != typeof(DisposableHost), "Routing error.");
            var dhost = new DisposableHost(nameof(DHostEphemeral));

            // We still subscribe DHost.BeginUsing even though we
            // "could" in this case interpret this as 'do now".
            // The rationale is that the BeginUsing context is richer.
            dhost.BeginUsing += onInit;

            // We still subscribe DHost.FinalDispose even though we
            // "could" in this case subscribe to token.Disposed.
            // The rationale is that the FinalDispose context is richer.
            dhost.FinalDispose += onDispose;

            // Subscribe last
            dhost.FinalDispose += localStaticCleanup;
            return dhost.GetToken(sender: @this);

            #region L o c a l F x 
            void localStaticCleanup(object _, FinalDisposeEventArgs e)
            {
                // Remove this
                dhost.FinalDispose -= localStaticCleanup;
                // Remove orig
                dhost.BeginUsing -= onInit;
                dhost.FinalDispose -= onDispose;
                dhost.OnAwaited();
            }
            #endregion L o c a l F x
        }

        /// <summary>
        /// Initialize and clean up a local scope.
        /// </summary>
        public static IDisposable WithOnDispose(
            this object @this, 
            BeginUsingEventHandler onInit, 
            CountChangedEventHandler onCountChanged, 
            FinalDisposeEventHandler onDispose)
        {
            Debug.Assert(@this.GetType() != typeof(DisposableHost), "Routing error.");
            var dhost = new DisposableHost(nameof(DHostEphemeral));

            // We still subscribe DHost.BeginUsing even though we
            // "could" in this case interpret this as 'do now".
            // The rationale is that the BeginUsing context is richer.
            dhost.BeginUsing += onInit;

            // Detailed snapshot when things change.
            dhost.CountChanged += onCountChanged;

            // We still subscribe DHost.FinalDispose even though we
            // "could" in this case subscribe to token.Disposed.
            // The rationale is that the FinalDispose context is richer.
            dhost.FinalDispose += onDispose;

            // Subscribe last
            dhost.FinalDispose += localStaticCleanup;
            return dhost.GetToken(sender: @this);
            #region L o c a l F x 
            void localStaticCleanup(object _, FinalDisposeEventArgs e)
            {
                // Remove this
                dhost.FinalDispose -= localStaticCleanup;
                // Remove orig
                dhost.BeginUsing -= onInit;
                dhost.CountChanged -= onCountChanged;
                dhost.FinalDispose -= onDispose;
                dhost.OnAwaited();
            }
            #endregion L o c a l F x
        }
        #endregion L O C A L    S C O P E    O N    ' T H I S '

        #region S H A R E D    S C O P E    ( e. g. S t a t i c)
        public static IDisposable WithOnDispose(
            this DisposableHost dhostStatic, 
            FinalDisposeEventHandler onDispose)
        {
            dhostStatic.FinalDispose += onDispose;

            // Subscribe last
            dhostStatic.FinalDispose += localStaticCleanup;
            return dhostStatic.GetToken();

            #region L o c a l F x             
            void localStaticCleanup(object _, FinalDisposeEventArgs e)
            {
                // Remove this
                dhostStatic.FinalDispose -= localStaticCleanup;
                // Remove orig
                dhostStatic.FinalDispose -= onDispose;
                dhostStatic.OnAwaited();
            }
            #endregion L o c a l F x
        }

        public static IDisposable WithOnDispose(
            this DisposableHost dhostStatic,
            object sender,
            FinalDisposeEventHandler onDispose)
        {
            dhostStatic.FinalDispose += onDispose;

            // Subscribe last
            dhostStatic.FinalDispose += localStaticCleanup;
            return (DisposableToken)dhostStatic.GetToken(sender);

            #region L o c a l F x 
            void localStaticCleanup(object _, FinalDisposeEventArgs e)
            {
                // Remove this
                dhostStatic.FinalDispose -= localStaticCleanup;
                // Remove orig
                dhostStatic.FinalDispose -= onDispose;
                dhostStatic.OnAwaited();
            }
            #endregion L o c a l F x
        }

        public static IDisposable WithOnDispose(
            this DisposableHost dhostStatic,
            BeginUsingEventHandler onInit,
            FinalDisposeEventHandler onDispose)
        {
            dhostStatic.BeginUsing += onInit;
            dhostStatic.FinalDispose += onDispose;

            // Subscribe last
            dhostStatic.FinalDispose += localStaticCleanup;
            return dhostStatic.GetToken();

            #region L o c a l F x 
            void localStaticCleanup(object _, FinalDisposeEventArgs e)
            {
                // Remove this
                dhostStatic.FinalDispose -= localStaticCleanup;
                // Remove orig
                dhostStatic.BeginUsing -= onInit;
                dhostStatic.FinalDispose -= onDispose;
                dhostStatic.OnAwaited();
            }
            #endregion L o c a l F x
        }

        public static IDisposable WithOnDispose(
            this DisposableHost dhostStatic,
            object sender,
            BeginUsingEventHandler onInit,
            FinalDisposeEventHandler onDispose)
        {
            dhostStatic.BeginUsing += onInit;
            dhostStatic.FinalDispose += onDispose;


            // Subscribe last
            dhostStatic.FinalDispose += localStaticCleanup;
            return (DisposableToken)dhostStatic.GetToken(sender);

            #region L o c a l F x 
            void localStaticCleanup(object _, FinalDisposeEventArgs e)
            {
                // Remove this
                dhostStatic.FinalDispose -= localStaticCleanup;
                // Remove orig
                dhostStatic.BeginUsing -= onInit;
                dhostStatic.FinalDispose -= onDispose;
                dhostStatic.OnAwaited();
            }
            #endregion L o c a l F x
        }

        public static IDisposable WithOnDispose(
            this DisposableHost dhostStatic,
            BeginUsingEventHandler onInit,
            CountChangedEventHandler onCountChanged,
            FinalDisposeEventHandler onDispose)
        {
            dhostStatic.BeginUsing += onInit;
            dhostStatic.CountChanged += onCountChanged;
            dhostStatic.FinalDispose += onDispose;

            // Subscribe last
            dhostStatic.FinalDispose += localStaticCleanup;
            return dhostStatic.GetToken();

            #region L o c a l F x 
            void localStaticCleanup(object _, FinalDisposeEventArgs e)
            {
                // Remove this
                dhostStatic.FinalDispose -= localStaticCleanup;
                // Remove orig
                dhostStatic.BeginUsing -= onInit;
                dhostStatic.CountChanged -= onCountChanged;
                dhostStatic.FinalDispose -= onDispose;
                dhostStatic.OnAwaited();
            }
            #endregion L o c a l F x
        }

        public static IDisposable WithOnDispose(
            this DisposableHost dhostStatic,
            object sender,
            BeginUsingEventHandler onInit,
            CountChangedEventHandler onCountChanged,
            FinalDisposeEventHandler onDispose)
        {
            dhostStatic.BeginUsing += onInit;
            dhostStatic.CountChanged += onCountChanged;
            dhostStatic.FinalDispose += onDispose;

            // Subscribe last
            dhostStatic.FinalDispose += localStaticCleanup;
            return dhostStatic.GetToken(sender);

            #region L o c a l F x 
            void localStaticCleanup(object _, FinalDisposeEventArgs e)
            {
                // Remove this
                dhostStatic.FinalDispose -= localStaticCleanup;
                // Remove orig
                dhostStatic.BeginUsing -= onInit;
                dhostStatic.CountChanged -= onCountChanged;
                dhostStatic.FinalDispose -= onDispose;
                dhostStatic.OnAwaited();
            }
            #endregion L o c a l F x
        }
        #endregion S H A R E D    S C O P E   ( e. g. S t a t i c)
    }
}
