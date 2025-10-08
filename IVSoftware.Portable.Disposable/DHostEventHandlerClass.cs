using System;
using System.Linq;

namespace IVSoftware.Portable.Disposable
{
    /// <summary>
    /// Disposable host specialized for event handler cleanup.
    /// 
    /// This singleton maintains a registry of delegates or unsubscribe
    /// actions that must run when the host is finalized. The static
    /// DHostEventHandler property ensures a single instance, wiring
    /// FinalDispose to invoke all stored actions in sequence.
    /// 
    /// Usage pattern:
    /// - Acquire a token via GetToken, passing an Action that
    ///   unsubscribes an event handler.
    /// - While the token is in scope, the subscription is valid.
    /// - When the token is disposed, the associated unsubscribe
    ///   action is executed, guaranteeing event detachment.
    /// 
    /// This matters because event subscriptions are otherwise prone
    /// to memory leaks and dangling references. Centralizing cleanup
    /// in a disposable host provides deterministic release of event
    /// handlers, keeps tests predictable, and aligns with the project’s
    /// failure policy that teardown must not fail silently.
    /// </summary>
    public class DHostEventHandlerClass : DisposableHost
    {
        public static DHostEventHandlerClass DHostEventHandler
        {
            get
            {
                if (_dhost is null)
                {
                    _dhost = new DHostEventHandlerClass();
                    _dhost.FinalDispose += (sender, e) =>
                    {
                        foreach (var unsubscribe in _dhost.Values.OfType<Action>())
                        {
                            unsubscribe();
                        }
                    };
                }
                return _dhost;
            }
        }
        static DHostEventHandlerClass _dhost = null;

        /// <summary>
        /// Subscribes an event handler and returns a disposable token that 
        /// automatically unsubscribes it when disposed.
        /// 
        /// Example:
        ///
        /// Ephemeral Handler
        /// void localOnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        /// {
        /// }
        /// Subscribe for Scope
        /// using var token =
        ///     DHostEventHandler.GetToken<NotifyCollectionChangedEventHandler>(
        ///         _ => Brisk.CollectionChanged += _,
        ///         _ => Brisk.CollectionChanged -= _,
        ///         localOnCollectionChanged);
        /// </summary>         
        public IDisposable GetToken<THandler>(
            Action<THandler> add,
            Action<THandler> remove,
            THandler handler)
            where THandler : Delegate
        {
            add(handler);
            // Reuse the global singleton for bookkeeping and cleanup.
            var fromBase = GetToken(
                key: Guid.NewGuid().ToString(),
                value: (Action)(() => remove(handler)));
            return fromBase;
        }
    }
}
