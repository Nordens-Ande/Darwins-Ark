using UnityEngine;
using UnityEngine.UI;


/// <summary>
/// this script is on the info bubble that shows up when a happening starts
/// it keeps track of if the player has pressed the close button
/// HappeningManager is the one that removes the bubble
/// </summary>


public class HappeningInfoPopup : MonoBehaviour
{
    [SerializeField] private Button closeButton;

    private bool isClosed = false;

    public bool IsClosed
    {
        get { return isClosed; }
    }

    private void Start()
    {
        if (closeButton == null)
        {
            Debug.LogWarning("HappeningInfoPopup: no close button is assigned");
            return;
        }

        closeButton.onClick.AddListener(Close);
    }

    private void Close()
    {
        isClosed = true;
        PlayClickSound();
    }

    // same sound as the buttons on the animal popup
    private void PlayClickSound()
    {
        SoundManager soundManager = SoundManager.Instance;
        if (soundManager == null)
        {
            return;
        }

        AudioClip clickSound = soundManager.GetAudioClipFromIndex(AudioType.uiPopupButtonClikc);
        if (clickSound != null)
        {
            soundManager.PlaySoundEffectAtVec3(transform.position, clickSound, 0, 100, 0.1f);
        }
    }
}
