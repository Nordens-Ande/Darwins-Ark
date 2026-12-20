using Assets.Enums.GameTransitions;
using Assets.Scripts.Environment;
using Assets.Scripts.Events.Data;
using Assets.Scripts.Managers;
using System.Net;
using UnityEngine;

public class UIStateManager : SingletonManager<UIStateManager>
{
    private UIMessageManager uiMessageManager;
    private GameManager gameManager;
    private CurrencyManager currencyManager;
    private WindDeityManager windDeityManager;
    private RainDeityManager rainDeityManager;
    private LightningDeityManager lightningDeityManager;

    [SerializeField] private GameObject normalUI;
    [SerializeField] private GameObject terraformButton;
    [SerializeField] private GameObject bossButton;
    [SerializeField] private GameObject terraformUI;
    [SerializeField] private GameObject deityUI;
    [SerializeField] private TileSelectionManager tileSelectionManager;

    private bool isTerraforming = false;

    private void Start()
    {
        uiMessageManager = UIMessageManager.Instance;
        gameManager = GameManager.Instance;
        currencyManager = CurrencyManager.Instance;
        windDeityManager = WindDeityManager.Instance;
        rainDeityManager = RainDeityManager.Instance;
        lightningDeityManager = LightningDeityManager.Instance;

        normalUI.SetActive(true);
        terraformUI.SetActive(false);
        deityUI.SetActive(false);

        gameManager.OnGameModeChanged += HandleModeChanged;
    }

    public void SetTerraformButton(bool value)
    {
        terraformButton.SetActive(value);
    }

    public void SetBossButton(bool value)
    {
        bossButton.SetActive(value);
    }

    private void HandleModeChanged(GameModeChangedData data)
    {
        if(data.NewValue == GameMode.Game)
        {
            normalUI.SetActive(true);
            terraformUI.SetActive(false);
            deityUI.SetActive(false);
            SetTerraformButton(true);
            SetBossButton(true);
            //disable other ui
        }
        if(data.NewValue == GameMode.Boss)
        {
            normalUI.SetActive(true);
            terraformUI.SetActive(false);
            deityUI.SetActive(false);
            SetTerraformButton(false);
            SetBossButton(false);
        }
    }

    public void EnterTerraformMode()
    {
        isTerraforming = true;

        normalUI.SetActive(false);
        terraformUI.SetActive(true);
        deityUI.SetActive(false);

        Debug.Log("Entered Terraform Mode");

        //TileManager.Instance.SetChunkGridVisible(true);
        //TileManager.Instance.SetTileGridVisible(true);

        //tileSelectionManager.SetMiddleTile();
        //tileSelectionManager.SetGridVisible(true);

        gameManager.ChangeMode(gameObject, GameMode.Terraform);
    }

    public void ExitTerraformMode()
    {
        isTerraforming = false;

        // TileSelectionManager-------------------
        //tileSelectionManager.ClearSelection();

        //normalUI.SetActive(true);      // now handled by HandleModeChanged() above
        //terraformUI.SetActive(false);

        //TileManager.Instance.SetChunkGridVisible(false);
        //TileManager.Instance.SetTileGridVisible(false);

        //tileSelectionManager.ClearEverything();
        //tileSelectionManager.SetGridVisible(false);

        gameManager.ChangeMode(gameObject, GameMode.Game);

        Debug.Log("Exited Terraform Mode");
    }

    public void EnterWindMode()
    {
        if (currencyManager != null)
        {
            if (currencyManager.DeityPoints < windDeityManager.BaseCost)
            {
                uiMessageManager.ShowMessage("Cannot create Wind. Not enough Deity Points");
                return;
            }
        }
            
        //set to wind ui
        normalUI.SetActive(false);
        deityUI.SetActive(true);
        gameManager.ChangeMode(gameObject, GameMode.Wind);
    }

    public void EnterLightningMode()
    {
        if (currencyManager != null)
        {
            if (currencyManager.DeityPoints < lightningDeityManager.BaseCost)
            {
                uiMessageManager.ShowMessage("Cannot create Lightning. Not enough Deity Points");
                return;
            }
        }
            
        //set to Lightning ui
        normalUI.SetActive(false);
        deityUI.SetActive(true);
        gameManager.ChangeMode(gameObject, GameMode.Lightning);
    }

    public void EnterRainMode()
    {
        if(currencyManager != null)
        {
            if (currencyManager.DeityPoints < rainDeityManager.BaseCost)
            {
                uiMessageManager.ShowMessage("Cannot create Rain. Not enough Deity Points");
                return;
            }
        }
        
        //set to rain ui
        normalUI.SetActive(false);
        deityUI.SetActive(true);
        gameManager.ChangeMode(gameObject, GameMode.Rain);
    }

    public void ExitDeityMode()
    { 
        gameManager.ChangeMode(gameObject, gameManager.PreviousMode);
    }

    public bool IsTerraforming()
    {
        return isTerraforming;
    }
}
