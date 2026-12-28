using UnityEngine;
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

    void Start()
    {
        Icon = new GameObject("IconHolder");//Instantiate(new GameObject("IconHolder"));
        SpriteRenderer spriteRenderer = Icon.AddComponent<SpriteRenderer>();
    }


    void CreateIconHolder() 
    {
        //Icon.transform.SetParent(this.transform, false);



        Icon.transform.SetParent(transform.parent, false);
        Icon.transform.localPosition = offset;
        Icon.transform.localScale = scale;
        SpriteRenderer renderer = Icon.GetComponent<SpriteRenderer>();
        //if (renderer == null) 
        //{
        //    SpriteRenderer spriteRenderer = Icon.AddComponent<SpriteRenderer>();
        //    //spriteRenderer.sprite = happy;
        //}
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
    // Update is called once per frame
    void Update()
    {
        //if (!created && canStart) 
        //{
        //    offset = new Vector3(0, 1, 0);
        //    scale = new Vector3(1, 1, 1);
        //    CreateIconHolder();
        //    created = true;
        //}
        //if (Icon != null && canStart && created)
        //{ 
        //    Icon.transform.rotation = Camera.main.transform.rotation;
        //}
    }
    private void LateUpdate()
    {
        if (!created && canStart)
        {
            offset = new Vector3(0, 1, 0);
            scale = new Vector3(1, 1, 1);
            CreateIconHolder();
            created = true;
        }
        if (Icon != null && canStart && created)
        {
            Icon.transform.rotation = Camera.main.transform.rotation;
        }
    }
}
