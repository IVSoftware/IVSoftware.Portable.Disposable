using System;

namespace IVSoftware.Portable.Disposable
{
    public static partial class DHostExtensions
    {
        #region L O C A L    S C O P E    O N    ' T H I S '
        /// <summary>
        /// The simplest expression of a disposable lifetime where the domain is 
        /// strictly local and the action is strictly cleanup.
        /// </summary>
        public static DisposableHost.DisposableToken WithOnDispose(
            this object @this, 
            FinalDisposeEventHandler onDispose)
        {
            var dhost = new DisposableHost();
            // We still subscribe DHost.FinalDispose even though we
            // "could" in this case subscribe to token.Disposed.
            // The rationale is that the FinalDispose context is richer.
            dhost.FinalDispose += onDispose;

            return (DisposableHost.DisposableToken) dhost.GetToken(sender: @this);
        }

        /// <summary>
        /// Initialize and clean up a local scope.
        /// </summary>
        public static DisposableHost.DisposableToken WithOnDispose(
            this object @this, 
            BeginUsingEventHandler onInit, 
            FinalDisposeEventHandler onDispose)
        {
            var dhost = new DisposableHost();

            // We still subscribe DHost.BeginUsing even though we
            // "could" in this case interpret this as 'do now".
            // The rationale is that the BeginUsing context is richer.
            dhost.BeginUsing += onInit;

            // We still subscribe DHost.FinalDispose even though we
            // "could" in this case subscribe to token.Disposed.
            // The rationale is that the FinalDispose context is richer.
            dhost.FinalDispose += onDispose;

            return (DisposableHost.DisposableToken) dhost.GetToken(sender: @this);
        }

        /// <summary>
        /// Initialize and clean up a local scope.
        /// </summary>
        public static DisposableHost.DisposableToken WithOnDispose(
            this object @this, 
            BeginUsingEventHandler onInit, 
            CountChangedEventHandler onCountChanged, 
            FinalDisposeEventHandler onDispose)
        {
            var dhost = new DisposableHost();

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

            return (DisposableHost.DisposableToken) dhost.GetToken(sender: @this);
        }


        #endregion L O C A L    S C O P E    O N    ' T H I S '

        #region S H A R E D    S C O P E    ( e. g. S t a t i c)
        public static IDisposable WithOnDispose(
            this DisposableHost dhostStatic, 
            FinalDisposeEventHandler onFinalDispose)
        {
            dhostStatic.FinalDispose += onFinalDispose;

            return dhostStatic.GetToken();
        }

        public static IDisposable WithOnDispose(
            this DisposableHost dhostStatic,
            object sender,
            FinalDisposeEventHandler onFinalDispose)
        {
            dhostStatic.FinalDispose += onFinalDispose;

            return dhostStatic.GetToken(sender);
        }
        #endregion S H A R E D    S C O P E   ( e. g. S t a t i c)

    }
}
