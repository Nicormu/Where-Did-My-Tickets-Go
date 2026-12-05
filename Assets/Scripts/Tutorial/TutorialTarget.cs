using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Goes on any UI element the tutorial can point at. The guide finds it by its id.
public class TutorialTarget : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private RectTransform targetTransform;

    [Header("Identity")]
    [SerializeField] private string id = "";

    [Header("Menu cursor (optional)")]
    [SerializeField] private MenuNavigator navigator;
    [SerializeField] private int menuIndex;

    private static readonly List<TutorialTarget> all = new List<TutorialTarget>();

    private Selectable control;

    public string Id => id;
    public RectTransform Rect => targetTransform;
    public MenuNavigator Navigator => navigator;
    public int MenuIndex => menuIndex;
    public Selectable Control => control;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        all.Clear();
    }

    private void OnValidate()
    {
        menuIndex = Mathf.Max(0, menuIndex);
        if (targetTransform == null) targetTransform = GetComponent<RectTransform>();
    }

    private void Awake()
    {
        if (targetTransform == null) targetTransform = GetComponent<RectTransform>();
        control = GetComponent<Selectable>();
    }

    private void OnEnable()
    {
        all.Add(this);
    }

    private void OnDisable()
    {
        all.Remove(this);
    }

    // Only targets that are active right now can be found.
    public static TutorialTarget Find(string targetId)
    {
        if (string.IsNullOrEmpty(targetId)) return null;

        foreach (TutorialTarget target in all)
        {
            if (target.id == targetId) return target;
        }

        return null;
    }
}