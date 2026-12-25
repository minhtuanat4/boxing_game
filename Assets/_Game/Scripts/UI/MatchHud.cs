using UnityEngine;

namespace BoxingGame
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MatchManager))]
    public sealed class MatchHud : MonoBehaviour
    {
        private MatchManager match;
        private ArenaMovementSession session;
        private bool returningToMenu;
        private GUIStyle label;
        private GUIStyle title;
        private GUIStyle button;

        private void Awake()
        {
            match = GetComponent<MatchManager>();
            session = GetComponent<ArenaMovementSession>();
        }

        private bool IsSinglePlayer => session && session.SelectedDifficulty.HasValue;
        private bool IsLan => session && session.LanBridge;

        private void OnGUI()
        {
            label ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            title ??= new GUIStyle(label);
            button ??= new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
            label.fontSize = Mathf.Clamp(Screen.height / 48, 14, 24);
            title.fontSize = Mathf.Clamp(Screen.height / 23, 24, 52);
            button.fontSize = label.fontSize;

            var scores = match.Scores;
            float width = Mathf.Min(Screen.width - 24f, 532f);
            float left = (Screen.width - width) * 0.5f;
            float column = width / 3f;
            var top = new Rect(left, 14f, width, 65f);
            Panel(top);
            GUI.Label(new Rect(left, top.y, column, 38f), $"RED  {scores.RedScore}", label);
            GUI.Label(new Rect(left + 2f * column, top.y, column, 38f), $"{scores.BlueScore}  BLUE", label);
            GUI.Label(new Rect(left + column, top.y, column, 38f), FormatClock(match.State, match.TimeRemaining), label);
            if (match.RoundNumber > 0)
                GUI.Label(new Rect(left, top.y + 34f, width, 24f),
                    $"ROUND {match.RoundNumber} OF {match.RoundCount}" +
                    (IsSinglePlayer ? $"  ·  {session.SelectedDifficulty.Value.ToString().ToUpperInvariant()}" : ""), label);

            if (IsLan && LanSession.Current && GUI.Button(new Rect(Screen.width - 142f, Screen.height - 44f, 130f, 32f), "LEAVE LAN", button))
                LanSession.Current.Leave();

            switch (match.State)
            {
                case MatchState.Waiting:
                    ShowAction("WAITING", !IsLan && match.OwnsMatchSimulation ? "START MATCH" : null,
                        IsLan ? LanSession.Status : null);
                    break;
                case MatchState.Countdown:
                    GUI.Label(new Rect(left, Screen.height * 0.27f, width, 70f),
                        Mathf.Max(1, Mathf.CeilToInt((float)match.TimeRemaining)).ToString(), title);
                    break;
                case MatchState.RoundEnded:
                    if (match.RoundResult is MatchResult round)
                        ShowAction("ROUND OVER", null, $"RED {round.RedScore}  ·  {round.BlueScore} BLUE");
                    break;
                case MatchState.MatchEnded:
                    if (match.Result is MatchResult result)
                        ShowAction(ResultTitle(result.Outcome), match.OwnsMatchSimulation || IsLan ? "REMATCH" : null,
                            $"RED {result.RedScore}  ·  {result.BlueScore} BLUE", IsSinglePlayer);
                    break;
            }
        }

        private void ShowAction(string heading, string action, string detail = null, bool showMenu = false)
        {
            float width = Mathf.Min(Screen.width - 24f, 420f);
            float height = action != null ? 160f : 105f;
            float x = (Screen.width - width) * 0.5f;
            float y = Screen.height * 0.32f;
            Panel(new Rect(x, y, width, height));
            GUI.Label(new Rect(x, y + 5f, width, 63f), heading, title);
            if (detail != null)
                GUI.Label(new Rect(x, y + 63f, width, 30f), detail, label);
            if (returningToMenu)
                return;

            float buttonWidth = width * (showMenu ? 0.42f : 0.50f);
            float buttonX = x + width * (showMenu ? 0.06f : 0.25f);
            if (action != null && GUI.Button(new Rect(buttonX, y + 106f, buttonWidth, 40f), action, button))
            {
                if (IsLan)
                    session.LanBridge.RequestRematch();
                else
                    match.TryStartMatch();
            }
            if (showMenu && GUI.Button(new Rect(x + width * 0.52f, y + 106f, buttonWidth, 40f), "MAIN MENU", button))
                returningToMenu = SinglePlayerSession.ReturnToMenu() != null;
        }

        private string ResultTitle(MatchOutcome outcome) => outcome switch
        {
            MatchOutcome.RedWins => IsLan ? (session.LocalIsBlue ? "DEFEAT" : "VICTORY") : IsSinglePlayer ? "VICTORY" : "RED WINS",
            MatchOutcome.BlueWins => IsLan ? (session.LocalIsBlue ? "VICTORY" : "DEFEAT") : IsSinglePlayer ? "DEFEAT" : "BLUE WINS",
            _ => "DRAW"
        };

        private static string FormatClock(MatchState state, double seconds)
        {
            if (state == MatchState.Countdown || state == MatchState.Waiting)
                return "—";

            int remaining = Mathf.CeilToInt((float)seconds);
            return $"{remaining / 60:00}:{remaining % 60:00}";
        }

        private static void Panel(Rect rect)
        {
            Color previous = GUI.color;
            GUI.color = new Color(0.045f, 0.075f, 0.105f, 0.92f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
