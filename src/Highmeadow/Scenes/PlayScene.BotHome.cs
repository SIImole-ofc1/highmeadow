using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>The play bot in the home village: Tobiah at his stand, and what the butcher pays.</summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotHomeVillage()
    {
        SyncVillagers();
        var home = _s.Outdoors.Layout.Villages.FirstOrDefault(v => v.Home);
        BotCheck(home != null && home.Houses.Count == 9, $"the home village is round the cabin ({home?.Name}, {home?.Houses.Count} houses)");
        var cabin = _s.Outdoors.FindBuilding(BuildingKind.Cabin);
        var standB = _s.Outdoors.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.ShippingBin && b.W >= 3);
        BotCheck(cabin != null && standB != null && Math.Abs(cabin.X - standB.X) <= 8, $"the market stand is a few steps from the cabin ({(cabin != null && standB != null ? cabin.X - standB.X : -1)} tiles)");
        var tobiah = _villagerActors.FirstOrDefault(a => a.Data.KeepsStand);
        BotCheck(tobiah?.Stand != null, "Tobiah keeps the market stand");
        if (tobiah == null) yield break;

        tobiah.SnapToWork(_s.Clock.Minutes);
        BotCheck(tobiah.Sitting, $"he sits on his stool at {_s.Clock.Minutes / 60}:{_s.Clock.Minutes % 60:00}");
        var seat = tobiah.CounterPos;
        var seatTile = new Point((int)(seat.X / 16), (int)(seat.Y / 16));
        _player.PlaceAt(seatTile.X, seatTile.Y + 1, 1);
        yield return 0.3f;
        for (int i = 0; i < 5 && _mode != Mode.Villager; i++)
        {
            if (_mode == Mode.Cutscene)
            {
                BotCheck(_with?.Who.Name == "Tobiah", $"Tobiah said who he is ({_with?.Who.Name})");
                foreach (var x in BotHearOut()) yield return x;
                continue;
            }
            BotInteract(new Point(seatTile.X, seatTile.Y - 1));
            yield return 0.4f;
        }
        BotCheck(_mode == Mode.Villager && _talking == tobiah, $"talking with Tobiah ({_mode})");
        BotCheck(tobiah.Data is { TalkedToday: true, Friendship: > 0 }, $"which made them better friends ({tobiah.Data.Friendship})");
        _s.Inventory.Add("egg", 2);
        int gold = _s.Gold;
        _s.SellTo(tobiah.Data, "egg", 2, _ev);
        HandleEvents();
        BotCheck(_s.Gold > gold, $"sold him two eggs for {_s.Gold - gold}g, paid on the spot");
        EndTalk();

        var brannock = _villagerActors.FirstOrDefault(a => a.Data.Role == VillagerRole.Butcher);
        var venison = ItemDb.Get("venison");
        BotCheck(brannock != null && _s.OfferFor(brannock.Data, venison) > _s.OfferFor(tobiah.Data, venison),
            $"Brannock the butcher pays more for venison ({(brannock == null ? 0 : _s.OfferFor(brannock.Data, venison))}g) than the stand ({_s.OfferFor(tobiah.Data, venison)}g)");
        yield return 0.2f;
    }
}
