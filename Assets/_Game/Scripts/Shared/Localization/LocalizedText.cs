using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private TMP_Text targetText;

    [Header("Text")]
    [SerializeField] private string key = "";

    private void OnValidate()
    {
        if (targetText == null) targetText = GetComponent<TMP_Text>();
    }

    private void Awake()
    {
        if (targetText == null) targetText = GetComponent<TMP_Text>();
    }

    private void Start()
    {
        Localization.LanguageChanged += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        Localization.LanguageChanged -= Refresh;
    }

    private void Refresh()
    {
        if (targetText == null || string.IsNullOrEmpty(key)) return;
        targetText.text = Localization.Get(key);
    }
}