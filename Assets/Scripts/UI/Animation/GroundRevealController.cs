using System.Collections;
using UnityEngine;

public class GroundRevealController : MonoBehaviour
{
    [Header("¹Ù´Ú ·»´õ·¯")]
    [SerializeField] private Renderer[] targetRenderers;

    [Header("¿¬Ãâ ¼³Á¤")]
    [SerializeField] private float startDelay = 0.2f;
    [SerializeField] private float revealDuration = 2.5f;
    [SerializeField] private bool playOnStart = true;

    private static readonly int RevealId =
        Shader.PropertyToID("_Reveal");

    private MaterialPropertyBlock propertyBlock;
    private Coroutine revealRoutine;

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();
    }

    private void Start()
    {
        if (playOnStart)
        {
            PlayReveal();
        }
    }

    [ContextMenu("Play Reveal")]
    public void PlayReveal()
    {
        if (revealRoutine != null)
        {
            StopCoroutine(revealRoutine);
        }

        revealRoutine = StartCoroutine(RevealSequence());
    }

    [ContextMenu("Hide Ground")]
    public void HideGround()
    {
        SetReveal(0f);
    }

    [ContextMenu("Show Ground")]
    public void ShowGround()
    {
        SetReveal(1f);
    }

    private IEnumerator RevealSequence()
    {
        SetReveal(0f);

        yield return new WaitForSeconds(startDelay);

        float elapsed = 0f;

        while (elapsed < revealDuration)
        {
            elapsed += Time.deltaTime;

            float progress =
                Mathf.Clamp01(elapsed / revealDuration);

            float easedProgress =
                Mathf.SmoothStep(0f, 1f, progress);

            SetReveal(easedProgress);

            yield return null;
        }

        SetReveal(1f);
        revealRoutine = null;
    }

    private void SetReveal(float value)
    {
        foreach (Renderer targetRenderer in targetRenderers)
        {
            if (targetRenderer == null)
            {
                continue;
            }

            targetRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat(RevealId, value);
            targetRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}