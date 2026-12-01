using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SeedEntryUI : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text amountText;

    public void Setup(
        InventorySlot slot)
    {
        icon.sprite = slot.seed.Icon;

        amountText.text =
            "x" + slot.count;

        if (slot.mutation == null)
        {
            nameText.text =
                "Normal " + slot.seed.SeedName;

            icon.color = Color.white;
        }
        else
        {
            nameText.text =
                slot.mutation.MutationName
                + " "
                + slot.seed.SeedName;

            icon.color =
                slot.mutation.Color;
        }
    }
}
