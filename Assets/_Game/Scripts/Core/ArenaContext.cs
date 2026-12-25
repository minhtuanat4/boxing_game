using UnityEngine;
using UnityEngine.InputSystem;

namespace BoxingGame
{
    public sealed class ArenaContext : MonoBehaviour
    {
        [field: SerializeField] public GameplayConfig Configuration { get; private set; }
        [field: SerializeField] public InputActionAsset InputActions { get; private set; }
    }
}
