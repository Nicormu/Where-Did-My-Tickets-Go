using UnityEngine;

[CreateAssetMenu(fileName = "FirebaseConfig", menuName = "Account/Firebase Config")]
public class FirebaseConfig : ScriptableObject
{
    [System.Serializable]
    private struct Json
    {
        public string apiKey;
        public string authDomain;
        public string projectId;
        public string appId;
    }

    [Header("From the Firebase web app settings")]
    [SerializeField] private string apiKey = "";
    [SerializeField] private string authDomain = "";
    [SerializeField] private string projectId = "";
    [SerializeField] private string appId = "";

    public bool IsFilled =>
        !string.IsNullOrWhiteSpace(apiKey) &&
        !string.IsNullOrWhiteSpace(authDomain) &&
        !string.IsNullOrWhiteSpace(projectId) &&
        !string.IsNullOrWhiteSpace(appId);

    public string ToJson()
    {
        return JsonUtility.ToJson(new Json
        {
            apiKey = apiKey.Trim(),
            authDomain = authDomain.Trim(),
            projectId = projectId.Trim(),
            appId = appId.Trim()
        });
    }
}