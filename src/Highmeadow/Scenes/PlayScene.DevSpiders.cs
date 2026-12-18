using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// For a look at the spiders: "spiders" puts one of each colour and a weaver round the farmer down in a
/// crypt, held still; "weaverwarn" has a weaver rearing up and glowing red; "webshot" a web on its way;
/// "webbed" the farmer stuck fast in one.
/// </summary>
public partial class PlayScene
{
    void DevSpiders(string menu)
    {
        _s.Clock.Minutes = 10 * 60;
        DevDungeon(BuildingKind.Crypt, "in");
        var at = _player.Pos;
        Monster Put(MonsterKind kind, Vector2 off, int seed = -1)
        {
            var m = MakeMonster(kind, at + off, forceChampion: false);
            if (seed >= 0) m = kind == MonsterKind.Spider ? new Spider(at + off, m.Hp, seed) : m;
            m.ShowNow();
            m.Noticed = true;
            m.Pace = 0.0001f;   // held still for the picture
            _monsters.Add(m);
            return m;
        }
        switch (menu)
        {
            case "spiders":
                for (int i = 0; i < Monsters.SpiderColours; i++)
                {
                    float a = MathHelper.Pi + i / (float)(Monsters.SpiderColours - 1) * MathHelper.Pi;
                    Put(MonsterKind.Spider, new Vector2(MathF.Cos(a) * 44, MathF.Sin(a) * 30 - 6), seed: i);
                }
                Put(MonsterKind.Weaver, new Vector2(0, 34));
                _player.Dir = 0;
                break;
            case "weaverwarn":
            {
                var m = (Weaver)Put(MonsterKind.Weaver, new Vector2(50, -6));
                m.DevCharge(0.8f);
                break;
            }
            case "webshot":
            {
                Put(MonsterKind.Weaver, new Vector2(80, -6));
                _flying.Add(new Flying { Kind = Missile.Web, From = at + new Vector2(70, 0), To = at, Pos = at + new Vector2(34, 0),
                    Vel = new Vector2(-0.01f, 0), Dur = 99, T = 0.4f, Lift = 9, Damage = Monsters.WebDamage });
                break;
            }
            case "webbed":
                Put(MonsterKind.Weaver, new Vector2(70, -10));
                Stick(Monsters.WebHold);
                _webbed = 1.4f;
                _webHold = true;
                break;
        }
    }
}
