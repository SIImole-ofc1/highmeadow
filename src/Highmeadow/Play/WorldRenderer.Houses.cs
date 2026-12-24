using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>The insides of the farmer's own houses: every room one painted picture, with the day going by outside its windows.</summary>
public sealed partial class WorldRenderer
{
    /// <summary>The house the farmer is in, if it's one of their own.</summary>
    public Building? House;

    /// <summary>A wallpaper or floor that's only being tried in a room, while they choose.</summary>
    public (Wing Wing, string? Paper, string? Floor)? Trying;
    /// <summary>And a bed.</summary>
    public (Wing Wing, string Bed)? TryingBed;

    void DrawOwnHouse(SpriteBatch sb, World w, Building house, int season, Vector2 cam, float time)
    {
        var at = new Vector2(-MathF.Round(cam.X), -MathF.Round(cam.Y));
        var plan = HomePlans.Of(house);
        int rows = HomePlans.FloorRows(house.Kind);
        foreach (var fit in plan.Rooms)
        {
            var room = fit;
            if (Trying is { } t && t.Wing == fit.Wing)
                room = new RoomFit { Wing = fit.Wing, Paper = t.Paper ?? fit.Paper, Floor = t.Floor ?? fit.Floor, Windows = fit.Windows };
            var (col, cols) = HomePlans.Inner(house.Kind, fit.Wing);
            var sides = Sides(plan, fit.Wing);
            float left = at.X + (col - (sides.Left ? 1 : 0)) * World.Tile, wall = at.X + col * World.Tile;
            if (left > HighmeadowGame.ViewW || wall + (cols + 1) * World.Tile < 0) continue;
            for (int i = 0; i < fit.Windows.Count; i++) DrawWindowView(sb, PaneAt(fit.Windows[i]), house.Id * 3 + (int)fit.Wing * 11 + fit.Windows[i].X, season, time);
            sb.Draw(Sprites.HouseRoom(room, cols, rows, sides), new Vector2(left, at.Y), Color.White);
            foreach (var window in fit.Windows)
                if (HomePlans.Window(window.Style).H > 13) DrawSunPatch(sb, PaneAt(window), at.Y + HomePlans.WallRows * World.Tile);

            Rectangle PaneAt(RoomWindow window)
            {
                var r = Sprites.HousePane(window);
                return new Rectangle((int)wall + r.X, (int)at.Y + r.Y, r.Width, r.Height);
            }
        }
    }

    /// <summary>Each wall between two rooms belongs to the one nearer the middle of the house.</summary>
    static Sprites.RoomSides Sides(HomePlan plan, Wing wing) => wing switch
    {
        Wing.West => new(true, false, plan.Of(Wing.FarWest) != null, false, false),
        Wing.FarWest => new(true, false, false, false, false),
        Wing.East => new(false, true, false, plan.Of(Wing.FarEast) != null, false),
        Wing.FarEast => new(false, true, false, false, false),
        _ => new(true, true, plan.Of(Wing.West) != null, plan.Of(Wing.East) != null, true),
    };
}
