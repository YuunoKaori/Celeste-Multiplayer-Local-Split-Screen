using Monocle;

namespace Celeste.Mod.CelesteMultiplayer
{
    internal static class TransitionSafety
    {
        public static void Load()
        {
            On.Celeste.Player.OnTransition += OnPlayerOnTransition;
        }

        public static void Unload()
        {
            On.Celeste.Player.OnTransition -= OnPlayerOnTransition;
        }

        private static void OnPlayerOnTransition(On.Celeste.Player.orig_OnTransition orig, Player self)
        {
            orig(PlayerSpawning.ResolveEnginePlayer(self));
        }
    }
}
