using TMPro;
using UnityEngine;

public class PlayerMessage : MonoBehaviour
{
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private float displaySeconds = 2f;

    private float hideTime;

    private void Start()
    {
        if (messageText == null)
        {
            Debug.LogError("PlayerMessage: drag the message text (TextMeshPro) into the Message Text field in the Inspector.");
            return;
        }

        messageText.text = "";
    }

    private void Update()
    {
        if (messageText != null && messageText.text != "" && Time.time >= hideTime)
        {
            messageText.text = "";
        }
    }

    public void Show(string message)
    {
        if (messageText == null)
        {
            Debug.LogWarning("PlayerMessage: " + message);
            return;
        }

        messageText.text = message;
        hideTime = Time.time + displaySeconds;
    }
}
