using UnityEngine;
using TMPro;

public class CurrencyUI : MonoBehaviour
{
    private CurrencyManager currencyManager;

    [SerializeField] private TMP_Text deityText;
    [SerializeField] private TMP_Text dnaText;

    private void Start()
    {
        currencyManager = CurrencyManager.Instance;
    }

    private void Update()
    {
        if (currencyManager == null)
            return;

        deityText.text = "Deity points: " + currencyManager.DeityPoints;
        dnaText.text = "DNA points: " + currencyManager.DnaPoints;
    }
}
