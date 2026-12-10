using System;
using System.Collections.Generic;
using System.Threading;
using Constance;
using ConstanceKit.Core;
using HarmonyLib;

namespace ConstanceKit;

/// <summary>
/// The modding event surface of ConstanceKit: game signals re-exposed through
/// <see cref="On{TSignal}(Action{TSignal})"/> and the unified <see cref="Damage"/> event.
/// With no handler registered the game behaves exactly like vanilla.
/// </summary>
public static class Events
{
    private static readonly object Gate = new();
    private static readonly Dictionary<Type, ISignalBridge> Bridges = new();
    private static Action<DamageEventArgs>? _damageHandlers;
    private static ModLog? _log;
    private static Harmony? _harmony;

    /// <summary>When true, every modified or cancelled attack is logged at debug level. Off by default.</summary>
    internal static bool VerboseDamageLogging = false;

    internal static bool HasDamageHandlers => Volatile.Read(ref _damageHandlers) is not null;

    /// <summary>
    /// Raised for every attack carrying a damage command, before the game applies it.
    /// See <see cref="DamageEventArgs"/> for source/target semantics and mutation rules.
    /// </summary>
    public static event Action<DamageEventArgs>? Damage
    {
        add
        {
            lock (Gate)
            {
                _damageHandlers += value;
            }
        }
        remove
        {
            lock (Gate)
            {
                _damageHandlers -= value;
            }
        }
    }

    /// <summary>
    /// Subscribes to a game signal (a nested struct of <see cref="Constance.ConRegistrySignals"/>,
    /// e.g. <c>ConRegistrySignals.JournalOpened</c>). The subscription is re-registered automatically
    /// when the scene registry changes (scene transitions); dispose the returned token to unsubscribe.
    /// </summary>
    public static IDisposable On<TSignal>(Action<TSignal> handler) where TSignal : struct, IConRegistrySignal
    {
        if (handler is null)
        {
            throw new ArgumentNullException(nameof(handler));
        }

        ISignalBridge bridge;
        lock (Gate)
        {
            if (Bridges.TryGetValue(typeof(TSignal), out ISignalBridge? existing))
            {
                bridge = existing;
            }
            else
            {
                bridge = new SignalBridge<TSignal>();
                Bridges[typeof(TSignal)] = bridge;
            }
        }

        ((SignalBridge<TSignal>)bridge).AddHandler(handler);
        bridge.Register();
        return new Subscription(() => ((SignalBridge<TSignal>)bridge).RemoveHandler(handler));
    }

    internal static void RaiseDamage(DamageEventArgs args)
    {
        Action<DamageEventArgs>? handlers = Volatile.Read(ref _damageHandlers);
        if (handlers is null)
        {
            return;
        }
        foreach (Action<DamageEventArgs> handler in handlers.GetInvocationList())
        {
            try
            {
                handler(args);
            }
            catch (Exception ex)
            {
                SafeInvoke.Log(handler.Method, ex);
            }
        }
    }

    internal static void LogDebug(string message) => _log?.Debug(message);

    internal static void Initialize(ModLog log)
    {
        _log = log;
        _harmony = new Harmony(ConstanceKit.Core.ConstanceKitPlugin.Guid);
        foreach (Type patchType in new[] { typeof(DamagePatch), typeof(ModsBackPatch) })
        {
            try
            {
                _harmony.CreateClassProcessor(patchType).Patch();
            }
            catch (Exception ex)
            {
                log.Error($"Could not patch '{patchType.Name}': {ex.Message}");
            }
        }
        Lifecycle.GameReady += OnGameReady;
    }

    internal static void Shutdown()
    {
        Lifecycle.GameReady -= OnGameReady;
        _harmony?.UnpatchSelf();
        _harmony = null;
        lock (Gate)
        {
            foreach (ISignalBridge bridge in Bridges.Values)
            {
                bridge.Unregister();
            }
            Bridges.Clear();
        }
    }

    private static void OnGameReady()
    {
        ISignalBridge[] bridges;
        lock (Gate)
        {
            bridges = new ISignalBridge[Bridges.Count];
            Bridges.Values.CopyTo(bridges, 0);
        }
        foreach (ISignalBridge bridge in bridges)
        {
            bridge.Register();
        }
    }

    private interface ISignalBridge
    {
        void Register();

        void Unregister();
    }

    private sealed class Subscription : IDisposable
    {
        private readonly Action _onDispose;
        private bool _disposed;

        internal Subscription(Action onDispose) => _onDispose = onDispose;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            _onDispose();
        }
    }

    private sealed class SignalBridge<T> : IConSceneSignalReceiver<T>, ISignalBridge where T : struct, IConRegistrySignal
    {
        private readonly object _gate = new();
        private readonly List<Action<T>> _handlers = new();
        private IConSceneRegistry? _registeredOn;

        internal void AddHandler(Action<T> handler)
        {
            lock (_gate)
            {
                _handlers.Add(handler);
            }
        }

        internal void RemoveHandler(Action<T> handler)
        {
            bool empty;
            lock (_gate)
            {
                _handlers.Remove(handler);
                empty = _handlers.Count == 0;
            }
            if (empty && _registeredOn is not null)
            {
                Unregister();
                lock (Gate)
                {
                    Bridges.Remove(typeof(T));
                }
            }
        }

        void ISignalBridge.Register() => Register();

        void ISignalBridge.Unregister() => Unregister();

        private void Register()
        {
            IConSceneRegistry? registry = Game.SceneRegistry;
            if (registry is null)
            {
                return;
            }
            lock (_gate)
            {
                if (_handlers.Count == 0 || ReferenceEquals(registry, _registeredOn))
                {
                    return;
                }
            }
            registry.Register(this);
            _registeredOn = registry;
        }

        private void Unregister()
        {
            try
            {
                _registeredOn?.Unregister(this);
            }
            catch
            {
                // Best effort: the registry may already be destroyed by a scene change.
            }
            _registeredOn = null;
        }

        public void OnSignal(T signal)
        {
            Action<T>[] snapshot;
            lock (_gate)
            {
                snapshot = _handlers.ToArray();
            }
            foreach (Action<T> handler in snapshot)
            {
                try
                {
                    handler(signal);
                }
                catch (Exception ex)
                {
                    SafeInvoke.Log(handler.Method, ex);
                }
            }
        }
    }
}
