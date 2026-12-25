using UnityEngine;
using UnityEngine.SceneManagement;

namespace BoxingGame
{
    public sealed class Bootstrap : MonoBehaviour
    {
        private void Start()
        {
            SceneManager.LoadSceneAsync("Assets/_Game/Scenes/MainMenu.unity", LoadSceneMode.Single);
        }
    }
}
