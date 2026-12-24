using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// Playing with a controller: what its buttons do on each page, where the right stick aims, the two wheels on the cross
/// (things to do, and all the pages), when it shakes, and what happens when it's unplugged.
/// </summary>
public sealed partial class PlayScene
{
    // One of each: a page that's asked for every frame shouldn't be made anew every frame.
    static readonly PadPage ShopPad = new(LT: Keys.LeftShift), WheelPad = new() { NoPointer = true },
        PlacePad = new(LT: Keys.LeftShift, X: Keys.C, Y: Keys.H), InvitePad = new(X: Keys.C), TreePad = new(X: Keys.P),
        ChatPad = new() { OnlyTyping = true, BoardLift = 42 },
        CheatPad = new(LB: Keys.PageUp, RB: Keys.Tab, LT: Keys.LeftShift) { BoardOn = Pb.Y };

    public PadPage? Pad => _mode switch
    {
        Mode.Playing when MakingMusic => TunePad,
        Mode.Playing or Mode.FadeIn or Mode.FadeOut or Mode.Door or Mode.Teleport => null,
        Mode.Backpack => _backpack.Pad,
        Mode.Shop => ShopPad,
        Mode.Wheel => WheelPad,
        Mode.Building or Mode.Land => PlacePad,
        Mode.Fitting => HomeFitter.Pad,
        Mode.Waystones => _stones.Pad,
        Mode.Works => _worksMenu.Pad,
        Mode.Furnace => _oven.Pad,
        Mode.Chat => ChatPad,
        Mode.Cheats => CheatPad,
        Mode.Invite => InvitePad,
        Mode.Friends => _friendsMade?.Pad ?? PadPage.Menu,
        Mode.Songs => MusicPanel.Pad,
        Mode.Calendar => CalendarPage.Pad,
        Mode.Stables => StableMenu.Pad,
        Mode.Skills => _onPowers ? PowersPage.Pad : TreePad,
        Mode.Settings => _settings.Pad,
        _ => PadPage.Menu,
    };

    /// <summary>With an instrument out: ten notes on the cross, the four buttons and the triggers, and the octaves on the shoulders.</summary>
    static readonly PadPage TunePad = new()
    {
        NoPointer = true,
        Own = new[]
        {
            Keys.D5, Keys.D8, Keys.D6, Keys.D7, Keys.OemMinus, Keys.OemPlus, Keys.D9, Keys.D0,
            Keys.Tab, Keys.E, PadMap.RunKey, Keys.E, Keys.D1, Keys.D3, Keys.D2, Keys.D4,
        },
    };

    float _shakeWas, _stopWas, _flashWas, _padQuiet;
    FishingGame.Stage _biteWas;

    void UpdatePadFeel(float dt)
    {
        In.AimFrom = (_player.Pos - new Vector2(0, 8) - BaseCam) * RoomZoom;
        In.AimReach = GameState.Reach * World.Tile * RoomZoom;

        bool came = Pads.Came(), lost = Pads.Lost();
        if (lost && (_bot == null || In.PadScript != null))
        {
            // In the middle of things, and suddenly nothing answers: everything waits.
            if (_mode == Mode.Playing && !Together && !_fishing.Active) OpenPause();
            _hud.Notice("Your controller is gone. Plug it in again, or play on with the keys.", 5);
            Pads.InUse = false;
        }
        else if (came) _hud.Info($"{(Pads.Name.Length is > 0 and < 34 ? Pads.Name : "A controller")} is ready to play");

        // What shakes the picture shakes the hands, too.
        _padQuiet = Math.Max(0, _padQuiet - dt);
        if (_shake > _shakeWas + 0.02f) Pads.Rumble(Math.Min(1, 0.15f + _shake * 1.5f), Math.Min(1, _shake), 0.1f + _shake * 0.7f);
        if (_hitStop > _stopWas + 0.01f) Pads.Rumble(0.2f, 0.55f, 0.1f);
        if (_player.HurtFlash > _flashWas + 0.05f) Pads.Rumble(0.7f, 0.9f, 0.24f);
        (_shakeWas, _stopWas, _flashWas) = (_shake, _hitStop, _player.HurtFlash);
        if (_fishing.State != _biteWas)
        {
            if (_fishing.State == FishingGame.Stage.Bite) Pads.Rumble(0.3f, 1, 0.35f);
            if (_fishing.State == FishingGame.Stage.Hooked) Pads.Rumble(0.9f, 0.7f, 0.3f);
            _biteWas = _fishing.State;
        }
        if (_fishing.State == FishingGame.Stage.Reeling && _padQuiet <= 0 && _fishing.Bend > 0.2f)
        {
            _padQuiet = 0.12f;
            Pads.Rumble(0.08f + 0.22f * _fishing.Bend, 0, 0.14f);
        }
    }

    /// <summary>The wheels, the torch and the chat have no key of their own: only a controller has a button for them.</summary>
    bool UpdatePadKeys()
    {
        bool free = !_player.Busy && !_fishing.Active && !_player.Riding && !Ambushed && !Webbed && !Soaking;
        if (free && In.Pressed(PadMap.ActionsKey)) { OpenPadWheel(pages: false); return true; }
        if (free && In.Pressed(PadMap.PagesKey)) { OpenPadWheel(pages: true); return true; }
        if (In.Pressed(PadMap.ChatKey)) { ChatOrSay(); return true; }
        return false;
    }

    void ChatOrSay()
    {
        if (_net != null || _g.Settings.SignedIn) OpenChat();
        else _hud.Notice("There's nobody to chat with yet: invite friends from the pause menu.", 2.5f);
    }

    void OpenPadWheel(bool pages)
    {
        _wheelTarget = _target;
        if (pages) _wheel.OpenPages(In.AimFrom, mic: VoiceWanted, muted: _g.Settings.MicMuted, cheats: CheatsOn, tips: _hud.ShowTips, horse: _s.Steeds.Count == 0 ? null : _player.OnHorse ? "Get off the horse" : "Whistle for the horse", animals: _s.Steeds.Count + _s.Pets.Count > 0);
        else _wheel.Open(In.AimFrom, _s.Favourites, _player.Sitting, stays: true);
        _mode = Mode.Wheel;
        Sfx("open", 0.35f);
    }

    /// <summary>What was chosen on the wheel of pages.</summary>
    void DoPage(ActionWheel.Act act)
    {
        var near = _s.StationsNear(_player.Tile.X, _player.Tile.Y);
        switch (act)
        {
            case ActionWheel.Act.Quests: OpenBackpack(Backpack.Tab.Quests, near); break;
            case ActionWheel.Act.LevelUps: OpenTree(fromPause: false); break;
            case ActionWheel.Act.Powers: OpenPowers(fromPause: false); break;
            case ActionWheel.Act.Journey: OpenBackpack(Backpack.Tab.Journey, near); break;
            case ActionWheel.Act.People: OpenBackpack(Backpack.Tab.People, near); break;
            case ActionWheel.Act.Craft: OpenBackpack(Backpack.Tab.Craft, near); break;
            case ActionWheel.Act.Friends: OpenFriends(fromPause: false); break;
            case ActionWheel.Act.Songs:
                SongsWin.Open();
                _mode = Mode.Songs;
                break;
            case ActionWheel.Act.Calendar: OpenCalendar(); break;
            case ActionWheel.Act.Horse: WhistleOrMount(); break;
            case ActionWheel.Act.Animals: OpenStables(shop: false); break;
            case ActionWheel.Act.Chat: ChatOrSay(); break;
            case ActionWheel.Act.SetTorch: SetTorchDown(); break;
            case ActionWheel.Act.DropOne: DropHeld(all: false); break;
            case ActionWheel.Act.DropAll: DropHeld(all: true); break;
            case ActionWheel.Act.Tips: ToggleTips(); break;
            case ActionWheel.Act.Mic: ToggleMic(); break;
            case ActionWheel.Act.Cheats: OpenCheats(); break;
        }
    }
}
