using Assets.Scripts.Environment;
using UnityEngine;

public class AnimalChild : MonoBehaviour
{
    [SerializeField]private float growthTimerMax = 150;
    private float currentTime = 0;
    private TileManager tileManager;
    private GameObject parent;
    private float childWalkSpeed;
    private Vector3 tempPosition;
    private bool resetJump;
    private float mutationOffset = 1;

    private AnimalAI parent1;
    private AnimalAI parent2;
    private Texture2D eventualTexture = null;

    private MutationManager mutationManager;

    public GameObject Parent 
    { 
        get => parent;
        set => parent = value;
    } 
    public float ChildWalkSpeed 
    { 
        get => childWalkSpeed;
        set => childWalkSpeed = value;
    }

    public AnimalAI Parent1 
    { 
        get => parent1;
        set => parent1 = value;
    }
    public AnimalAI Parent2 
    {
        get => parent2;
        set => parent2 = value;
    }

    private void Start()
    {
        mutationManager = MutationManager.Instance;

        if (transform.GetComponent<AnimalAI>() != null) 
        {
            transform.GetComponent<AnimalAI>().enabled = false; 
        }
        if (transform.GetComponentsInChildren<AnimalIcon>() != null)
        { 
            transform.GetComponentInChildren<AnimalIcon>().enabled = false;
            transform.GetComponentInChildren<AnimalIcon>().ThisIcon.SetActive(false);
        }
        if (transform.GetComponentsInChildren<SpriteRenderer>() != null)
        {
            transform.GetComponentInChildren<SpriteRenderer>().enabled = false;
        }
        tileManager = TileManager.Instance;
        tempPosition = parent.transform.position;
        resetJump = true;

        GiveParentColor();
    }

    void GiveParentColor() 
    {
        if (parent1 != null && parent2 != null) 
        {
            if (parent1.IsMutated || parent2.IsMutated) 
            {
                Renderer parent1Renderer = parent1.GetComponent<Renderer>();
                Renderer parent2Renderer = parent2.GetComponent<Renderer>();

                if (parent1Renderer == null && parent2Renderer == null)
                {
                    return;
                }
                if (parent1.IsMutated && parent2.IsMutated)
                {
                    mutationManager.OffspringMutation(parent1.Skin, parent2.Skin, this.gameObject);
                }
                else if(parent1.IsMutated && !parent2.IsMutated) 
                {
                    mutationManager.OffspringMutation(parent1.Skin, mutationManager.OffspingCreateSingleTexture(parent2Renderer.material.color), this.gameObject);
                    //wfc.DebugWFC(fathertex, mothermat);
                }
                else if(!parent1.IsMutated && parent2.IsMutated) 
                {
                    mutationManager.OffspringMutation(mutationManager.OffspingCreateSingleTexture(parent1Renderer.material.color), parent2.Skin, this.gameObject);

                    //wfc.DebugWFC(fathermat, mothertex)
                }
            } 
        }
    }
    // Update is called once per frame
    void Update()
    {
        hasParentDied();
        currentTime += Time.deltaTime;
        StateDecider();
    }

    void StateDecider() 
    {
        if (Physics.Raycast(transform.position, transform.up, out RaycastHit hit, 1)) //Trampled
        { 
            AnimalAI animal = hit.transform.GetComponent<AnimalAI>();
            if (animal != null) 
            {
                transform.localScale = new Vector3(transform.localScale.x, 0.01f, transform.localScale.z);
            }
        }
        else if (currentTime > growthTimerMax) //Grew up
        {
            GrowUp();
            return;
        }
        else if (CheckDistanceToParent()) //Far away from parent
        {
            FollowParent(parent.transform.position);
        }
        else if (tempPosition == parent.transform.position) //Parent stands still
        {
            FoolAround();
        }
        else
        {

        }
        tempPosition = parent.transform.position;
        ResetSize();
    }

    private void ResetSize()
    {
        transform.localScale = parent.transform.localScale * 0.3f;
    }

    void ResetJumpTimer() 
    {
        currentTime -= Time.deltaTime;
        if(currentTime < 0) 
        {
            currentTime = 4;
        }
    }
    void GrowUp() 
    { 
        AnimalAI childAI = transform.GetComponent<AnimalAI>();
        MixParentStats(childAI, parent1, parent2);
        childAI.GrewUpOnIsland = true;
        childAI.GrewUpPosition = transform.position;
        childAI.LocalGrewUpPosition = transform.localPosition;
        childAI.MatingSeason = 0;
        transform.localScale *= 3;
        childAI.ElementType = parent1.ElementType;
        childAI.enabled = true;
        AnimalManager.Instance.Animals.Add(childAI);
        transform.GetComponentInChildren<AnimalIcon>().enabled = true;
        transform.GetComponentInChildren<AnimalIcon>().ThisIcon.SetActive(false);
        transform.GetComponentInChildren<SpriteRenderer>().enabled = false;
        

        Destroy(this);
    }

    //Simulate mutations from the parents with offset for randomazation
    void MixParentStats(AnimalAI temp, AnimalAI father, AnimalAI mother) 
    { 
        temp.DMG = father.DMG + (father.DMG - mother.DMG + Random.Range(-mutationOffset, mutationOffset)) / 2;
        temp.HungerDeteration = father.HungerDeteration + (father.HungerDeteration - mother.HungerDeteration + Random.Range(-mutationOffset, mutationOffset)) / 2;
        temp.MutationRatefloat = father.MutationRatefloat + (father.MutationRatefloat - mother.MutationRatefloat + Random.Range(-mutationOffset, mutationOffset)) / 2;
        temp.WalkSpeed = father.WalkSpeed + (father.WalkSpeed - mother.WalkSpeed + Random.Range(-mutationOffset, mutationOffset)) / 2;
        temp.RunSpeed = father.WalkSpeed + (father.WalkSpeed - mother.WalkSpeed + Random.Range(-mutationOffset, mutationOffset)) / 2;
    }

    bool CheckDistanceToParent() 
    {
        float distance = Vector3.Distance(transform.position, parent.transform.position);
        if(distance > 2) 
        {
            return true;
        }
        else return false;
            
    }

    void FollowParent(Vector3 point) 
    {
        transform.LookAt(new Vector3(point.x, transform.position.y, point.z));
        //Makes sure the animal stays at the tileheight its on
        Vector2 currentPostion = new Vector2((int)transform.position.x, (int)transform.position.z);
        Tile currentTile = tileManager.GetTile(currentPostion);
        Vector3 newPoint = new Vector3(point.x, currentTile.GetHeight() + transform.localScale.y / 2, point.z);
        transform.position = Vector3.MoveTowards(transform.position, newPoint, childWalkSpeed * Time.deltaTime);

        if (transform.position.y < currentTile.GetHeight() + transform.localScale.y / 2)
        {
            transform.position += new Vector3(0, 0.5f, 0) * Time.deltaTime;
        }
        else if (transform.position.y > currentTile.GetHeight() + transform.localScale.y / 2)
        {
            transform.position -= new Vector3(0, 0.5f, 0) * Time.deltaTime;
        }
    }

    bool isGrounded() 
    { 
        if(tileManager.GetTile(transform.position).GetHeight() <= transform.position.y) 
        {
            return true;
        }
        else 
        {
            return false;
        }
    }

    void hasParentDied() 
    { 
        if(parent == null) 
        { 
            Destroy(gameObject);
        }
    }

    void FoolAround() 
    {
        transform.position += transform.forward * childWalkSpeed * 0.2f * Time.deltaTime;
        //transform.position += transform.right * childWalkSpeed * 0.25f * Time.deltaTime;
        Quaternion rotation = Quaternion.LookRotation(transform.forward + transform.right * 0.5f);
        transform.rotation = Quaternion.Slerp(transform.rotation, rotation, Time.deltaTime * 1);

        if (isGrounded()) 
        {
            resetJump = true;
        }
        if (transform.position.y < tileManager.GetTile(transform.position).GetHeight() + 0.1 && resetJump)
        {
            transform.position += new Vector3(0, 0.5f, 0) * Time.deltaTime;
        }
        else if (transform.position.y > tileManager.GetTile(transform.position).GetHeight()) 
        {
            resetJump = false;
        }
    }
    void GetTrampled() 
    { 
        
    }
}
