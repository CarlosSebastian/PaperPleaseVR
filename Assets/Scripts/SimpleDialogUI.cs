using UnityEngine;
using TMPro;
using System.Collections;

public class SimpleDialogUI : MonoBehaviour
{
    public TextMeshProUGUI textElement;
    public CanvasGroup canvasGroup;
    public float fadeDuration = 0.5f;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip dialogueSound;

    void Start()
    {
        if (canvasGroup != null) canvasGroup.alpha = 0f;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
    }

    public Coroutine ShowDialog(string message, float duration = 3f)
    {
        StopAllCoroutines();
        if (audioSource != null && audioSource.clip == dialogueSound)
        {
            audioSource.Stop();
            audioSource.loop = false;
        }
        return StartCoroutine(DialogSequence(message, duration));
    }

    private IEnumerator DialogSequence(string message, float duration)
    {
        if (canvasGroup != null) canvasGroup.alpha = 1f;
        if (textElement != null) textElement.text = "";
        
        // Start looping dialogue sound
        if (dialogueSound != null && audioSource != null)
        {
            audioSource.clip = dialogueSound;
            audioSource.loop = true;
            audioSource.Play();
        }
        
        // Typewriter effect
        for (int i = 0; i <= message.Length; i++)
        {
            if (textElement != null)
            {
                textElement.text = message.Substring(0, i);
                textElement.ForceMeshUpdate();
                
                if (textElement.textInfo.lineCount > 2)
                {
                    int linesToScroll = textElement.textInfo.lineCount - 2;
                    float lh = textElement.textInfo.lineInfo[0].lineHeight;
                    if (lh == 0) lh = textElement.fontSize * 1.2f;
                    textElement.rectTransform.anchoredPosition = new Vector2(0, linesToScroll * lh);
                }
                else
                {
                    textElement.rectTransform.anchoredPosition = Vector2.zero;
                }
            }
            yield return new WaitForSeconds(0.02f);
        }

        // Stop dialogue sound
        if (audioSource != null && audioSource.clip == dialogueSound)
        {
            audioSource.Stop();
            audioSource.loop = false;
        }

        yield return new WaitForSeconds(duration);
        yield return Fade(1f, 0f);
        if (textElement != null) textElement.rectTransform.anchoredPosition = Vector2.zero;
    }

    void OnDisable()
    {
        if (audioSource != null && audioSource.clip == dialogueSound)
        {
            audioSource.Stop();
            audioSource.loop = false;
        }
    }

    private IEnumerator Fade(float start, float end)
    {
        if (canvasGroup == null) yield break;
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(start, end, elapsed / fadeDuration);
            yield return null;
        }
        canvasGroup.alpha = end;
    }
}
