using UnityEngine;
using TMPro;
using System.Collections;

public class TextFader : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI targetText;
    [SerializeField] private string[] localizationKeys;
    
    [Header("Timings")]
    [SerializeField] private float typingSpeed = 0.05f;
    [SerializeField] private float displayTime = 2f;
    [SerializeField] private float fadeOutTime = 1f;

    [Header("Audio")]
    [SerializeField] private AudioSource typingAudioSource;

    private void Awake()
    {
        if (targetText == null) targetText = GetComponent<TextMeshProUGUI>();
    }

    private void Start()
    {
        if (localizationKeys != null && localizationKeys.Length > 0 && targetText != null)
        {
            StartCoroutine(ShowTextsRoutine());
        }
    }

    private IEnumerator ShowTextsRoutine()
    {
        for (int i = 0; i < localizationKeys.Length; i++)
        {
            string fullText = Localization.Get(localizationKeys[i]);
            targetText.text = "";
            
            Color color = targetText.color;
            color.a = 1f;
            targetText.color = color;

            foreach (char letter in fullText.ToCharArray())
            {
                targetText.text += letter;

                if (letter != ' ' && typingAudioSource != null)
                {
                    typingAudioSource.PlayOneShot(typingAudioSource.clip);
                }

                yield return new WaitForSeconds(typingSpeed);
            }

            if (i == localizationKeys.Length - 1)
            {
                yield break; 
            }

            yield return new WaitForSeconds(displayTime);

            yield return StartCoroutine(FadeText(1f, 0f, fadeOutTime));
        }
    }

    private IEnumerator FadeText(float startAlpha, float endAlpha, float duration)
    {
        float timer = 0f;
        Color color = targetText.color;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            color.a = Mathf.Lerp(startAlpha, endAlpha, timer / duration);
            targetText.color = color;
            yield return null;
        }

        color.a = endAlpha;
        targetText.color = color;
    }
}