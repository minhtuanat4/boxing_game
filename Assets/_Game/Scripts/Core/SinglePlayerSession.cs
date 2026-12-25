using UnityEngine;
using UnityEngine.SceneManagement;

namespace BoxingGame
{
    public enum SinglePlayerDifficulty : byte { Easy, Normal, Hard }

    public static class SinglePlayerSession
    {
        private const string Arena = "Assets/_Game/Scenes/BoxingArena.unity";
        private const string MainMenu = "Assets/_Game/Scenes/MainMenu.unity";
        private static SinglePlayerDifficulty? pendingDifficulty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => pendingDifficulty = null;

        public static AsyncOperation StartMatch(SinglePlayerDifficulty difficulty)
        {
            pendingDifficulty = difficulty;
            return SceneManager.LoadSceneAsync(Arena, LoadSceneMode.Single);
        }

        public static AsyncOperation ReturnToMenu()
        {
            Reset();
            return SceneManager.LoadSceneAsync(MainMenu, LoadSceneMode.Single);
        }

        internal static bool TryConsume(out SinglePlayerDifficulty difficulty)
        {
            bool selected = pendingDifficulty.HasValue;
            difficulty = pendingDifficulty.GetValueOrDefault();
            Reset();
            return selected;
        }
    }
}
