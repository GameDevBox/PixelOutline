using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFeedback : MonoBehaviour
{
    static readonly int OutlineId = Shader.PropertyToID("_Outline");
    static readonly int FlashId   = Shader.PropertyToID("_Flash");

    [SerializeField] float flashDuration = 0.1f;

    SpriteRenderer sr;
    MaterialPropertyBlock block;
    Coroutine flashRoutine;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        block = new MaterialPropertyBlock();
        SetOutline(false);
    }

    public void SetOutline(bool active)
    {
        sr.GetPropertyBlock(block);
        block.SetFloat(OutlineId, active ? 1f : 0f);
        sr.SetPropertyBlock(block);
    }

    public void TriggerHitFlash()
    {
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashCoroutine());
    }

    IEnumerator FlashCoroutine()
    {
        SetFlash(1f);
        yield return new WaitForSeconds(flashDuration);
        SetFlash(0f);
        flashRoutine = null;
    }

    void SetFlash(float value)
    {
        sr.GetPropertyBlock(block);
        block.SetFloat(FlashId, value);
        sr.SetPropertyBlock(block);
    }
}
