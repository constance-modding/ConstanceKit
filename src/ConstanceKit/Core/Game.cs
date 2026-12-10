using Constance;

namespace ConstanceKit.Core;

/// <summary>
/// Safe access to the running game's scene registry and player. Never throws when the game is not
/// ready (menus, early boot): <see cref="CConSceneRegistry.Instance"/> can call <c>Application.Quit()</c>
/// when no registry exists while playing, so everything here goes through
/// <see cref="CConSceneRegistry.TryGetInstance"/> instead.
/// </summary>
public static class Game
{
    /// <summary>The current scene registry, or null when none is active (menus, boot).</summary>
    public static IConSceneRegistry? SceneRegistry => CConSceneRegistry.TryGetInstance(out IConSceneRegistry? registry) ? registry : null;

    /// <summary>
    /// True when a scene registry is active. This is the case in the main menu as well as in loaded
    /// game scenes, so it does not by itself mean gameplay is in progress.
    /// </summary>
    public static bool IsInGame => SceneRegistry is not null;

    /// <summary>
    /// The first player entity, or null when there is no player yet (start menu) or it cannot be read.
    /// </summary>
    public static IConPlayerEntity? Player
    {
        get
        {
            try
            {
                return SceneRegistry?.PlayerOne;
            }
            catch
            {
                return null;
            }
        }
    }
}