using System.Collections;
using TMPro;
using UnityEngine;

public class UIMessageManager : MonoBehaviour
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

    public void ShowMessage(float duration = 3f)
    {
        if (messageCoroutine != null)
        {
            StopCoroutine(messageCoroutine);
        }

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
