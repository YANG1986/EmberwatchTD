using UnityEngine;

namespace Emberwatch
{
    /// <summary>Starts the game from the tiny Boot scene (or any empty scene in the editor).</summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateGame()
        {
            if (Object.FindObjectOfType<GameManager>() != null)
            {
                return;
            }

            GameObject root = new GameObject("EmberwatchTD_Runtime");
            Object.DontDestroyOnLoad(root);
            root.AddComponent<GameManager>();
        }
    }
}
