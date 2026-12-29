using Assets.Enums.GameTransitions;
using Assets.Scripts.Managers;
using JetBrains.Annotations;
using System;
using UnityEngine;
using UnityEngine.VFX;

public class BirdAi : MonoBehaviour
{
    //Bird values
    private float health;
    private float dmg = 10;
    private float speed = 3;
    private float attackSpeed = 6;

    //Updatelogic and attack targets
    private BirdState currentBirdState;
    private AnimalAI attackAnimal;
    private Plant attackPlant;
    private BirdTarget targetDemographic;
    private bool hasAttacked = false;

    private HappeningManager happeningManager;
    private VFXManager vFXManager;
    private GameManager gameManager;

    //private Vector3 startPos = new Vector3(40, 15, 0);

    //public Vector3 StartPos { get { return startPos; } }

    //Public variables for FSM
    public float Speed => speed;
    public float AttackSpeed => attackSpeed;
    public BirdState CurrentBidState 
    {
        get => currentBirdState;
        set => currentBirdState = value; 
    }
    public AnimalAI AttackAnimal 
    { 
        get => attackAnimal;
        set => attackAnimal = value;
    }

    public Plant AttackPlant 
    {
        get => attackPlant;
        set => attackPlant = value;
    }
    public BirdTarget TargetDemographic 
    {
        get => targetDemographic;
        set => targetDemographic = value;
    }

    public bool HasAttacked 
    {
        get => hasAttacked; 
        set => hasAttacked = value; 
    }

    void Start()
    {
        gameManager = GameManager.Instance;
        happeningManager = HappeningManager.Instance;
        vFXManager = VFXManager.Instance;
        health = 1;
        dmg = 10;
        speed = 3;
        attackSpeed = 6;
        SetRandomTarget();
        RandomizeAnimationStart();
        currentBirdState = new BirdMoveToPos();
        currentBirdState.Enter(this);
    }

    //Starts the animation at a random point so all birds don't flap in sync
    void RandomizeAnimationStart()
    {
        Animator animator = GetComponentInChildren<Animator>();
        if (animator == null)
        {
            return;
        }

        int currentState = 0; // 0 means the state that is already playing
        int layer = 0;
        float startPoint = UnityEngine.Random.value; // 0 is the start of the animation and 1 is the end
        animator.Play(currentState, layer, startPoint);
    }

    void Update()
    {
        if (gameManager.CurrentState == GameState.Playing && gameManager.CurrentMode != GameMode.Terraform)
        {
            currentBirdState.Update(this);
        }
    }

    //When player clicks on the bird this will be called
    public void BirdTakeDMG(float dmg) 
    { 
        health -= dmg;
        if (health < 0) 
        {
            vFXManager.GetSetAndDestroyVFX(VFXenum.happening_birdDmg, transform.position);
            happeningManager.BirdAiList.Remove(this.gameObject);
            Destroy(gameObject);
        }
    }

    //Sets a random target from the beginning 
    //If there is no animal plants are choosen and vice versa
    //If there is no possible entities then the bird is destroyed and the happening should end
    void SetRandomTarget() 
    { 
        PlantManager plant = PlantManager.Instance;
        AnimalManager animal = AnimalManager.Instance;

        if (plant.Plants.Count > 0 && animal.Animals.Count > 0)
        {
            int i = Enum.GetNames(typeof(BirdTarget)).Length;
            int target = UnityEngine.Random.Range(0, i);
            targetDemographic = (BirdTarget)target;
            return;
        }
        else if(plant.Plants.Count > 0) 
        {
            targetDemographic = BirdTarget.plant;
        }
        else if(animal.Animals.Count > 0) 
        { 
            targetDemographic = BirdTarget.animal;
        }
        else 
        {
            Destroy(this.gameObject);
        }
    }

    public Vector3 GetBirdTransformPosition() 
    { 
        return transform.position;
    }
}

//State for the bird ai
public abstract class BirdState 
{ 
    public abstract void Enter(BirdAi ai);
    public abstract void Update(BirdAi ai);
    public abstract void Exit(BirdAi ai);
}

public class BirdMoveToPos : BirdState 
{
    Vector3 destination = new Vector3(0,15,0);
    public override void Enter(BirdAi ai)
    {
        destination = new Vector3(destination.x + UnityEngine.Random.Range(-5f, 5f), destination.y, destination.z + UnityEngine.Random.Range(-5f, 5f));
    }

    public override void Update(BirdAi ai)
    {
        ai.transform.position = Vector3.MoveTowards(ai.transform.position, destination, ai.Speed * Time.deltaTime);
        Exit(ai);
    }

    public override void Exit(BirdAi ai)
    {
        if (Vector3.Distance(ai.transform.position, destination) < 1) 
        {
            ai.CurrentBidState = new BirdIdle();
            ai.CurrentBidState.Enter(ai);
        }
    }
}

//Idle logic
public class BirdIdle : BirdState
{
    private float currentTime;
    private float maxWaitTime;
    public override void Enter(BirdAi ai) 
    {
        currentTime = 0;
        maxWaitTime = 1;
    }

    public override void Update(BirdAi ai) 
    { 
        currentTime += Time.deltaTime;
        if (currentTime > maxWaitTime) 
        {
            Exit(ai);
        }
    }

    public override void Exit(BirdAi ai) 
    {
        AnimalManager animalManager = AnimalManager.Instance;
        PlantManager plantManager = PlantManager.Instance;

        if (ai.HasAttacked) 
        {
            ai.HasAttacked = false;
            ai.CurrentBidState = new BirdMove();
            ai.CurrentBidState.Enter(ai);
            return;
        }

        if (animalManager != null && plantManager != null)
        {
            if(animalManager.Animals.Count == 0 && ai.TargetDemographic == BirdTarget.animal) 
            {
                ai.BirdTakeDMG(2);
                return;
            }
            if(plantManager.Plants.Count == 0 && ai.TargetDemographic == BirdTarget.plant) 
            {
                ai.BirdTakeDMG(2);
                return;
            }

            if (ai.TargetDemographic == BirdTarget.animal)
            {
                foreach (AnimalAI a in animalManager.Animals)
                {
                    if (20 > Vector3.Distance(ai.transform.position, a.transform.position) && !a.IsLeaving)
                    {
                        ai.AttackAnimal = a;
                        ai.CurrentBidState = new BirdAttacking();
                        ai.CurrentBidState.Enter(ai);
                        return;
                    }
                }
                ai.CurrentBidState = new BirdMove();
                ai.CurrentBidState.Enter(ai);
                return;
            }
            else if (ai.TargetDemographic == BirdTarget.plant)
            {
                foreach (Plant p in plantManager.Plants)
                {
                    if (20 > Vector3.Distance(ai.transform.position, p.transform.position))
                    {
                        ai.AttackPlant = p;
                        ai.CurrentBidState = new BirdAttacking();
                        ai.CurrentBidState.Enter(ai);
                        return;
                    }
                }
                ai.CurrentBidState = new BirdMove();
                ai.CurrentBidState.Enter(ai);
                return;
            }
        }
    }
}

//Move logic
public class BirdMove : BirdState
{
    private Vector3 targetPosition;
    private Vector3 orgin = new Vector3(0,15,0);
    public override void Enter(BirdAi ai)
    {
        if (Vector3.Distance(ai.GetBirdTransformPosition(), orgin) < 25)
        {
            targetPosition = new Vector3(UnityEngine.Random.Range(-20, 20), 10, UnityEngine.Random.Range(-20, 20));
        }
        else 
        {
            targetPosition = new Vector3(orgin.x + UnityEngine.Random.Range(-5, 5), orgin.y, orgin.z + UnityEngine.Random.Range(-5, 5));
        }
    }

    public override void Update(BirdAi ai)
    {
        if (targetPosition != null)
        {
            ai.transform.position = Vector3.MoveTowards(ai.transform.position, targetPosition, ai.Speed * Time.deltaTime);
        }
        if (targetPosition == null || Vector3.Distance(ai.transform.position, targetPosition) < 1) 
        {
            Exit(ai);
        }
    }

    public override void Exit(BirdAi ai)
    {
        ai.CurrentBidState = new BirdIdle();
        ai.CurrentBidState.Enter(ai);
    }
}

//Attack logic
public class BirdAttacking : BirdState
{
    private float attackTime = 10;
    private float currentAttackTime = 0;
    private BirdTarget target;
    private AnimalAI targetAnimal;
    private Plant targetPlant;
    public override void Enter(BirdAi ai)
    {
        target = ai.TargetDemographic;
        if (target == BirdTarget.animal && ai.AttackAnimal != null) 
        { 
            targetAnimal = ai.AttackAnimal; 
        }
        if(target == BirdTarget.plant && ai.AttackPlant != null) 
        {
            targetPlant = ai.AttackPlant;
        }
    }

    public override void Update(BirdAi ai)
    {
        currentAttackTime += Time.deltaTime;
        if (target == BirdTarget.animal)
        {
            if (targetAnimal != null)
            {
                ai.transform.position = Vector3.MoveTowards(ai.transform.position, targetAnimal.transform.position, ai.AttackSpeed * Time.deltaTime);
            }
            if (targetAnimal == null || currentAttackTime > attackTime || targetAnimal.Health < 1)
            {
                Exit(ai);
                return;
            }
            if (Vector3.Distance(ai.transform.position, targetAnimal.transform.position) < 1)
            {
                targetAnimal.TakeDMG(10);
                Exit(ai);
                return;
            }
        }
        else if(target == BirdTarget.plant) 
        {
            if (targetPlant != null)
            {
                ai.transform.position = Vector3.MoveTowards(ai.transform.position, targetPlant.transform.position, ai.AttackSpeed * Time.deltaTime);
            }
            if (targetPlant == null || currentAttackTime > attackTime)
            {
                Exit(ai);
                return;
            }
            if (Vector3.Distance(ai.transform.position, targetPlant.transform.position) < 1)
            {
                targetPlant.DamagePlant(10);
                Exit(ai);
                return;
            }
        }
        
    }

    public override void Exit(BirdAi ai)
    {
        ai.HasAttacked = true;
        ai.CurrentBidState = new BirdRetret();
        ai.CurrentBidState.Enter(ai);
    }
}

//After attack fase
public class BirdRetret : BirdState
{
    private Vector3 targetResetPosition;
    public override void Enter(BirdAi ai)
    {
        targetResetPosition = new Vector3(ai.transform.position.x, 15, ai.transform.position.z);
    }

    public override void Update(BirdAi ai)
    {
        ai.transform.position = Vector3.MoveTowards(ai.transform.position, targetResetPosition, ai.Speed * Time.deltaTime);
        if(Vector3.Distance(ai.transform.position, targetResetPosition) < 1) 
        {
            Exit(ai);
        }
    }

    public override void Exit(BirdAi ai)
    {
        ai.CurrentBidState = new BirdIdle();
        ai.CurrentBidState.Enter(ai);
    }
}

//Enums for possible target, right now plants and animals
public enum BirdTarget 
{ 
    animal,
    plant
}