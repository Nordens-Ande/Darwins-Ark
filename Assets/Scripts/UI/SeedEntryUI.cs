using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SeedEntryUI : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text amountText;

    public void Setup(
        InventorySlot slot)
    {
        // Hide text by default
        nameText.gameObject.SetActive(false);

        icon.sprite = slot.seed.Icon;

        amountText.text =
            "x" + slot.count;

        if (!slot.seed.IsMutated || slot.seed.Mutations == null || slot.seed.Mutations.Count == 0)
        {
            nameText.text =
                "Normal " + slot.seed.SeedName;

            icon.color = Color.white;

            return;
        }
        else
        {
            SO_PlantMutations mutation = slot.seed.Mutations[0];
            ////_-----------------------------
            //Debug.Log("Seed: " + slot.seed.SeedName +
            //" | IsMutated: " + slot.seed.IsMutated +
            //" | Mutation: " + mutation.MutationName);
            ////----------------------------------
            nameText.text = mutation.MutationName + " " + slot.seed.SeedName;

            icon.color = mutation.Color;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        nameText.gameObject.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        nameText.gameObject.SetActive(false);
    }
}
