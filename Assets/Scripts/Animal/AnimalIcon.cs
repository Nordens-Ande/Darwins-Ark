using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum AnimalIconType 
{ 
    happy, 
    hungry,
    mating,
    angry,
    sleeping,
    leaving
}

public class AnimalIcon : MonoBehaviour
{
    [SerializeField] Sprite happy;
    [SerializeField] Sprite hungry;
    [SerializeField] Sprite mating;
    [SerializeField] Sprite angry;
    [SerializeField] Sprite sleeping;
    [SerializeField] Sprite leaving;
    private Vector3 offset;
    private Vector3 scale;
    private GameObject Icon;

    private bool canStart = false;
    private bool created = false;

    //Iterativly popup
    private float currentTimer = 0;
    private float maxTime = 10;
    private bool activeIcon = false;


    public bool CanStart 
    { 
        get => canStart;
        set => canStart = value;
    }

    public GameObject ThisIcon 
    { 
        get => Icon;
        set => Icon = value;
    }

    public bool ActivateIcon 
    { 
        get => activeIcon;
        set => activeIcon = value;
    }

    void Start()
    {
        Icon = new GameObject("IconHolder");//Instantiate(new GameObject("IconHolder"));
        SpriteRenderer spriteRenderer = Icon.AddComponent<SpriteRenderer>();
    }


    void CreateIconHolder() 
    {
        Icon.transform.SetParent(transform.parent, false);
        Icon.transform.localPosition = offset;
        Icon.transform.localScale = scale;
        SpriteRenderer renderer = Icon.GetComponent<SpriteRenderer>();
    }

    public void SetAnimalIcon(AnimalIconType type) 
    {
        SpriteRenderer renderer = Icon.GetComponent<SpriteRenderer>();
        if (type == AnimalIconType.happy) 
        { 
            renderer.sprite = happy;
        }
        else if(type == AnimalIconType.hungry) 
        { 
            renderer.sprite = hungry;
        }
        else if (type == AnimalIconType.mating)
        {
            renderer.sprite = mating;
        }
        else if (type == AnimalIconType.angry)
        {
            renderer.sprite = angry;
        }
        else if (type == AnimalIconType.sleeping)
        {
            renderer.sprite = sleeping;
        }
        else if (type == AnimalIconType.leaving)
        {
            renderer.sprite = leaving;
        }
        else 
        {
            renderer.sprite = happy;
        }
    }
    private void LateUpdate()
    {
        if (!created && canStart)
        {
            offset = new Vector3(0, 1.3f, 0);
            scale = new Vector3(0.7f, 0.7f, 0.7f);
            CreateIconHolder();
            created = true;
        }
        if (Icon != null && canStart && created && activeIcon)
        {
            Icon.transform.rotation = Camera.main.transform.rotation;
        }
        if (Icon != null)
        {
            PopupAtMoodChange();
        }
    }

    void IterativlyPopup() 
    {
        currentTimer += Time.deltaTime;
        if(currentTimer > maxTime) 
        { 
            currentTimer = 0;
            isPopupActive();
        }
    }

    void isPopupActive()
    {
        if (Icon.activeSelf)
        {
            activeIcon = false;
            Icon.SetActive(false);
        }
        else
        {
            activeIcon = true;
            Icon.SetActive(true);
        }
    }

    public void PopupAtMoodChange() 
    {
        if (activeIcon)
        {
            currentTimer += Time.deltaTime;
            if (currentTimer > maxTime)
            {
                currentTimer = 0;
                DeactivatePopup();
            }
        }
    }

    public void SetIconAsActive() 
    {
        currentTimer = 0;
        activeIcon = true;
        Icon.SetActive(true);
    }

    public void ResetIconTimer() 
    {
        currentTimer = 0;
    }

    void DeactivatePopup() 
    {
        activeIcon = false;
        Icon.SetActive(false);
    }
}
