using UnityEngine;

namespace BoxingGame
{
    [DisallowMultipleComponent]
    public sealed class BoxerHurtbox : MonoBehaviour
    {
        public BoxerRig Boxer { get; private set; }

        private void Awake() => Boxer = GetComponentInParent<BoxerRig>();
    }
}
