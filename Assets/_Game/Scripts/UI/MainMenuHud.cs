using UnityEngine;

namespace BoxingGame
{
    [DisallowMultipleComponent]
    public sealed class MainMenuHud : MonoBehaviour
    {
        [SerializeField] private NetworkingConfig networking = null;
        private SinglePlayerDifficulty difficulty = SinglePlayerDifficulty.Normal;
        private bool choosingDifficulty;
        private bool loading;
        private bool choosingLan;
        private string hostAddress = "127.0.0.1";
        private string port;
        private GUIStyle title;
        private GUIStyle label;
        private GUIStyle button;
        private GUIStyle input;

        private void Awake()
        {
            port = (networking ? networking.DefaultPort : 7777).ToString();
            choosingLan = !string.IsNullOrEmpty(LanSession.Status);
        }

        private void OnGUI()
        {
            title ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            label ??= new GUIStyle(title);
            button ??= new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
            input ??= new GUIStyle(GUI.skin.textField) { alignment = TextAnchor.MiddleCenter };
            title.fontSize = Mathf.Clamp(Screen.width / 17, 24, 56);
            label.fontSize = Mathf.Clamp(Screen.width / 38, 14, 22);
            button.fontSize = label.fontSize;
            input.fontSize = label.fontSize;

            float width = Mathf.Min(Screen.width - 24f, 510f);
            float x = (Screen.width - width) * 0.5f;
            float y = Mathf.Max(12f, (Screen.height - 320f) * 0.5f);
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color32(12, 21, 31, 255));
            Fill(new Rect(x, y, width, 320), new Color32(24, 38, 53, 255));
            Fill(new Rect(x, y, width, 5), new Color32(241, 74, 82, 255));
            GUI.Label(new Rect(x, y + 22, width, 67), "BOXING GAME", title);

            if (loading)
            {
                GUI.Label(new Rect(x, y + 109, width, 56), "Loading arena…", label);
                return;
            }

            if (choosingLan)
            {
                DrawLan(x, y, width);
                return;
            }

            if (!choosingDifficulty)
            {
                if (GUI.Button(new Rect(x + width * 0.15f, y + 118, width * 0.7f, 53), "SINGLE PLAYER", button))
                    choosingDifficulty = true;
                if (GUI.Button(new Rect(x + width * 0.15f, y + 184, width * 0.7f, 53), "LAN MULTIPLAYER", button))
                    choosingLan = true;
                return;
            }

            GUI.Label(new Rect(x, y + 96, width, 37), "OPPONENT DIFFICULTY", label);
            float slot = (width - 40f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                var option = (SinglePlayerDifficulty)i;
                Color original = GUI.backgroundColor;
                if (option == difficulty)
                    GUI.backgroundColor = new Color32(118, 199, 255, 255);

                if (GUI.Button(new Rect(x + 20f + i * slot, y + 140f, slot - 5f, 43f), option.ToString(), button))
                    difficulty = option;
                GUI.backgroundColor = original;
            }

            GUI.Label(new Rect(x, y + 187, width, 27), "Selected: " + difficulty, label);
            if (GUI.Button(new Rect(x + 20f, y + 237f, width * 0.26f, 44f), "BACK", button))
                choosingDifficulty = false;
            if (GUI.Button(new Rect(x + width * 0.33f, y + 237f, width * 0.63f, 44f), "START MATCH", button))
            {
                loading = true;
                if (SinglePlayerSession.StartMatch(difficulty) == null)
                    loading = false;
            }
        }

        private void DrawLan(float x, float y, float width)
        {
            if (LanSession.Current)
            {
                GUI.Label(new Rect(x + 16f, y + 105f, width - 32f, 70f), LanSession.Status,
                    new GUIStyle(label) { wordWrap = true });
                if (GUI.Button(new Rect(x + width * 0.26f, y + 230f, width * 0.48f, 42f), "CANCEL", button))
                    LanSession.Current.Leave();
                return;
            }

            float fieldWidth = width * 0.59f;
            float portX = x + width * 0.67f;
            GUI.Label(new Rect(x + 20f, y + 94f, fieldWidth, 28f), "HOST IP ADDRESS", label);
            GUI.Label(new Rect(portX, y + 94f, width * 0.24f, 28f), "PORT", label);
            hostAddress = GUI.TextField(new Rect(x + 20f, y + 126f, fieldWidth, 36f), hostAddress, 15, input);
            port = GUI.TextField(new Rect(portX, y + 126f, width * 0.24f, 36f), port, 5, input);
            if (GUI.Button(new Rect(x + 20f, y + 182f, width * 0.43f, 40f), "HOST GAME", button))
                LanSession.StartHost(port, networking);
            if (GUI.Button(new Rect(x + width * 0.51f, y + 182f, width * 0.43f, 40f), "JOIN GAME", button))
                LanSession.Join(hostAddress, port, networking);

            if (!string.IsNullOrEmpty(LanSession.Status))
            {
                var status = new GUIStyle(label) { fontSize = Mathf.Max(12, label.fontSize - 3), wordWrap = true };
                GUI.Label(new Rect(x + 16f, y + 227f, width - 32f, 38f), LanSession.Status, status);
            }

            if (GUI.Button(new Rect(x + width * 0.33f, y + 272f, width * 0.34f, 34f), "BACK", button))
                choosingLan = false;
        }

        private static void Fill(Rect rect, Color color)
        {
            Color original = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = original;
        }
    }
}
