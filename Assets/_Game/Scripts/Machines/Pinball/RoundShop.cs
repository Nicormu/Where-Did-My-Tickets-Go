using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class RoundShop : MonoBehaviour
{
    [System.Serializable]
    private class OfferSlot
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text nameText1;
        [SerializeField] private TMP_Text nameText2;
        [SerializeField] private TMP_Text descriptionText1;
        [SerializeField] private TMP_Text descriptionText2;
        [SerializeField] private TMP_Text priceText;

        public Button Button => button;
        public TMP_Text NameText1 => nameText1;
        public TMP_Text NameText2 => nameText2;
        public TMP_Text DescriptionText1 => descriptionText1;
        public TMP_Text DescriptionText2 => descriptionText2;
        public TMP_Text PriceText => priceText;

        // Null when the slot is empty or already bought.
        public UpgradeData Upgrade { get; set; }
    }

    [Header("Pieces")]
    [SerializeField] private PinballRun run;
    [SerializeField] private MenuNavigator navigator;
    [SerializeField] private PanelFade panelFade;
    [SerializeField] private GameObject panel;
    [SerializeField] private CountUpText walletCounter;
    [SerializeField] private CountUpText gainCounter;

    [Header("Upgrades")]
    [SerializeField] private UpgradeData[] upgrades;

    [Header("Offers")]
    [SerializeField] private OfferSlot[] offers;

    [Header("Buttons")]
    [SerializeField] private Button rerollButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button exitButton;

    [Header("Texts")]
    [SerializeField] private TMP_Text rerollPriceText;
    [SerializeField] private string soldOutKey = "shop.sold_out";

    [Header("Reroll")]
    [SerializeField] private int rerollBasePrice = 50;
    [SerializeField] private int rerollPriceStep = 50;

    [Header("Audio (optional)")]
    [SerializeField] private AudioClip buyClip;
    [SerializeField] private AudioClip deniedClip;

    [Header("Feedback (optional)")]
    [SerializeField] private NoFundsPulse fundsPulse;

    private UnityAction[] offerActions;
    private int rerollCount;
    private bool open;
    private bool locked;
    private int lastActionFrame = -1;
    private int unlockedFrame = -1;

    private int RerollPrice => rerollBasePrice + rerollCount * rerollPriceStep;

    private bool IsCounting
    {
        get
        {
            return (walletCounter != null && walletCounter.IsCounting)
                || (gainCounter != null && gainCounter.IsCounting);
        }
    }

    private void OnValidate()
    {
        rerollBasePrice = Mathf.Max(0, rerollBasePrice);
        rerollPriceStep = Mathf.Max(0, rerollPriceStep);
        if (panelFade == null && panel != null) panelFade = panel.GetComponent<PanelFade>();
        if (navigator == null && panel != null) navigator = panel.GetComponentInChildren<MenuNavigator>(true);
    }

    private void Start()
    {
        panel.SetActive(false);

        run.ShopOpened += OnShopOpened;
        rerollButton.onClick.AddListener(OnRerollClicked);
        continueButton.onClick.AddListener(OnContinueClicked);
        if (exitButton != null) exitButton.onClick.AddListener(OnExitClicked);

        offerActions = new UnityAction[offers.Length];
        for (int i = 0; i < offers.Length; i++)
        {
            int index = i;
            offerActions[i] = () => OnOfferClicked(index);
            offers[i].Button.onClick.AddListener(offerActions[i]);
        }
    }

    private void OnDestroy()
    {
        if (run != null) run.ShopOpened -= OnShopOpened;
        rerollButton.onClick.RemoveListener(OnRerollClicked);
        continueButton.onClick.RemoveListener(OnContinueClicked);
        if (exitButton != null) exitButton.onClick.RemoveListener(OnExitClicked);

        if (offerActions == null) return;
        for (int i = 0; i < offers.Length; i++)
        {
            offers[i].Button.onClick.RemoveListener(offerActions[i]);
        }
    }

    private void Update()
    {
        if (!open) return;

        if (locked)
        {
            // The buttons wait for the wallet and the gain to finish counting.
            if (IsCounting) return;

            locked = false;
            unlockedFrame = Time.frameCount;
            SetGainVisible(false);
            navigator.SetActive(true);
            return;
        }

        KeepSelection();
    }

    private void OnShopOpened()
    {
        open = true;
        locked = true;

        // Coming back to a saved shop shows the same offers, so leaving can't be used to reroll for free.
        if (!TryRestoreOffers())
        {
            rerollCount = 0;
            RollOffers();
            SaveOffers();
        }

        Refresh();

        int start = run.RoundStartWallet;
        int end = run.Wallet;
        int gain = end - start;

        SetGainVisible(gain > 0);
        panel.SetActive(true);

        // The cursor stays off until the count ends, so an early Enter can't press anything.
        navigator.SetActive(false);

        // The wallet goes up while the gain goes down to zero, both with the same duration.
        if (walletCounter != null) walletCounter.Play(start, end);
        if (gainCounter != null) gainCounter.Play(gain, 0);
    }

    private void SetGainVisible(bool visible)
    {
        if (gainCounter != null) gainCounter.gameObject.SetActive(visible);
    }

    // Two different offers at random, never one that is already at its max level.
    private void RollOffers()
    {
        List<UpgradeData> pool = new List<UpgradeData>();
        if (upgrades != null)
        {
            foreach (UpgradeData upgrade in upgrades)
            {
                if (upgrade != null && !RunUpgrades.IsMaxed(upgrade)) pool.Add(upgrade);
            }
        }

        foreach (OfferSlot slot in offers)
        {
            if (pool.Count == 0)
            {
                slot.Upgrade = null;
                continue;
            }

            int pick = Random.Range(0, pool.Count);
            slot.Upgrade = pool[pick];
            pool.RemoveAt(pick);
        }
    }

    // Puts back what the run had saved. If anything doesn't match, it gives up and the shop rolls.
    private bool TryRestoreOffers()
    {
        if (!run.TryGetShopState(out string[] ids, out int rerolls)) return false;
        if (ids.Length != offers.Length) return false;

        UpgradeData[] restored = new UpgradeData[offers.Length];
        for (int i = 0; i < ids.Length; i++)
        {
            if (string.IsNullOrEmpty(ids[i])) continue;

            restored[i] = FindUpgrade(ids[i]);
            if (restored[i] == null) return false;
        }

        for (int i = 0; i < offers.Length; i++) offers[i].Upgrade = restored[i];
        rerollCount = Mathf.Max(0, rerolls);
        return true;
    }

    private UpgradeData FindUpgrade(string id)
    {
        if (upgrades == null) return null;

        foreach (UpgradeData upgrade in upgrades)
        {
            if (upgrade != null && upgrade.Id == id) return upgrade;
        }

        return null;
    }

    // An empty id marks a slot that was bought.
    private void SaveOffers()
    {
        string[] ids = new string[offers.Length];
        for (int i = 0; i < offers.Length; i++)
        {
            ids[i] = offers[i].Upgrade != null ? offers[i].Upgrade.Id : "";
        }

        run.SaveShop(ids, rerollCount);
    }

    private void Refresh()
    {
        foreach (OfferSlot slot in offers)
        {
            UpgradeData upgrade = slot.Upgrade;

            if (upgrade == null)
            {
                SetText(slot.NameText1, Localization.Get(soldOutKey));
                SetText(slot.NameText2, Localization.Get(soldOutKey));
                SetText(slot.DescriptionText1, "");
                if (slot.PriceText != null) slot.PriceText.gameObject.SetActive(false);
                slot.Button.interactable = false;
                continue;
            }

            int price = RunUpgrades.PriceOf(upgrade);

            SetText(slot.NameText1, Localization.Get(upgrade.NameKey));
            SetText(slot.NameText2, Localization.Get(upgrade.NameKey));
            SetText(slot.DescriptionText1, Localization.Get(upgrade.DescriptionKey));
            SetText(slot.DescriptionText2, Localization.Get(upgrade.DescriptionKey));
            if (slot.PriceText != null)
            {
                slot.PriceText.gameObject.SetActive(true);
                slot.PriceText.text = price.ToString();
            }

            // Stays clickable without enough money, so it can answer that.
            slot.Button.interactable = true;
        }

        SetText(rerollPriceText, RerollPrice.ToString());
        rerollButton.interactable = true;
    }

    // Shows the current wallet without counting.
    private void RefreshWallet()
    {
        if (walletCounter != null) walletCounter.Play(run.Wallet, run.Wallet);
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }

    // Clicking on an empty spot clears the selection, so the buttons would stop highlighting.
    private void KeepSelection()
    {
        if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject != null) return;

        navigator.SelectIndex(navigator.CurrentIndex, false);
    }

    // Enter can reach a button twice in the same frame (MenuNavigator.Confirm and the EventSystem Submit).
    // Only the first action of a frame counts, and none in the frame the cursor turned on.
    private bool CanAct()
    {
        if (!open || locked) return false;
        if (Time.frameCount == unlockedFrame || Time.frameCount == lastActionFrame) return false;
        if (panelFade != null && panelFade.IsClosing) return false;

        lastActionFrame = Time.frameCount;
        return true;
    }

    private void OnOfferClicked(int index)
    {
        if (!CanAct()) return;

        UpgradeData upgrade = offers[index].Upgrade;
        if (upgrade == null) return;

        if (run.Wallet < RunUpgrades.PriceOf(upgrade))
        {
            ShowDenied(offers[index].Button);
            return;
        }

        if (!run.TryBuy(upgrade)) return;

        SfxPlayer.Play(buyClip);
        offers[index].Upgrade = null;
        SaveOffers();
        RefreshWallet();
        Refresh();
    }

    // Rerolling also fills the slots that were left empty by a purchase.
    private void OnRerollClicked()
    {
        if (!CanAct()) return;

        if (run.Wallet < RerollPrice)
        {
            ShowDenied(rerollButton);
            return;
        }

        if (!run.TrySpend(RerollPrice)) return;

        rerollCount++;
        SfxPlayer.Play(buyClip);
        RollOffers();
        SaveOffers();
        RefreshWallet();
        Refresh();
    }

    private void ShowDenied(Button button)
    {
        SfxPlayer.Play(deniedClip);
        if (fundsPulse != null) fundsPulse.Play();
        UIShake.PlayOn(button);
    }

    private void OnContinueClicked()
    {
        if (!CanAct()) return;

        open = false;

        if (panelFade == null)
        {
            panel.SetActive(false);
            run.ContinueFromShop();
            return;
        }

        panelFade.FadeOut(run.ContinueFromShop);
    }

    // Leaves to the machine shop, where Settings is. The run stays saved there.
    private void OnExitClicked()
    {
        if (!CanAct()) return;

        open = false;

        if (panelFade == null)
        {
            panel.SetActive(false);
            run.LeaveRun();
            return;
        }

        // The machine shop comes in while this one fades out, so the shared background never dips.
        // The cursor goes off first so this navigator can't take the selection during the fade.
        navigator.SetActive(false);
        panelFade.FadeOut();
        run.LeaveRun();
    }
}