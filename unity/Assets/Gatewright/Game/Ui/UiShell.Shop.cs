namespace Gatewright.Game
{
    /// <summary>Shop Karten mit Status aus MonetizationRuntime. Ohne bereiten Dienst bleiben die Knoepfe gesperrt.</summary>
    internal sealed partial class UiShell
    {
        string[] shopIds;

        void RefreshShop()
        {
            ShopPageModel m = ShopPageModel.Create(MonetizationRuntime.Purchases, MonetizationRuntime.OfflineAd);
            if (shopIds == null)
            {
                shopIds = new string[shopCards.Count];
                for (int i = 0; i < shopCards.Count && i < m.Entries.Length; i++)
                {
                    shopIds[i] = m.Entries[i].Id;
                    string id = shopIds[i];
                    shopCards[i].Button.Button.onClick.AddListener(delegate { MonetizationRuntime.OnShopButton(id, Refresh); });
                }
            }
            for (int i = 0; i < shopCards.Count && i < m.Entries.Length; i++)
            {
                ShopEntry e = m.Entries[i];
                ShopCardView c = shopCards[i];
                SetText(c.Status, e.StatusText);
                c.Button.SetContent(e.ButtonText, e.PriceText);
                c.Button.SetEnabled(e.ButtonEnabled && ShopRules.IsAllowed(e));
                c.Button.SetVisible(e.ButtonVisible);
            }
        }
    }
}
