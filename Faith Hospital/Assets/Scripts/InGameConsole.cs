using System.Text;
using UnityEngine;

public class InGameConsole : MonoBehaviour
{
    readonly StringBuilder sb = new StringBuilder();
    Vector2 scroll;
    bool visible;
    bool errorsOnly = true;

    void Awake() => DontDestroyOnLoad(gameObject);
    void OnEnable() => Application.logMessageReceived += Handle;
    void OnDisable() => Application.logMessageReceived -= Handle;

    void Handle(string msg, string stack, LogType type)
    {
        if (errorsOnly && type != LogType.Error && type != LogType.Exception && type != LogType.Assert)
            return;

        string color = type == LogType.Exception || type == LogType.Error ? "red"
                     : type == LogType.Warning ? "yellow" : "white";

        sb.AppendLine($"<color={color}>[{type}] {msg}</color>");
        if (!string.IsNullOrEmpty(stack))
            sb.AppendLine($"<size=22>{stack}</size>");
        sb.AppendLine();

        if (sb.Length > 30000) sb.Remove(0, sb.Length - 20000);
    }

    void OnGUI()
    {
        float s = Screen.dpi > 0 ? Screen.dpi / 160f : 2f; // échelle selon l'écran
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        float w = Screen.width / s;
        float h = Screen.height / s;

        // Bouton toujours visible, en haut à droite
        if (GUI.Button(new Rect(w - 70, 5, 65, 35), visible ? "Close" : "Log"))
            visible = !visible;

        if (!visible) return;

        GUILayout.BeginArea(new Rect(0, 45, w, h * 0.6f), GUI.skin.box);
        GUILayout.BeginHorizontal();
        errorsOnly = GUILayout.Toggle(errorsOnly, "Erreurs seulement");
        if (GUILayout.Button("Clear", GUILayout.Width(70))) sb.Clear();
        GUILayout.EndHorizontal();

        // Scroll au doigt
        if (Event.current.type == EventType.MouseDrag)
            scroll.y += Event.current.delta.y;

        scroll = GUILayout.BeginScrollView(scroll);
        var style = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true, fontSize = 12 };
        GUILayout.Label(sb.ToString(), style);
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}