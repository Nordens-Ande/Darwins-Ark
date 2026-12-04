using System;
using UnityEngine;
using UnityEngine.InputSystem;

//public class AnimalSelection : MonoBehaviour
public class AnimalSelection : MonoBehaviour
{
    [SerializeField] private InputActionAsset inputActions;
    private string actionMapPath = "Selecting";
    private InputAction rightclick;

    public event Action OnSelectionClick;
    public static AnimalSelection instance;
    private HappeningManager happeningManager;

    private void Awake() //Changed from awake to start
    {
        if(instance == null) 
        {
            instance = this;
        }
        else 
        {
            Destroy(this);
        }
        if (inputActions != null)
        {
            InputActionMap actionMap = inputActions.FindActionMap(actionMapPath);
            if (actionMap != null)
            {
                rightclick = actionMap.FindAction("Selecting");
                if (rightclick == null)
                {
                    Debug.Log("AnimalSelection: No actions found for rightclick");
                }
            }
            else
            {
                Debug.Log("AnimalSelection: No actionMap");
            }
        }
        else
        {
            Debug.Log("AnimalSelection: No inputactions");
        }
    }
    private void OnEnable()
    {
        if (inputActions != null)
        {
            rightclick.Enable();
            rightclick.performed += Select;

        }
    }
    private void OnDisable()
    {
        if (inputActions != null)
        {
            rightclick.performed -= Select;
            rightclick.Disable();
        }
    }

    private void Start()
    {
        happeningManager = HappeningManager.Instance;
    }

    private void Select(InputAction.CallbackContext context)
    {
        ShotRayFromCamera();
    }

    private void ShotRayFromCamera() 
    {
        Vector2 mousePos = Mouse.current.position.ReadValue();

        if(Physics.Raycast(Camera.main.ScreenPointToRay(mousePos), out RaycastHit hit)) 
        {
            WhatWasHit(hit);
        }
    }

    private void WhatWasHit(RaycastHit hit) 
    {
        OnSelectionClick?.Invoke();

        AnimalAI isAnimal = hit.transform.GetComponent<AnimalAI>();
        Popup_customButton isButton = hit.transform.GetComponent<Popup_customButton>();
        BirdAi isBird = hit.transform.GetComponent<BirdAi>();
        if (isAnimal != null && !happeningManager.IsFoWActive) 
        { 
            isAnimal.InstantiatePopUp();
        }
        else if (isButton != null)
        {
            isButton.Onclick();
        }
        else if(isBird != null) 
        {
            isBird.BirdTakeDMG(1);
        }
    }
}
