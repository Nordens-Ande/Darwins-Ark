using System.Collections;
using TMPro;
using UnityEngine;

public class UIMessageManager : SingletonManager<UIMessageManager>
{
    [SerializeField]
    private TMP_Text warningMessage;

    private Coroutine messageCoroutine;

    private void Start()
    {
        if (warningMessage != null)
        {
            warningMessage.gameObject.SetActive(false);
        }
    }

    public void ShowMessage(string message, float duration = 3f)
    {
        if (messageCoroutine != null)
        {
            StopCoroutine(messageCoroutine);
        }

        warningMessage.text = message;
        messageCoroutine = StartCoroutine(ShowMessageRoutine(duration));
    }

    private IEnumerator ShowMessageRoutine(float duration)
    {
        warningMessage.gameObject.SetActive(true);

        yield return new WaitForSeconds(duration);

        warningMessage.gameObject.SetActive(false);
        messageCoroutine = null;
    }
}
