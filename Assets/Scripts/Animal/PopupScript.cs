using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PopupScript : MonoBehaviour
{
    //[SerializeField] private TextMeshPro titleTMP;
    //[SerializeField] private TextMeshPro happinessTMP;
    //[SerializeField] private TextMeshPro hungerTMP;
    //[SerializeField] private TextMeshPro tiredTMP;
    //[SerializeField] private TextMeshPro matingTMP;
    SoundManager soundManager = SoundManager.Instance;

    [SerializeField] private TextMeshProUGUI titleTMP;
    [SerializeField] private TextMeshProUGUI happinessTMP;
    [SerializeField] private TextMeshProUGUI hungerTMP;
    [SerializeField] private TextMeshProUGUI tiredTMP;
    [SerializeField] private TextMeshProUGUI matingTMP;
    [SerializeField] private TextMeshProUGUI currentState;

    [SerializeField] private Canvas canvas;
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private Transform target;
    [SerializeField]private Button mutateButton;
    [SerializeField] private Button closeButton;

    [SerializeField] private Vector3 offset = new Vector3(100f,150f,0);

    private bool isOnButton = false;
    RectTransform buttonBox;

    MousePositionManager mousePositionManager;

    private void Start()
    {
        offset = new Vector3(100f, 150f, 0);
        mousePositionManager = MousePositionManager.Instance;
        isOnButton = false;
        canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
    }
    public Transform Target 
    { 
        get => target;
        set => target = value;
    }

    public bool IsOnButton 
    { 
        get => isOnButton;
        set => isOnButton = value;
    }

    // Update is called once per frame
    void Update()
    {
        if (canvas == null)
        {
            canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
        }

        if (target == null || rectTransform == null) return;
        rectTransform.position = Camera.main.WorldToScreenPoint(target.position) + offset;

        
        //buttonBox = mutateButton.GetComponent<RectTransform>();

        //Vector2 mousePos = Mouse.current.position.ReadValue();
        //if (UnityEngine.RectTransformUtility.RectangleContainsScreenPoint(buttonBox, mousePos, Camera.main)) 
        //{
        //    Debug.Log(mousePos);
        //    isOnButton = true;
        //}
        //else 
        //{ 
        //    isOnButton = false;
        //}



        //transform.rotation = Camera.main.transform.rotation;

    }

    public void AddAnimalToButton(GameObject obj) 
    {
        AnimalAI animal = obj.GetComponent<AnimalAI>();
        mutateButton.onClick.AddListener(animal.InvokeMutation);
        mutateButton.onClick.AddListener(ButtonClickSound);
        closeButton.onClick.AddListener(animal.IntentionalyDestroyBubble);
        closeButton.onClick.AddListener(ButtonClickSound);
        
    }

    void ButtonClickSound() 
    {
        soundManager.PlaySoundEffectAtVec3(transform.position, soundManager.GetAudioClipFromIndex(AudioType.uiPopupButtonClikc), 0, 100, 0.1f);
    }

    public void SetPopupValues(AnimalGUIInfo info, string state) 
    {
        titleTMP.text += "Buffalo";
        happinessTMP.text += info.Happiness.ToString() + "/100";
        hungerTMP.text += info.Hunger.ToString() + "/100";
        tiredTMP.text += info.Tired.ToString() + "/100";
        matingTMP.text += info.MatingSeason.ToString() + "/100";
        currentState.text += state;
    }
}
