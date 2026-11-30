using UnityEngine;
using TMPro;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    public static bool IsModalOpen =>
        Instance != null &&
        (IsOpen(Instance.shoppingPanel) || IsOpen(Instance.upgradePanel) || IsOpen(Instance.inventoryPanel) ||
         IsOpen(Instance.closingSummaryPanel) || IsOpen(Instance.gameOverPanel));

    static bool IsOpen(GameObject panel) => panel != null && panel.activeSelf;

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; }

    public GameObject shoppingPanel, upgradePanel, inventoryPanel, closingSummaryPanel, tutorialBanner;
    public GameObject inGameUI; // parent object holding the Shop/Inventory/Upgrade HUD buttons
    public GameObject gameOverPanel; // Update: the "Store Closed" screen

    public bool PlayerReadyForNextDay; // DayManager waits on this

    void Start()
    {
        shoppingPanel.SetActive(false);
        upgradePanel.SetActive(false);
        inventoryPanel.SetActive(false);
        closingSummaryPanel.SetActive(false);
        gameOverPanel.SetActive(false);
        inGameUI.SetActive(true); // HUD buttons visible by default, panels are not
    }

    void HideAll()
    {
        // Only animate panels that are actually open. UISlide keeps them active until the
        // slide-out finishes, then deactivates them.
        if (shoppingPanel.activeSelf) UISlide.Out(shoppingPanel);
        if (upgradePanel.activeSelf) UISlide.Out(upgradePanel);
        if (inventoryPanel.activeSelf) UISlide.Out(inventoryPanel);
        if (closingSummaryPanel.activeSelf) UISlide.Out(closingSummaryPanel);
    }

    public void ShowShopping()
    {
        HideAll();
        inGameUI.SetActive(false);
        shoppingPanel.GetComponent<ShoppingUI>().OpenPanel(); // build rows before the slide starts
        UISlide.In(shoppingPanel);
    }

    public void ShowUpgrades()
    {
        HideAll();
        inGameUI.SetActive(false);
        upgradePanel.GetComponent<UpgradeUI>().OpenPanel();
        UISlide.In(upgradePanel);
    }

    public void ShowInventory()
    {
        HideAll();
        inGameUI.SetActive(false);
        inventoryPanel.GetComponent<InventoryUI>().OpenPanel();
        UISlide.In(inventoryPanel);
    }

    public void ShowClosingSummary(StoreState store, DayResults results)
    {
        HideAll();
        inGameUI.SetActive(false);
        closingSummaryPanel.GetComponent<ClosingSummaryUI>().Populate(store, results);
        UISlide.In(closingSummaryPanel);
    }

    // Update: no HideAll() call needed here - HandleHourTick already returns immediately
    // after calling this, so no other panel could still be open at this point anyway.
    public void ShowGameOver()
    {
        inGameUI.SetActive(false);
        UISlide.In(gameOverPanel);
    }

    public void CloseCurrentPanel()
    {
        HideAll();
        inGameUI.SetActive(true); // bring the HUD buttons back once a panel is dismissed
    }

    public void ShowTutorialMessage(string message)
    {
        tutorialBanner.GetComponentInChildren<TMP_Text>().text = message;
        UISlide.In(tutorialBanner);
    }

    public void HideTutorialMessage() => UISlide.Out(tutorialBanner);
}