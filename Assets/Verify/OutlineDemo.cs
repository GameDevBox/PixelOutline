using UnityEngine;
using UnityEngine.InputSystem;

public sealed class OutlineDemo : MonoBehaviour
{
    [SerializeField] SpriteRenderer cropped;
    [SerializeField] SpriteRenderer padded;
    [SerializeField] SpriteRenderer hitSlime;

    MaterialPropertyBlock block;
    readonly Color[] colors = { new(1f, 0.81f, 0.17f), new(0.35f, 1f, 0.83f), new(1f, 0.43f, 0.67f) };
    int colorIndex;
    bool outline = true;
    float flashEnd;

    public void Configure(SpriteRenderer crop, SpriteRenderer pad, SpriteRenderer slime)
    {
        cropped = crop;
        padded = pad;
        hitSlime = slime;
    }

    void Awake() => block = new MaterialPropertyBlock();

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.oKey.wasPressedThisFrame) outline = !outline;
            if (keyboard.cKey.wasPressedThisFrame) CycleColor();
            if (keyboard.spaceKey.wasPressedThisFrame) TriggerFlash();
        }
        Apply(cropped, outline, 0f, colors[colorIndex]);
        Apply(padded, outline, 0f, colors[colorIndex]);
        Apply(hitSlime, false, Time.unscaledTime < flashEnd ? 1f : 0f, Color.white);
    }

    void Apply(SpriteRenderer sprite, bool enabled, float flash, Color color)
    {
        sprite.GetPropertyBlock(block);
        block.SetFloat("_Outline", enabled ? 1f : 0f);
        block.SetFloat("_Flash", flash);
        block.SetColor("_OutlineColor", color);
        sprite.SetPropertyBlock(block);
    }

    public void CycleColor() => colorIndex = (colorIndex + 1) % colors.Length;
    public void TriggerFlash() => flashEnd = Time.unscaledTime + 0.15f;

    void OnGUI()
    {
        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 960f * scale) / 2f,
            (Screen.height - 540f * scale) / 2f), Quaternion.identity, Vector3.one * scale);
        var title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 23 };
        var label = new GUIStyle(title) { fontSize = 16 };
        GUI.Label(new Rect(0, 25, 960, 42), "PIXEL OUTLINE LAB", title);
        GUI.Label(new Rect(46, 342, 235, 32), "CROPPED", label);
        GUI.Label(new Rect(256, 342, 235, 32), "PADDED / FULL RECT", label);
        GUI.Label(new Rect(465, 342, 235, 32), "HIT TARGET", label);
        GUI.Label(new Rect(679, 342, 235, 32), "NEIGHBOR", label);
        if (GUI.Button(new Rect(233, 426, 150, 42), outline ? "Outline: On (O)" : "Outline: Off (O)"))
            outline = !outline;
        if (GUI.Button(new Rect(405, 426, 150, 42), "Cycle Color (C)"))
            CycleColor();
        if (GUI.Button(new Rect(577, 426, 150, 42), "Hit Slime (Space)"))
            TriggerFlash();
    }
}


