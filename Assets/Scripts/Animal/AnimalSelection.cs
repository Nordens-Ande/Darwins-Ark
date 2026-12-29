using NUnit.Framework;
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using Unity.VisualScripting;

//public class AnimalSelection : MonoBehaviour
public class AnimalSelection : MonoBehaviour
{
    [SerializeField] private InputActionAsset inputActions;
    private string actionMapPath = "Selecting";
    private InputAction rightclick;

    public event Action<PopupScript> OnSelectionClick;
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
        WhatWasHitUI(GetUIHits());
        ShotRayFromCamera();
    }

    private void Update()
    {
        ShotConstantRay();
    }

    void ShotConstantRay() 
    {
        Vector2 mousePos = Mouse.current.position.ReadValue();

        if (Physics.Raycast(Camera.main.ScreenPointToRay(mousePos), out RaycastHit hit))
        {
            WhatWasHitConstantCheck(hit);
        }
    }

    void WhatWasHitConstantCheck(RaycastHit hit) 
    { 
        AnimalAI animal = hit.transform.GetComponent<AnimalAI>();
        if (animal != null) 
        {
            animal.StateIcon.ThisIcon.SetActive(true);
            animal.StateIcon.ActivateIcon = true; 
            animal.StateIcon.ResetIconTimer();
        }
    }

    private void ShotRayFromCamera() 
    {
        Vector2 mousePos = Mouse.current.position.ReadValue();

        if(Physics.Raycast(Camera.main.ScreenPointToRay(mousePos), out RaycastHit hit)) 
        {
            WhatWasHit(hit);
        }
    }

    private GameObject GetUIHits() 
    { 
        if(EventSystem.current == null) 
        {
            Debug.Log("Eventsystem null");
            return null;
        }
        PointerEventData data = new PointerEventData(EventSystem.current)
        {
            position = Mouse.current.position.ReadValue()
            
        };
        List<RaycastResult> hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, hits);
        if (hits.Count > 0) 
        {
            foreach (RaycastResult hit in hits) 
            {
                if (hit.gameObject.GetComponentInChildren<PopupScript>() != null) 
                {
                    return hit.gameObject;
                }
            }
            return hits[0].gameObject;
        }
        return null;
    }

    private void WhatWasHitUI(GameObject obj) 
    {
        if (obj == null)
        {
            OnSelectionClick?.Invoke(null);
            return;
        }
        PopupScript popup = obj.transform.GetComponentInParent<PopupScript>();
        if (popup != null)
        {
            OnSelectionClick?.Invoke(popup);
        }
        else if(popup == null) 
        {
            OnSelectionClick?.Invoke(null);
        }

    }

    private void WhatWasHit(RaycastHit hit) 
    {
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
        else if (isBird != null)
        {
            isBird.BirdTakeDMG(1);
        }
    }
}
