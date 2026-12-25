using UnityEngine;

namespace BoxingGame
{
    [DisallowMultipleComponent]
    public sealed class ChargeStatusHud : MonoBehaviour
    {
        private CharacterCombatController localCombat;
        private GUIStyle label;

        public void BindLocalFighter(CharacterCombatController combat) => localCombat = combat;

        private void OnGUI()
        {
            if (!localCombat || Event.current.type != EventType.Repaint)
                return;

            label ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            label.fontSize = Mathf.Clamp(Screen.height / 42, 13, 24);
            float width = Mathf.Min(196f, (Screen.width - 30f) * 0.5f);
            float y = Screen.height - 72f;
            float middle = Screen.width * 0.5f;
            DrawHand(PunchHand.Left, "J  LEFT", new Rect(middle - width - 6f, y, width, 42f));
            DrawHand(PunchHand.Right, "K  RIGHT", new Rect(middle + 6f, y, width, 42f));
        }

        private void DrawHand(PunchHand hand, string key, Rect frame)
        {
            float progress = localCombat.GetChargeProgress(hand);
            if (progress <= 0f)
                return;

            bool ready = localCombat.IsSpecialReady(hand);
            Color previous = GUI.color;
            GUI.color = new Color(0.045f, 0.075f, 0.105f, 0.92f);
            GUI.DrawTexture(frame, Texture2D.whiteTexture);
            GUI.color = ready ? new Color32(255, 222, 99, 255) : new Color32(81, 222, 252, 255);
            var fill = new Rect(frame.x + 5f, frame.yMax - 9f, (frame.width - 10f) * progress, 4f);
            GUI.DrawTexture(fill, Texture2D.whiteTexture);
            GUI.Label(new Rect(frame.x, frame.y + 3f, frame.width, 25f), ready ? key + "  READY" : key + "  CHARGING", label);
            GUI.color = previous;
        }
    }
}
