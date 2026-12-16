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

        if (!slot.seed.IsMutated || slot.seed.Mutations == null || slot.seed.Mutations.Count == 0)
        {
            nameText.text =
                "Normal " + slot.seed.SeedName;

            icon.color = Color.white;

            return;
        }
        SO_PlantMutations mutations = slot.seed.Mutations[0];

        nameText.text = mutations.MutationName + " " + slot.seed.SeedName;

        icon.color = mutations.Color;
    }

}
