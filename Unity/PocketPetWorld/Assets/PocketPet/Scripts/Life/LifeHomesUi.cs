using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Home upgrades: a picture of every home you own along the top, what's built at the one you pick
    /// under it, and the rooms every home shares at the bottom.
    public partial class Life
    {
        public void OpenHomeUps() => OpenHomeUps(ShopIn != null && ShopIn == homeRoom ? homeRoomOf : InVilla ? HomeOf("villa") : InCottage ? HomeOf("cottage") : InTower ? HomeOf("tower") : Under);

        public void OpenHomeUps(HomePlace h)
        {
            if (h == null || OwnsHome(h) == 0) h = Homes[0];
            Hud.OpenModal("Home upgrades", new Vector2(1300, 690), out var body);
            var mine = Homes.FindAll(x => OwnsHome(x) != 0);
            const float tw = 116, th = 72, cw = 300, ch = 238;
            float tiles = Mathf.Ceil(mine.Count / 10f) * (th + 8), at = tiles + 8;
            var content = ScrollArea(body, 0, 0, at + 2 * (34 + ch + 16) + 34 + 330 + 6);
            for (int i = 0; i < mine.Count; i++)
            {
                var x = mine[i];
                PicButton(content, i % 10 * (tw + 7), i / 10 * (th + 8), tw, th, HomeIcon(x), x.Name, x == h, () => { Hud.CloseModal(); OpenHomeUps(x); });
            }
            PicLine(content, new Vector2(0, -at), 1200, HomeIcon(h), "At " + h.Name, 22, Hud.Gold);
            var ups = new (int bit, string icon, string title, string sub)[]
            {
                (UpGarage, "automobile", "Garage", "Pull in and the door opens for you"),
                (UpVault, "elevator", "Underground vault", "Car elevator and stairs to your vault"),
                (UpBook, "open-book", "Secret bookcase", "Pull the red book, down to the hideout"),
                (UpTunnel, "locomotive", "Tunnel stop", "Ride to your homes and all over the map"),
            };
            for (int i = 0; i < ups.Length; i++)
            {
                var u = ups[i]; bool have = HasUp(h, u.bit); string no = have ? null : UpBlocked(h, u.bit); int price = UpPrice(h, u.bit); bool rich = CanBuy(Save, price);
                PicCard(content, i * (cw + 8), at + 34, cw, ch, ActIcons.Art(u.icon), u.title, u.sub, have ? "Built ✓" : no ?? "$" + price.ToString("N0"), !have && no == null && rich, have,
                    () => { if (BuyUp(h, u.bit)) { Hud.CloseModal(); OpenHomeUps(h); } });
            }
            float low = at + 34 + ch + 16;
            PicLine(content, new Vector2(0, -low), 1200, "glowing-star", "Under every home you own", 22, Hud.Gold);
            var shared = new (int bit, string icon, string sub)[]
            {
                (WareHall, "racing-car", "Hexagon lights, a drive-through hall and 11 spots"), (WarePlatforms, "sparkles", "Three lit platforms that turn your best cars"), (WareStacks, "building-construction", "Six two-level stacks, 12 more spots"),
            };
            for (int i = 0; i < shared.Length; i++)
            {
                var u = shared[i]; bool have = HasWare(u.bit); string no = have ? null : WareBlocked(u.bit); int price = WarePrice(u.bit); bool rich = CanBuy(Save, price);
                PicCard(content, i * (cw + 8), low + 34, cw, ch, ActIcons.Art(u.icon), WareTitle(u.bit), u.sub, have ? "Built ✓" : no ?? "$" + price.ToString("N0"), !have && no == null && rich, have,
                    () => { if (BuyWare(u.bit)) { Hud.CloseModal(); OpenHomeUps(h); } });
            }
            var (name, _) = Workplace.HexColors[Mathf.Clamp(Save.hexLight, 0, Workplace.HexColors.Length - 1)];
            PicCard(content, 3 * (cw + 8), low + 34, cw, ch, ActIcons.Art("light-bulb"), "Hexagon lights", name, HasWare(WareHall) ? "Change color" : "Warehouse first", HasWare(WareHall), false, () => { Hud.CloseModal(); OpenHexLights(); });
            // The inner vault, with a photo of it: bought once, and every home has it.
            float deep = low + 34 + ch + 16; int steps = 0; foreach (int l in Save.vaultUps) steps += l; bool dig = Save.garage >= 2 && CanBuy(Save, VaultUp.RoomPrice);
            PicLine(content, new Vector2(0, -deep), 1200, "gem-stone", "The inner vault", 22, Hud.Gold);
            ModelCard(content, 0, deep + 34, 2 * cw + 8, 330, "strongroom", StrongModel, "Inner vault", Save.strongroom ? steps + " of " + VaultUp.All.Length * 3 + " upgrades. Every home you own has them" : "Rooms you build yourself, behind your vault, with nine things to add", Save.strongroom ? "Upgrades" : Save.garage < 2 ? "Vault first" : dig ? "$" + VaultUp.RoomPrice.ToString("N0") : ShortBy(Save, VaultUp.RoomPrice), Save.strongroom || dig, false, () => { Hud.CloseModal(); OpenVaultUps(); }, -1, 42);
        }
    }
}
