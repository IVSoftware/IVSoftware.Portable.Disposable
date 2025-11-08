using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using static IVSoftware.Portable.Disposable.DisposableHost;

namespace IVSoftware.Portable.Disposable
{
    /// <summary>
    /// Returns true if busy
    /// </summary>
    [DebuggerDisplay("{ToString()}")]
    public class DisposableHost : Dictionary<string, object>
    {
        public DisposableHost() 
            : this(nameof(DisposableHost)) { }

        public DisposableHost(string name)
        {
            IsZero = () => Count == 0;
            NonZero = () => Count != 0;
            Name = name;
        }

        public static DisposableHost Create(
            FinalDisposeEventHandler onDispose,
            string name = null)
        {
            var dhost = new DisposableHost(name ?? $"DHostUnnamed{++_unnamedCount}");
            dhost.FinalDispose += onDispose;
            return dhost;
        }

        public static DisposableHost Create(
            BeginUsingEventHandler onInit, 
            FinalDisposeEventHandler onDispose,
            string name = null)
        {
            var dhost = new DisposableHost(name ?? $"DHostUnnamed{++_unnamedCount}");
            dhost.BeginUsing += onInit;
            dhost.FinalDispose += onDispose;
            return dhost;
        }

        public static DisposableHost Create(
            BeginUsingEventHandler onInit,
            CountChangedEventHandler onCountChanged,
            FinalDisposeEventHandler onDispose,
            string name = null)
        {
            var dhost = new DisposableHost(name ?? $"DHostUnnamed{++_unnamedCount}");
            dhost.BeginUsing += onInit;
            dhost.CountChanged += onCountChanged;
            dhost.FinalDispose += onDispose;
            return dhost;
        }
        public string Name { get; }
        private static uint _unnamedCount = 0;

        /// <summary>
        /// Another way of saying Count != 0.
        /// </summary>
        /// <remarks>
        /// USAGE: 
        /// If host name is Loading then if(Loading) returns true if Count is non-zero;
        /// </remarks>
        public static implicit operator bool(DisposableHost @this) =>
            @this.NonZero();

        private readonly DisposableTokenCollection _tokens = new DisposableTokenCollection();

        public DisposableToken[] Tokens => _tokens.ToArray();
        public new object this[string key]
        {
            get 
            {
                if (TryGetValue(key, out var value))
                {
                    return value;
                }
                return default;
            }
            set
            {
                if(ContainsKey(key)) 
                {
                    Debug.WriteLine($"A value for '{key}' already exists in {Name}");
                }
                else
                {
                    base[key] = value;
                }
            }
        }

        protected object _criticalSection = new object();
        private void Push(DisposableToken token)
        {
            BeginUsingEventArgs eBU = null;
            CountChangedEventArgs eCC = null;
            lock (_criticalSection)
            {
                bool isZeroB4 = _tokens.Count == 0;
                _tokens.Add(token);
                if (isZeroB4)
                {
                    eBU = new BeginUsingEventArgs(token);
                }
                if (!_releasedSenders.Contains(token.Sender))
                {
                    _releasedSenders.Add(token.Sender);
                }
                eCC = new CountChangedEventArgs(
                        token,
                        CountChangedAction.Push,
                        name: Name,
                        tokenCount: ReferenceCount,
                        keyCount: Keys.Count);
            }
            if(eBU != null)
            {
                OnBeginUsing(eBU);
            }
            // Must be LAST
            if (eCC != null)
            {
                OnCountChanged(eCC);
            }
        }
        private List<object> _releasedSenders { get; } = new List<object>();
        private void Pop(DisposableToken token)
        {
            CountChangedEventArgs eCC = null;
            FinalDisposeEventArgs eFD = null;
            lock (_criticalSection)
            {
                _tokens.Remove(token);
                eCC = new CountChangedEventArgs(
                        token,
                        CountChangedAction.Pop,
                        name: Name, 
                        tokenCount: ReferenceCount,
                        keyCount: Keys.Count);
                if (_tokens.Count == 0)
                {
                    var safeCopyOfSenders = 
                        new ReadOnlyCollection<object>(_releasedSenders.ToArray());
                    _releasedSenders.Clear();

                    // Update 251009
                    // Take a final snapshot of the dictionary values.
                    // Remember we have to clone it because the source is going away.
                    var safeCopyOfContext = new ReadOnlyDictionary<string, object>(
                        this.ToDictionary(_ => _.Key, _ => _.Value));

                    // This makes it safe and prudent to clear the values contained by this.
                    Clear();
                    eFD = new FinalDisposeEventArgs(
                            releasedSenders: safeCopyOfSenders,
                            snapshot: safeCopyOfContext);
                }
            }
            // Must be FIRST
            if (eCC != null)
            {
                OnCountChanged(eCC);
            }
            if (eFD != null)
            {
                OnFinalDispose(eFD);
            }
        }

        /// <summary>
        /// The dynamic token count value
        /// </summary>
        public int ReferenceCount => _tokens.Count;

        /// <summary>
        /// Represents the reference count, but renamed 
        /// to distinguish it from the context kvp count.
        /// </summary>
        [Obsolete("Use ReferenceCount instead. (Retained for backward compatibility only.)")]
        public int Count => ReferenceCount;

        /// <summary>
        /// The count of the context values in the dictionary.
        /// </summary>
        public int KeyCount => base.Count;


        /// <summary>
        /// Predicate for IsZero.
        /// </summary>
        /// <remarks>
        /// Default is "true if empty"
        /// </remarks>
        public Func<bool> IsZero { get; set; }

        /// <summary>
        /// Predicate for NonZero.
        /// </summary>
        /// <remarks>
        /// Default is "true if not empty"
        /// </remarks>
        public Func<bool> NonZero { get; set; }

        public IDisposable GetToken(object sender = null, Dictionary<string, object> properties = null)
        {
            var token = new DisposableToken(this, sender, properties);
            Push(token);
            return token;
        }

        public IDisposable GetToken(string key, object value) =>
            GetToken(this, key, value);

        public IDisposable GetToken(object sender, string key, object value)
        {
            var dict = new Dictionary<string, object> { { key, value } };
            var token = new DisposableToken(this, sender, dict);
            Push(token);
            return token;
        }

        #region V E R S I O N    2. 0
        public void InsertOrReplace(Enum enumVal)
        {
            this[enumVal.GetType().Name] = enumVal;
        }

        public void InsertOrReplace(string key, object value, bool removeNullValue = false)
        {
            if(value is null && removeNullValue)
            {
                Remove(key);
            }
            else
            {
                this[key] = value;
            }
        }
        #endregion V E R S I O N    2 . 0

        /// <summary>
        /// Nested class can call Pop()
        /// </summary>
        public class DisposableToken : IDisposable
        {
            public const string DefaultSender = nameof(DefaultSender);
            private readonly DisposableHost _owner;
            public object Sender { get; } = DefaultSender;
            public DisposableToken(DisposableHost owner, object sender, Dictionary<string, object> properties)
            {
                if(sender is Dictionary<string, object> theProperties && properties is null)
                {
                    // We have to assume that the intention was a token
                    // with a dictionary where the sender is not specified.
                    properties = theProperties;
                    sender = null;
                }

                _owner = owner;
                if (sender != null)
                {
                    Sender = sender;
                }
                else
                {   /* G T K */
                    // Otherwise leave at DefaultSender.
                }
                if (properties != null)
                {
                    foreach (var key in properties.Keys)
                    {
                        owner[key] = properties[key];                    
                    }
                }
            }

            public Dictionary<string, object> Properties => _owner;

            public virtual void Dispose()
            {
                IReadOnlyDictionary<string, object> safeCopyOfContext;
                lock (_owner._criticalSection)
                {
                    safeCopyOfContext =
                        new ReadOnlyDictionary<string, object>(
                            _owner.ToDictionary(_ => _.Key, _ => _.Value));
                }

                _owner.Pop(this);

                // Raise the new 2.0 Disposed event for DisposableToken.
                Disposed?.Invoke(this, new TokenDisposedEventArgs(safeCopyOfContext));
            }

            /// <summary>
            /// New 2.0 Disposed event for DisposableToken.
            /// [Careful] Bears no relation whatsoever to the DHost FinalDispose event. 
            /// </summary>
            public event EventHandler Disposed;
        }
        class DisposableTokenCollection : List<DisposableToken>{ }

        protected virtual void OnBeginUsing(BeginUsingEventArgs e)
        {
            BeginUsing?.Invoke(this, e);
        }

        public event BeginUsingEventHandler BeginUsing;

        protected virtual void OnCountChanged(CountChangedEventArgs e)
        {
            CountChanged?.Invoke(this, e);
        }

        public event CountChangedEventHandler CountChanged;
#if DEBUG
        uint _disposeSubscriptionCount = 0;
        protected virtual void OnFinalDispose(FinalDisposeEventArgs e)
        {
            _finalDispose?.Invoke(this, e);
        }
        public event FinalDisposeEventHandler FinalDispose
        {
            add
            {
                _disposeSubscriptionCount++;
                _finalDispose += value;
            }
            remove
            {
                _finalDispose -= value;
                _disposeSubscriptionCount--;
            }
        }
        event FinalDisposeEventHandler _finalDispose;
#else
        protected virtual void OnFinalDispose(FinalDisposeEventArgs e)
        {
            FinalDispose?.Invoke(this, e);
        }
        public event FinalDisposeEventHandler FinalDispose;
#endif
        public override string ToString()
        {
            List<string> keys;
            int count;

            lock (_criticalSection)
            {
                keys = Keys.ToList();
                count = base.Count;
            }

            var builder = new List<string>();

            if (!string.IsNullOrWhiteSpace(Name))
            {
                builder.Add($"Name = {Name}");
            }

            if (keys.Any())
            {
                builder.Add($"Keys({count}) = [{string.Join(",", keys)}]");
            }
            else
            {
                builder.Add("Keys = 0");
            }

            builder.Add($"Tokens = {ReferenceCount}");

            var preview = string.Join(" ", builder);
            return preview;
        }
    }

    public delegate void BeginUsingEventHandler(object sender, BeginUsingEventArgs e);
    public class BeginUsingEventArgs : EventArgs
    {
        public BeginUsingEventArgs(DisposableToken token)
        {
            AutoDisposableContext = token;
        }
        public DisposableToken AutoDisposableContext { get; private set; }
    }

    public delegate void FinalDisposeEventHandler(Object sender, FinalDisposeEventArgs e);
    public class FinalDisposeEventArgs : EventArgs
    {
        [Canonical]
        public FinalDisposeEventArgs(
            IReadOnlyCollection<object> releasedSenders, 
            IReadOnlyDictionary<string, object> snapshot)
        {
            ReleasedSenders = releasedSenders.ToArray();
            _snapshot = snapshot;
        }

        [Obsolete("Retained for backward compatibility only.")]
        public FinalDisposeEventArgs(object[] releasedSenders)
        {
            ReleasedSenders = releasedSenders;
        }
        /// <summary>
        /// A dictionary object wrapped in a tolerant [Indexer]
        /// </summary>
        private readonly IReadOnlyDictionary<string, object> _snapshot;

        /// <summary>
        /// Tolerant pattern for missing key retrieval.
        /// </summary>
        public object this[string key]
            => _snapshot.TryGetValue(key, out var value)
                ? value
                : default;

        // It's both the name AND the type that are legacy.
        [Careful(@"
        Do not modify this LEGACY PROPERTY TYPE object[] 
        e.g. by turning it into a ReadOnlyCollection.")]
        public object[] ReleasedSenders { get; }

        /// <summary>
        /// Exposes the total number of keys captured in the final snapshot.
        /// Exists separately to avoid ambiguity with the DHost.ReferencCount
        /// </summary>
        /// <remarks>
        /// Since we don't want to expose an ambiguous Count property, we
        /// forgo being a formal implementor of IReadOnlyDictionary even
        /// though in every other respect we are.
        /// </remarks>
        public int KeyCount => _snapshot.Count;

        #region O T H E R W I S E    S T A N D A R D    R E D I R E C T
        public IEnumerable<string> Keys => _snapshot.Keys;
        public IEnumerable<object> Values => _snapshot.Values;
        public bool ContainsKey(string key) => _snapshot.ContainsKey(key);
        public bool TryGetValue(string key, out object value) => _snapshot.TryGetValue(key, out value);
        public IEnumerator<KeyValuePair<string, object>> GetEnumerator() => _snapshot.GetEnumerator();
        #endregion O T H E R W I S E    S T A N D A R D    R E D I R E C T
    }

    public delegate void CountChangedEventHandler(object sender, CountChangedEventArgs e);
    public class CountChangedEventArgs : EventArgs
    {
        [Canonical]
        public CountChangedEventArgs(
            DisposableToken token,
            CountChangedAction action, 
            string name, 
            int tokenCount,
            int keyCount)
        {
            Token = token;
            Action = action;
            Name = name;
            ReferenceCount = tokenCount;
            KeyCount = keyCount;
        }

        [Obsolete("Retained for backward compatibility only.")]
        public CountChangedEventArgs(string name, int count)
        {
            Name = name;
            ReferenceCount = count;
        }
        public DisposableToken Token { get; }
        public CountChangedAction Action { get; }
        public string Name { get; }

        [Obsolete("Retained for backward compatibility only.")]
        [Careful("Do not remove.")]
        public int Count => ReferenceCount;

        /// <summary>
        /// The resulting token count after the push or pop has occurred.
        /// </summary>
        public int ReferenceCount { get; }

        /// <summary>
        /// The count of the context values in the dictionary.
        /// </summary>
        public int KeyCount { get; }
        public override string ToString() => Token.ToString();
    }

    public class TokenDisposedEventArgs : EventArgs
    {
        public TokenDisposedEventArgs(IReadOnlyDictionary<string, object> context)
        {
            ContextSnapshot = context;
        }
        public IReadOnlyDictionary<string, object> ContextSnapshot { get; }
    }
}
