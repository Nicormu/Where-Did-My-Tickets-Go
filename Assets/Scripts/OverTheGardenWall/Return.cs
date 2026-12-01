//This is a temp script, It will be erased.

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class Return : MonoBehaviour
{
    [Header("Button")]
    [SerializeField] private Button returnButton;

    [Header("Scene")]
    [SerializeField] private string scene;

    private void OnValidate()
    {
        if (returnButton == null) returnButton = GetComponent<Button>();
    }

    private void Awake()
    {
        if (returnButton == null) returnButton = GetComponent<Button>();

        if (returnButton != null)
        {
            returnButton.onClick.AddListener(OnReturnClicked);
        }
    }

    private void OnDestroy()
    {
        if (returnButton != null)
        {
            returnButton.onClick.RemoveListener(OnReturnClicked);
        }
    }

    private void OnReturnClicked()
    {
        SceneManager.LoadScene(scene);
    }
}