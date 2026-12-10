using System;
using Constance;
using ConstanceKit.Ui;
using UnityEngine.SceneManagement;

namespace ConstanceKit.Core;

/// <summary>
/// High-level game lifecycle hooks built on the scene registry and <see cref="SceneManager"/>.
/// Initialized by the ConstanceKit plugin; mods subscribe instead of touching game events directly.
/// </summary>
public static class Lifecycle
{
    private static readonly object Gate = new();
    private static event Action? GameReadyEvent;
    private static event Action<Scene>? SceneLoadedWithSceneEvent;

    /// <summary>
    /// Raised every time the scene registry becomes available, which happens for the main menu as
    /// well as for in-game scenes. Subscribing while the registry is already active invokes the
    /// handler immediately once.
    /// </summary>
    public static event Action? GameReady
    {
        add
        {
            lock (Gate)
            {
                GameReadyEvent += value;
                if (value is not null && Game.IsInGame)
                {
                    SafeInvoke.All(value);
                }
            }
        }
        remove
        {
            lock (Gate)
            {
                GameReadyEvent -= value;
            }
        }
    }

    /// <summary>Raised for every scene load, with the scene name.</summary>
    public static event Action<string>? SceneLoaded;

    /// <summary>Raised when the start / main-menu scene (<c>ProdStartMenu</c>) loads.</summary>
    public static event Action? MainMenuLoaded;

    /// <summary>Raised when the in-game scene (<c>ProdMainScene</c>) loads.</summary>
    public static event Action? MainSceneLoaded;

    internal static event Action<Scene>? SceneLoadedWithScene
    {
        add
        {
            lock (Gate)
            {
                SceneLoadedWithSceneEvent += value;
            }
        }
        remove
        {
            lock (Gate)
            {
                SceneLoadedWithSceneEvent -= value;
            }
        }
    }

    internal static void Initialize()
    {
        CConSceneRegistry.OnSceneRegistryAwake += OnSceneRegistryAwake;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    internal static void Shutdown()
    {
        CConSceneRegistry.OnSceneRegistryAwake -= OnSceneRegistryAwake;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        lock (Gate)
        {
            SceneLoadedWithSceneEvent = null;
        }
    }

    private static void OnSceneRegistryAwake()
    {
        Action? handlers;
        lock (Gate)
        {
            handlers = GameReadyEvent;
        }
        SafeInvoke.All(handlers);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        string sceneName = scene.name;
        SafeInvoke.All(SceneLoaded, sceneName);
        SafeInvoke.All(SceneLoadedWithSceneEvent, scene);
        if (sceneName == UiPaths.Scenes.StartMenu)
        {
            SafeInvoke.All(MainMenuLoaded);
        }
        else if (sceneName == UiPaths.Scenes.Main)
        {
            SafeInvoke.All(MainSceneLoaded);
        }
    }
}
