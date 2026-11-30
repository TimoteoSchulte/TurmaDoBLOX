using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TurmaDoBlox.Core;

/// <summary>Mensagem curta no centro-baixo da tela (ex.: resultado de uma habilidade). Some sozinha.</summary>
public static class Toast
{
    private static TextMeshPro? _text;
    private static float _hideAt;

    public static void Show(string message, float seconds = 4f)
    {
        var hud = HudManager.Instance;
        if (hud == null || hud.TaskPanel == null || hud.TaskPanel.taskText == null) return;
        if (_text == null)
        {
            _text = Object.Instantiate(hud.TaskPanel.taskText, hud.transform);
            _text.name = "TB_Toast";
            _text.alignment = TextAlignmentOptions.Center;
            _text.enableWordWrapping = true;
            _text.rectTransform.sizeDelta = new Vector2(7f, 1.2f);
            _text.transform.localPosition = new Vector3(0f, -1.7f, -50f);
            _text.fontSize = 2.2f;
            _text.outlineWidth = 0.25f;
        }
        _text.text = message;
        _text.gameObject.SetActive(true);
        _hideAt = Time.time + seconds;
    }

    public static void Update()
    {
        if (_text != null && _text.gameObject.activeSelf && Time.time >= _hideAt) _text.gameObject.SetActive(false);
    }
}
