using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Engine;

/// <summary>What letters are painted with: their colours from top to bottom, the line round them, and the light on their edge.</summary>
public sealed record Ink(string Name, uint Top, uint Bottom, uint? Outline = null, int Round = 0, uint? Shine = null, uint? Shade = null);

/// <summary>
/// Letters written with a broad pen, for names and headings: every letter is a few strokes of a slanted nib, so its
/// lines swell and thin like handwriting in an old book, and it can be written at any size. Small text stays with the
/// little pixel font (<see cref="PixelFont"/>); these are for what should be seen first.
/// </summary>
public static class Lettering
{
    /// <summary>Capitals reach up 7, small letters 4.6, tails hang down 2.5.</summary>
    const float Cap = 7;

    /// <summary>Dark brown ink on paper.</summary>
    public static readonly Ink Brown = new("brown", 0x4A2C1A, 0x2E190F);
    /// <summary>Cream with a dark line round it, to be read on a picture.</summary>
    public static readonly Ink Cream = new("cream", 0xFFF6DC, 0xF2D49A, 0x2A1712, 1);
    /// <summary>Gold leaf with a dark line round it.</summary>
    public static readonly Ink Gold = new("gold", 0xFFE88A, 0xD8862A, 0x3A1A10, 1, 0xFFFBE0, 0xA8561C);
    /// <summary>Thick gold for the biggest words.</summary>
    public static readonly Ink BigGold = new("biggold", 0xFFEC92, 0xD07820, 0x3A1410, 3, 0xFFFDEB, 0xA04E18);
    /// <summary>Dried blood red, on paper.</summary>
    public static readonly Ink Blood = new("blood", 0x9A2A1E, 0x5E1412);

    // Each letter's strokes, parted by |: points in straight lines, or in a curve after ~. S x is a stem with feet from the
    // line to the height of capitals, O cx cy rx ry a round, D x y a dot of the pen.
    static readonly Dictionary<char, string> Strokes = new()
    {
        ['A'] = "0,0 2.9,7.2|2.6,7.2 5.8,0|1.2,2.4 4.6,2.4|-.8,0 .9,0|4.8,0 6.7,0",
        ['B'] = "S .8|~.8,7 3,7 4.3,6.2 4.2,4.7 2.9,3.8 .8,3.7|~2.6,3.8 4.5,3.4 5.1,2 4.4,.5 2.6,0 .8,0",
        ['C'] = "~5.3,5.5 4.4,6.8 2.9,7.1 1.2,6 .5,3.6 1.1,1.2 2.9,0 4.6,.3 5.7,1.6",
        ['D'] = "S .8|~.8,7 3.3,6.9 5.4,5.6 6,3.5 5.4,1.4 3.3,.1 .8,0",
        ['E'] = "S .8|.8,7 4.6,7 4.7,5.8|.8,3.7 3.7,3.7|.8,0 4.7,0 5,1.3",
        ['F'] = "S .8|.8,7 4.6,7 4.7,5.8|.8,3.7 3.6,3.7",
        ['G'] = "~5.3,5.6 4.4,6.8 2.9,7.1 1.2,6 .5,3.6 1.1,1.2 2.9,0 4.5,.2 5.4,.9|5.4,.4 5.4,3.1|3.9,3.1 6.2,3.1",
        ['H'] = "S .8|S 5.5|.8,3.7 5.5,3.7",
        ['I'] = "S .9",
        ['J'] = "~2.9,7 2.9,2 2.6,0 1.4,-1 .1,-.6|1.9,7 3.9,7",
        ['K'] = "S .8|5,7 .9,3.2|2.2,4.3 5.4,0|4.3,7 5.9,7|4.7,0 6.3,0",
        ['L'] = "S .8|.8,0 4.6,0 4.9,1.4",
        ['M'] = "S .9|.9,7 3.8,1.2|3.8,1.2 6.7,7|S 6.7",
        ['N'] = ".9,0 .9,7|.9,7 5.6,0|5.6,0 5.6,7|0,0 1.8,0|4.7,7 6.5,7|0,7 .9,7",
        ['O'] = "O 3.2 3.5 2.7 3.55",
        ['P'] = "S .8|~.8,7 3.2,7 4.7,6.1 4.7,4.4 3.2,3.4 .8,3.4",
        ['Q'] = "O 3.2 3.5 2.7 3.55|3.4,1.7 6.1,-1.2",
        ['R'] = "S .8|~.8,7 3.2,7 4.6,6.1 4.5,4.6 3.1,3.7 .8,3.6|2.7,3.6 5.4,0 6.4,0",
        ['S'] = "~4.7,5.7 3.9,6.9 2.4,7.1 1.1,6.4 .9,5 2.2,3.9 3.9,3.1 4.8,1.9 4.3,.5 2.6,-.1 1,.3 .3,1.6",
        ['T'] = ".2,5.7 .3,7 5.8,7 5.9,5.7|S 3",
        ['U'] = "~.9,7 .9,2 1.6,.4 3.1,-.1 4.7,.5 5.4,2 5.4,7|0,7 1.9,7|4.5,7 6.3,7",
        ['V'] = ".4,7 3,0|3,0 5.6,7|-.4,7 1.4,7|4.7,7 6.5,7",
        ['W'] = ".3,7 2.3,0|2.3,0 4.1,6.6|4.1,6.6 5.9,0|5.9,0 7.9,7|-.5,7 1.2,7|7,7 8.7,7",
        ['X'] = ".6,7 5.3,0|5.1,7 .6,0|-.1,7 1.5,7|4.3,7 5.8,7|-.1,0 1.4,0|4.5,0 6.1,0",
        ['Y'] = ".4,7 3,3.4|5.6,7 3,3.4|3,3.4 3,0|2,0 4,0|-.4,7 1.3,7|4.8,7 6.4,7",
        ['Z'] = ".6,5.7 .7,7 5.1,7|5.1,7 .5,0|.5,0 5.1,0 5.4,1.3",
        ['a'] = "~.9,3.7 2,4.6 3.3,4.3 3.7,3.1 3.7,.8 4.6,.1|~3.7,2.7 2,2.5 .8,1.7 .8,.5 1.9,-.1 3.7,1",
        ['b'] = ".1,7 .9,7.4 .9,.3|~.9,3.6 2.3,4.6 3.9,3.9 4.4,2.2 3.7,.5 2.1,-.1 .9,.5",
        ['c'] = "~3.8,3.6 2.8,4.6 1.4,4.2 .6,2.4 1.2,.6 2.5,-.1 3.9,.8",
        ['d'] = "3,7 3.8,7.4 3.8,.5 4.7,0|~3.8,3.9 2.4,4.6 1.1,3.9 .6,2.2 1.2,.5 2.3,0 3.8,1",
        ['e'] = "~.8,2.3 3.9,2.8 3.6,4.1 2.5,4.6 1.2,4 .6,2.3 1.2,.6 2.5,-.1 4,.8",
        ['f'] = "~3.8,6.7 2.9,7.4 1.8,6.7 1.6,5 1.6,0|.4,4.5 3.3,4.5|.7,0 2.6,0",
        ['g'] = "~3.8,4 2.4,4.6 1.1,3.9 .6,2.4 1.2,.8 2.4,.3 3.8,1.2|~3.8,4.6 3.8,-.7 3.1,-2.1 1.8,-2.5 .5,-1.8",
        ['h'] = ".1,7 .9,7.4 .9,0|~.9,3.4 2.2,4.6 3.6,4.3 4,3 4,0|.1,0 1.8,0|3.1,0 4.9,0",
        ['i'] = ".1,4.2 .9,4.6 .9,.3 1.8,0|D .9 6.5",
        ['j'] = "~1.3,4.6 1.3,-.8 .7,-2 -.4,-2.3|.5,4.2 1.3,4.6|D 1.3 6.5",
        ['k'] = ".1,7 .9,7.4 .9,0|3.9,4.6 1,2|1.9,2.8 4.3,0|.1,0 1.8,0|3.6,0 5,0",
        ['l'] = ".1,7 .9,7.4 .9,.4 1.9,0",
        ['m'] = ".1,4.2 .9,4.6 .9,0|~.9,3.4 2.1,4.6 3.3,4.2 3.6,3 3.6,0|~3.6,3.4 4.8,4.6 6,4.2 6.3,3 6.3,0|.1,0 1.8,0|2.8,0 4.5,0|5.4,0 7.2,0",
        ['n'] = ".1,4.2 .9,4.6 .9,0|~.9,3.4 2.2,4.6 3.6,4.2 4,3 4,0|.1,0 1.8,0|3.1,0 4.9,0",
        ['o'] = "O 2.5 2.25 1.95 2.35",
        ['p'] = ".1,4.2 .9,4.6 .9,-2.5|~.9,3.7 2.3,4.6 3.9,3.9 4.4,2.2 3.7,.5 2.1,-.1 .9,.6|0,-2.5 2,-2.5",
        ['q'] = "~3.8,3.9 2.4,4.6 1.1,3.9 .6,2.2 1.2,.5 2.3,0 3.8,.9|3.8,4.6 3.8,-2.5|2.9,-2.5 4.9,-2.5",
        ['r'] = ".1,4.2 .9,4.6 .9,0|~.9,3.1 1.9,4.5 3,4.5 3.5,3.9|.1,0 2,0",
        ['s'] = "~3.3,3.8 2.3,4.6 1.1,4.3 .8,3.3 1.8,2.5 3,1.9 3.4,.9 2.3,-.1 1.1,.1 .4,1",
        ['t'] = "~1.5,6.2 1.5,1 2.2,0 3.4,.7|.2,4.5 3.2,4.5",
        ['u'] = ".1,4.3 .9,4.6|~.9,4.6 .9,1.4 1.5,.2 2.5,-.1 3.9,1.1|3.9,4.6 3.9,.5 4.8,0",
        ['v'] = ".5,4.6 2.4,0|2.4,0 4.3,4.6|-.2,4.6 1.3,4.6|3.6,4.6 5,4.6",
        ['w'] = ".5,4.6 2,0|2,0 3.4,4.3|3.4,4.3 4.8,0|4.8,0 6.4,4.6|-.2,4.6 1.2,4.6|5.7,4.6 7.1,4.6",
        ['x'] = ".5,4.6 4,0|3.9,4.6 .5,0|-.1,4.6 1.2,4.6|3.2,4.6 4.5,4.6|-.1,0 1.2,0|3.3,0 4.7,0",
        ['y'] = ".5,4.6 2.5,.2|~4.4,4.6 2.5,0 1.4,-1.9 .1,-2.3|-.2,4.6 1.3,4.6|3.7,4.6 5.1,4.6",
        ['z'] = ".5,3.6 .6,4.6 3.7,4.6|3.7,4.6 .4,0|.4,0 3.7,0 4,1",
        ['0'] = "O 2.5 3.4 2.1 3.5",
        ['1'] = ".7,5.6 2.1,6.9 2.1,0|.7,0 3.6,0",
        ['2'] = "~.6,5.3 1.4,6.8 3,6.8 3.9,5.5 3.4,3.7 .6,0|.6,0 4.1,0 4.4,1.2",
        ['3'] = "~.7,5.9 2,6.9 3.6,6.4 3.7,4.8 2.1,3.8|~2.1,3.8 4,3.2 4.3,1.6 3.2,.1 1.5,-.1 .4,1",
        ['4'] = "3.1,6.9 .3,2.1 4.7,2.1|3.3,6.9 3.3,0|2.3,0 4.3,0",
        ['5'] = "4,6.8 1.1,6.8 .9,3.9|~.9,3.9 2.6,4.3 4.1,3.2 4.1,1.4 2.9,0 1.3,-.1 .4,.9",
        ['6'] = "~3.8,6.5 2,6 .8,3.8 .7,1.8 1.6,.1 3,0 4.2,1.3 4,3.1 2.6,3.9 1,3",
        ['7'] = ".5,5.7 .6,6.8 4.3,6.8 1.7,0",
        ['8'] = "~2.4,3.7 1,4.7 1.1,6.2 2.4,6.9 3.7,6.2 3.8,4.8 2.4,3.7 .8,2.6 .6,1 1.7,-.1 3.3,0 4.3,1.2 3.9,2.7 2.4,3.7",
        ['9'] = "~4,3.9 2.6,3 1.1,3.6 .7,5.1 1.6,6.7 3.1,6.8 4.1,5.4 4.2,3.4 3.3,1.2 1.4,0",
        ['.'] = "D .7 .4", ['·'] = "D 1.3 2.7", [','] = "~.9,.7 1,0 .2,-1.2", [':'] = "D .7 .5|D .7 3.6", [';'] = "~.9,.7 1,0 .2,-1.2|D .7 3.6",
        ['!'] = "1,7.2 .9,2.2|D .9 .4", ['?'] = "~.5,5.8 1.6,7 3.2,6.7 3.6,5.2 2.1,3.8 1.9,2.4|D 1.9 .4",
        ['\''] = "~.8,7.2 .8,6.2 .4,5.2", ['’'] = "~.8,7.2 .8,6.2 .4,5.2", ['-'] = ".4,2.6 2.6,2.6", ['–'] = ".4,2.6 4,2.6",
        ['('] = "~2.2,7.6 .8,5.2 .8,1.4 2.2,-1.2", [')'] = "~.5,7.6 1.9,5.2 1.9,1.4 .5,-1.2", ['+'] = ".4,3 3.8,3|2.1,4.7 2.1,1.3", ['/'] = "3,7.4 .3,-.8",
        ['×'] = ".6,4 3.2,1.4|3.2,4 .6,1.4", ['&'] = "~5.2,3.2 3.6,.6 2,-.1 .7,.9 .9,2.6 3,4.3 3.3,5.9 2.4,7 1.4,6.2 1.7,4.6 5.4,0", ['…'] = "D .7 .4|D 2.5 .4|D 4.3 .4",
        ['%'] = "O 1.4 5.4 1 1.4|O 4.6 1.4 1 1.4|4.9,7 1.1,0", ['#'] = "1.6,6 1,1|3.6,6 3,1|.4,4.4 4.4,4.4|.2,2.6 4.2,2.6", ['"'] = "~.6,7.2 .6,6.2 .4,5.2|~2.2,7.2 2.2,6.2 2,5.2",
    };

    // The other hand: letters broken from straight strokes, as monks wrote them, for the book of beasts. The pen goes the
    // same way, but it's broader and held steeper. What isn't here (numbers, signs) is written as above.
    static readonly Dictionary<char, string> Broken = new()
    {
        ['A'] = ".1,5.9 1.3,7 2.6,6.4|2.5,7.1 3.9,6 3.9,.9 4.8,.1|3,6.6 1.5,5.2 1.1,3.4 1.1,1.5 .1,.2|1.1,2.9 3.9,2.9",
        ['B'] = "1.3,6.5 1.3,.7|.1,5.9 1.3,7 3.2,6.9 4.3,5.8 4.3,4.7 3,3.8 1.4,3.8|3,3.8 4.7,2.8 4.7,1.2 3.1,0 1.3,.4 .1,-.2",
        ['C'] = "4.8,5.8 3.6,7 1.9,6.5 .8,4.9 .8,1.9 2.3,0 3.7,.2 4.9,1.4|2.8,6.1 2.8,1.2",
        ['D'] = ".2,6.2 1.4,7 3.5,6.7 5,5.1 5,1.9 3.3,0 1.6,.4 .2,-.2|1.7,5.9 1.7,.8",
        ['E'] = "4.6,6 3.4,7 1.9,6.5 .8,4.9 .8,1.9 2.3,0 3.7,.2 4.8,1.3|.9,3.6 3.4,3.6 4.2,4.4",
        ['F'] = ".1,6 1.3,7 3.1,6.3 4.9,7|1.6,6.6 1.6,.9 .3,-.2|1.6,3.6 3.4,3.6 4.2,4.4",
        ['G'] = "4.7,6 3.5,7 1.9,6.5 .8,4.9 .8,1.9 2.3,0 3.8,.2 5,1.5 5,3.1 4,3.9 2.9,3.2",
        ['H'] = "-.1,6.3 1.3,7.2|1.4,6.9 1.4,.6 .3,-.2|1.5,3.2 3,4 4.4,3.4|4.5,7.2 4.5,.8 5.5,0|4.6,6.9 5.8,6.3",
        ['I'] = ".2,6 1.4,7 2.6,6.3 3.6,7|1.9,6.5 1.9,.9 .8,0 0,.8",
        ['J'] = ".2,6 1.4,7 2.6,6.3 3.6,7|1.9,6.5 1.9,-.6 .8,-1.6 0,-.8",
        ['K'] = ".1,6.1 1.4,7 2.4,6.4|1.5,6.6 1.5,.7 .4,-.2|1.6,3.4 3.3,6.3 4.4,7|2.2,4.2 3.9,.9 4.9,.1",
        ['L'] = ".2,6.1 1.4,7 2.6,6.3|1.6,6.6 1.6,.9 .3,-.1|.6,.4 2.4,.8 3.7,0 4.9,1",
        ['M'] = "0,5.9 1.2,7 2,6.1 2,.7 .9,-.1|2,5.8 3.5,7 4.4,6.1 4.4,.8|4.4,5.8 5.9,7 6.8,6.1 6.8,.9 7.7,.1",
        ['N'] = "0,5.9 1.2,7 2,6 2,.7 .9,-.1|2,5.7 3.9,7 4.9,6 4.9,.9 5.8,.1",
        ['O'] = "3,7 .8,5.2 .8,1.7 2.8,0 5,1.8 5,5.3 3,7",
        ['P'] = ".1,6.1 1.3,7 2.4,6.3|1.4,6.6 1.4,-.5 .5,-1.3|1.7,6 3.2,7 4.7,5.9 4.7,4.2 3.2,3.1 1.5,3.7",
        ['Q'] = "3,7 .8,5.2 .8,1.7 2.8,0 5,1.8 5,5.3 3,7|3.1,1.5 5.5,-.9",
        ['R'] = ".1,6.1 1.3,7 2.4,6.3|1.4,6.6 1.4,.8 .3,-.1|1.7,6 3.2,7 4.5,6 4.5,4.7 3.1,3.8 1.5,3.8|3,3.7 4.4,.9 5.4,.1",
        ['S'] = "4.5,5.9 3.2,7 1.2,6.2 .9,4.9 2.3,4 4.1,3 4.6,1.7 3.3,0 1.5,.1 .2,1.3",
        ['T'] = "0,5.8 1.1,7 2.9,6.4 4.9,7.2|2.7,6.4 2.7,.9 1.4,0|2.7,1 4.3,.1",
        ['U'] = "0,6 1.2,7 1.9,6.1 1.2,4.7 1.2,1.5 2.8,.1 4.6,1.3|3.7,7 4.6,6.1 4.6,.9 5.5,.1",
        ['V'] = "0,6 1.2,7 1.9,6.1 1.2,4.7 1.2,1.6 2.8,0 4.7,1.8 4.7,5.5 3.6,7",
        ['W'] = "0,6 1.2,7 1.9,6.1 1.2,4.7 1.2,1.5 2.6,.1 4.2,1.3|3.3,7 4.2,6.1 4.2,1.6 5.6,0 7.4,1.8 7.4,5.5 6.3,7",
        ['X'] = ".1,6.2 1.3,7 3.7,.7 4.8,0|4.6,7 .3,0|1,3.5 4,3.5",
        ['Y'] = "0,6 1.2,7 1.9,6 1.5,4.6 2.5,3.4 4.4,4.7|3.5,7 4.4,6.1 4.4,1.4 2.4,-1.3 .7,-.6",
        ['Z'] = ".4,6.3 1.7,7 4.6,6.8 .6,.4 3.3,.1 4.8,1|1.3,3.5 3.7,3.5",
        ['a'] = ".4,3.9 1.5,4.8 2.7,3.9 2.7,.9 3.6,.1|2.7,2.9 1.1,2.3 .6,1.6 .6,.9 1.4,0 2.7,1.1",
        ['b'] = "0,7.4 .8,6.6 .8,.9 1.9,0 3.3,1 3.3,3.7 2.2,4.7 .8,3.4",
        ['c'] = "3.2,3.9 2.2,4.8 .8,3.6 .8,1 1.8,0 3.2,1.1",
        ['d'] = "1.1,7.2 3.3,4.4 3.3,1 2.1,0 .8,1 .8,3.5 1.9,4.6 3.2,3.8",
        ['e'] = ".8,2.1 3.2,3.6 2.2,4.8 .8,3.6 .8,1 1.8,0 3.2,1.1",
        ['f'] = "3.1,6.5 2.1,7.3 1,6.4 1,.6 1.6,0|0,4.5 2.7,4.5",
        ['g'] = "3.3,4.2 2,4.8 .8,3.6 .8,1.4 1.8,.5 3.3,1.5|2.6,4.8 3.3,4.1 3.3,-1 2.2,-2.3 .9,-2 .1,-1",
        ['h'] = "0,7.4 .8,6.6 .8,.7 1.4,.1|.9,3.5 2.2,4.7 3.2,3.8 3.2,.6 2.3,-1",
        ['i'] = "0,4.8 .8,4 .8,.9 1.6,.1|.5,6.3 1.3,6.9",
        ['j'] = ".2,4.8 1,4 1,-.8 0,-2.1|.7,6.3 1.5,6.9",
        ['k'] = "0,7.4 .8,6.6 .8,.7 1.4,.1|.9,3.2 2.3,4.7 3.2,3.9 2.3,2.9 1,2.5|1.6,2.7 3,.9 3.9,.1",
        ['l'] = "0,7.4 .8,6.6 .8,.9 1.6,.1",
        ['m'] = "0,4.8 .8,4 .8,.7 1.4,.1|.9,3.5 2.2,4.7 3.2,3.8 3.2,.7 3.8,.1|3.3,3.5 4.6,4.7 5.6,3.8 5.6,.9 6.4,.1",
        ['n'] = "0,4.8 .8,4 .8,.7 1.4,.1|.9,3.5 2.2,4.7 3.2,3.8 3.2,.9 4,.1",
        ['o'] = ".8,3.5 2.1,4.8 3.3,3.7 3.3,1.1 2,0 .8,1 .8,3.5",
        ['p'] = "0,4.8 .8,4 .8,-1.6 .3,-2.4|.9,3.6 2.2,4.7 3.4,3.7 3.4,1.1 2.2,0 .9,1",
        ['q'] = "3.3,3.7 2,4.8 .8,3.6 .8,1.1 1.9,0 3.3,1.2|2.7,4.7 3.3,4.1 3.3,-2.4",
        ['r'] = "0,4.8 .8,4 .8,.7 1.4,.1|.9,3.4 2.1,4.8 2.9,4",
        ['s'] = "3,3.9 2.1,4.8 .8,3.9 .9,3 2.9,1.8 2.9,.9 1.8,0 .5,1",
        ['t'] = ".9,6.2 .9,1 1.8,0 2.8,.9|0,4.5 2.5,4.5",
        ['u'] = "0,4.8 .8,4 .8,1 1.7,.1 3.2,1.2|2.5,4.8 3.2,4 3.2,.9 4,.1",
        ['v'] = "0,4.8 .8,4 .8,1.2 2,0 3.3,1.3 3.3,3.6 2.4,4.8",
        ['w'] = "0,4.8 .8,4 .8,1.2 1.9,.1 3.1,1.2|2.4,4.8 3.1,4 3.1,1.2 4.2,0 5.5,1.3 5.5,3.6 4.6,4.8",
        ['x'] = "0,4.7 1,4 2.5,.8 3.4,.1|3.3,4.7 .2,.1|.6,2.4 2.8,2.4",
        ['y'] = "0,4.8 .8,4 .8,1.2 1.9,.1 3.3,1.3|2.5,4.8 3.3,4 3.3,.1 1.2,-2.3",
        ['z'] = ".2,4.5 3,4.5 .4,.3 3.2,.3|.8,2.4 2.5,2.4",
    };

    /// <summary>Letters of the broken hand are kept as characters of their own, this far up.</summary>
    const char Far = '\uE000';

    /// <summary>The same text in broken letters: write it like any other.</summary>
    public static string Gothic(string text) => string.Create(text.Length, text, (to, from) =>
    {
        for (int i = 0; i < from.Length; i++) to[i] = Broken.ContainsKey(from[i]) ? (char)(from[i] + Far) : from[i];
    });

    static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

    /// <summary>The way the pen goes for a letter: points close together, in the letter's own measure.</summary>
    static List<List<Vector2>> Ways(char ch)
    {
        var ways = new List<List<Vector2>>();
        if (ch >= Far) ways.AddRange(Lines(Broken[(char)(ch - Far)]));
        if (ch >= Far) return ways;
        if (!Strokes.TryGetValue(ch, out var all)) all = Strokes.GetValueOrDefault(char.ToUpperInvariant(ch), Strokes['?']);
        foreach (var part in all.Split('|'))
        {
            float[] Numbers(string s) => s.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries).Select(n => float.Parse(n, Plain)).ToArray();
            void Line(params float[] p)
            {
                var way = new List<Vector2>();
                for (int i = 0; i + 3 < p.Length; i += 2)
                {
                    Vector2 a = new(p[i], p[i + 1]), b = new(p[i + 2], p[i + 3]);
                    int n = Math.Max(1, (int)(Vector2.Distance(a, b) * 14));
                    for (int k = 0; k <= n; k++) way.Add(Vector2.Lerp(a, b, k / (float)n));
                }
                ways.Add(way);
            }
            if (part[0] == 'S')
            {
                float x = Numbers(part[1..])[0];
                Line(x, 0, x, Cap);
                Line(x - 0.95f, 0, x + 0.95f, 0);
                Line(x - 0.95f, Cap, x + 0.95f, Cap);
            }
            else if (part[0] == 'O')
            {
                var o = Numbers(part[1..]);
                var way = new List<Vector2>();
                for (int k = 0; k <= 240; k++) way.Add(new(o[0] + MathF.Cos(k * MathF.Tau / 240) * o[2], o[1] + MathF.Sin(k * MathF.Tau / 240) * o[3]));
                ways.Add(way);
            }
            else if (part[0] == 'D')
            {
                var d = Numbers(part[1..]);
                // Half a turn of the pen where it stands.
                ways.Add(Enumerable.Range(0, 9).Select(k => new Vector2(d[0] + (k - 4) * 0.07f, d[1] - (k - 4) * 0.07f)).ToList());
            }
            else if (part[0] == '~')
            {
                var p = Numbers(part[1..]);
                int n = p.Length / 2;
                Vector2 At(int i) { i = Math.Clamp(i, 0, n - 1); return new(p[i * 2], p[i * 2 + 1]); }
                var way = new List<Vector2>();
                for (int i = 0; i < n - 1; i++)
                    for (int k = 0; k <= 26; k++) way.Add(Vector2.CatmullRom(At(i - 1), At(i), At(i + 1), At(i + 2), k / 26f));
                ways.Add(way);
            }
            else Line(Numbers(part));
        }
        return ways;
    }

    /// <summary>Straight strokes from point to point.</summary>
    static IEnumerable<List<Vector2>> Lines(string all) => all.Split('|').Select(part =>
    {
        var p = part.Split(' ').Select(at => at.Split(',')).Select(at => new Vector2(float.Parse(at[0], Plain), float.Parse(at[1], Plain))).ToArray();
        var way = new List<Vector2>();
        for (int i = 0; i + 1 < p.Length; i++)
        {
            int n = Math.Max(1, (int)(Vector2.Distance(p[i], p[i + 1]) * 14));
            for (int k = 0; k <= n; k++) way.Add(Vector2.Lerp(p[i], p[i + 1], k / (float)n));
        }
        return way;
    });

    /// <summary>A letter as the pen leaves it: which pixels have ink, and where they lie from the pen's start.</summary>
    sealed record Glyph(bool[] Has, int W, int H, int X, int Y, int[] Left, int[] Right);

    static readonly Dictionary<(char, int), Glyph> Glyphs = new();
    static readonly object Gate = new();

    /// <summary>How tall the line is above and below what the letters stand on, for capitals this many pixels high.</summary>
    static int Above(int px) => (int)MathF.Ceiling(px * 8.3f / Cap) + 1;
    static int Below(int px) => (int)MathF.Ceiling(px * 3.2f / Cap) + 1;

    static Glyph Written(char ch, int px)
    {
        lock (Gate) if (Glyphs.TryGetValue((ch, px), out var have)) return have;
        const int fine = 4;
        float u = px / Cap;
        var ways = Ways(ch);
        float x0 = ways.Min(w => w.Min(p => p.X)) - 1, x1 = ways.Max(w => w.Max(p => p.X)) + 1;
        int left = (int)MathF.Floor(x0 * u), wide = (int)MathF.Ceiling(x1 * u) - left + 1, above = Above(px), high = above + Below(px);
        var ink = new bool[wide * fine * high * fine];
        // The nib: held slanting, broad one way and thin the other. Small letters are written with a slightly broader one.
        float broad = 1.30f + (px < 16 ? 0.16f : 0), thin = 0.40f + (px < 16 ? 0.14f : 0);
        float slant = 0.56f;
        if (ch >= Far) (broad, thin, slant) = (1.42f + (px < 14 ? 0.06f : 0), 0.30f + (px < 14 ? 0.18f : px < 20 ? 0.10f : 0), 0.74f);
        Vector2 along = new(MathF.Cos(slant), -MathF.Sin(slant)), across = new(along.Y, -along.X);
        float hb = broad * u * fine / 2, ht = thin * u * fine / 2;
        int reach = (int)MathF.Ceiling(hb + ht);
        foreach (var way in ways)
        {
            var last = new Vector2(-99, -99);
            foreach (var p in way)
            {
                var at = new Vector2((p.X * u - left) * fine, (above - p.Y * u) * fine);
                if (Vector2.DistanceSquared(at, last) < 0.16f) continue;
                last = at;
                for (int y = (int)at.Y - reach; y <= at.Y + reach; y++)
                    for (int x = (int)at.X - reach; x <= at.X + reach; x++)
                    {
                        if (x < 0 || y < 0 || x >= wide * fine || y >= high * fine) continue;
                        var d = new Vector2(x + 0.5f, y + 0.5f) - at;
                        if (MathF.Abs(Vector2.Dot(d, along)) <= hb && MathF.Abs(Vector2.Dot(d, across)) <= ht) ink[y * wide * fine + x] = true;
                    }
            }
        }
        var has = new bool[wide * high];
        int[] lefts = new int[high], rights = new int[high];
        Array.Fill(lefts, 999);
        Array.Fill(rights, -999);
        for (int y = 0; y < high; y++)
            for (int x = 0; x < wide; x++)
            {
                int n = 0;
                for (int q = 0; q < fine; q++) for (int r = 0; r < fine; r++) if (ink[(y * fine + q) * wide * fine + x * fine + r]) n++;
                if (n < fine * fine * 0.46f) continue;
                has[y * wide + x] = true;
                lefts[y] = Math.Min(lefts[y], x + left);
                rights[y] = Math.Max(rights[y], x + left);
            }
        var g = new Glyph(has, wide, high, left, -above, lefts, rights);
        lock (Gate) Glyphs[(ch, px)] = g;
        return g;
    }

    static readonly Dictionary<(char, char, int), int> Steps = new();

    /// <summary>
    /// How far the pen moves on from one letter to the next: so that the two come as near each other as any other two,
    /// whatever their shapes (a V tucks in beside an A).
    /// </summary>
    static int Step(char a, char b, int px)
    {
        if (a == ' ') return 0;
        lock (Gate) if (Steps.TryGetValue((a, b, px), out int have)) return have;
        float u = px / Cap;
        var g = Written(a, px);
        int most = g.Right.Max(), gap = Math.Max(1, (int)MathF.Round(u * 0.62f)), step;
        if (b == ' ' || b == 0) step = most + 1 + gap;
        else
        {
            var h = Written(b, px);
            int near = -999;
            for (int y = 0; y < g.H; y++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    int yy = y + dy;
                    if (yy < 0 || yy >= g.H || g.Right[y] < -900 || h.Left[yy] > 900) continue;
                    near = Math.Max(near, g.Right[y] - h.Left[yy]);
                }
            // (Never so far under each other that they'd read as one.)
            step = Math.Max(near + 1 + gap, most + 1 - h.Left.Min() - (int)(u * 1.2f));
        }
        lock (Gate) Steps[(a, b, px)] = step;
        return step;
    }

    static int Space(int px) => (int)MathF.Round(px * 2.5f / Cap);

    /// <summary>Where each letter stands from the start of the text, and how wide it all is.</summary>
    static (int[] X, int Width) Lay(string text, int px)
    {
        var at = new int[text.Length];
        int x = 0;
        for (int i = 0; i < text.Length; i++)
        {
            at[i] = x;
            x += text[i] == ' ' ? Space(px) : Step(text[i], i + 1 < text.Length ? text[i + 1] : '\0', px);
        }
        return (at, Math.Max(0, x - (text.Length > 0 && text[^1] != ' ' ? Math.Max(1, (int)MathF.Round(px / Cap * 0.62f)) : 0)));
    }

    /// <summary>Whether every letter of the text can be written (somebody's name may have others).</summary>
    public static bool Knows(string text) => text.All(ch => ch == ' ' || ch >= Far || Strokes.ContainsKey(ch));

    /// <summary>How wide the text is with capitals this many pixels high.</summary>
    public static int Measure(string text, int px) => Lay(text, px).Width;

    /// <summary>The biggest size (up to most) that fits the text into this width.</summary>
    public static int Fit(string text, int width, int most, int least = 10)
    {
        for (int px = most; px > least; px--) if (Measure(text, px) <= width) return px;
        return least;
    }

    /// <summary>One letter painted: its picture and where its corner lies from the pen's start on the line.</summary>
    static (Canvas Picture, int X, int Y) Painted(char ch, int px, Ink ink)
    {
        var g = Written(ch, px);
        int r = ink.Outline != null ? Math.Max(1, ink.Round) : 0;
        var c = new Canvas(g.W + r * 2, g.H + r * 2);
        bool Has(int x, int y) => x >= 0 && y >= 0 && x < g.W && y < g.H && g.Has[y * g.W + x];
        int above = Above(px);
        Vector3 top = Hex(ink.Top).ToVector3(), bottom = Hex(ink.Bottom).ToVector3();
        for (int y = 0; y < g.H; y++)
            for (int x = 0; x < g.W; x++)
            {
                if (!Has(x, y)) continue;
                float t = Math.Clamp((y - (above - px)) / (float)px, 0, 1);
                var v = Vector3.Lerp(top, bottom, MathF.Floor(t * 6 + ((x + y) % 2 == 0 ? 0.25f : 0.75f)) / 6);
                if (ink.Shine is { } shine && !Has(x, y - 1) || ink.Shine != null && px > 26 && !Has(x - 1, y)) v = Hex(ink.Shine!.Value).ToVector3();
                else if (ink.Shade is { } shade && (!Has(x, y + 1) || px > 26 && !Has(x + 1, y))) v = Hex(shade).ToVector3();
                c.Set(x + r, y + r, new Color(v));
            }
        if (ink.Outline is { } line)
        {
            var dark = Hex(line);
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                {
                    if (c.Has(x, y)) continue;
                    bool near = false;
                    for (int dy = -r; dy <= r && !near; dy++)
                        for (int dx = -r; dx <= r && !near; dx++)
                            near = dx * dx + dy * dy <= r * r + 1 && Has(x - r + dx, y - r + dy);
                    if (near) c.Set(x, y, dark);
                }
        }
        return (c, g.X - r, g.Y - r);
    }

    /// <summary>The whole text as a picture, its letters' line at the given height in it.</summary>
    public static (Canvas Picture, int Line) Paint(string text, int px, Ink ink)
    {
        var (at, width) = Lay(text, px);
        int pad = 4 + ink.Round, above = Above(px) + pad;
        var c = new Canvas(width + pad * 2 + px, above + Below(px) + pad);
        // All the outlines first, so none covers its neighbour.
        for (int pass = ink.Outline != null ? 0 : 1; pass < 2; pass++)
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == ' ') continue;
                var (pic, gx, gy) = Painted(text[i], px, ink);
                var line = ink.Outline is { } o ? Hex(o) : default;
                for (int y = 0; y < pic.H; y++)
                    for (int x = 0; x < pic.W; x++)
                        if (pic.Has(x, y) && (pass == 0) == (ink.Outline != null && pic.Get(x, y) == line)) c.Set(pad + at[i] + gx + x, above + gy + y, pic.Get(x, y));
            }
        return (c, above);
    }

    // ───────────────────────── On the screen ─────────────────────────

    static readonly PaintedCache Pictures = new(420);
    static readonly Dictionary<(char, int, string), (string Key, int X, int Y)> Known = new();

    static (Sprite Picture, int X, int Y) Letter(char ch, int px, Ink ink)
    {
        if (!Known.TryGetValue((ch, px, ink.Name), out var k))
        {
            var (_, x, y) = Painted(ch, px, ink);
            Known[(ch, px, ink.Name)] = k = ($"{ch}{px}{ink.Name}", x, y);
        }
        return (Pictures.TryGet(k.Key, out var s) ? s : Pictures.Keep(Gfx.Device, k.Key, Painted(ch, px, ink).Picture), k.X, k.Y);
    }

    /// <summary>
    /// Writes the text with its line at pos.Y (the letters stand on it), beginning at pos.X. written (0 to 1) stops the pen
    /// part of the way.
    /// </summary>
    public static void Draw(SpriteBatch sb, string text, Vector2 pos, int px, Ink ink, float alpha = 1, float written = 1)
    {
        var (at, _) = Lay(text, px);
        float upTo = written * text.Length;
        for (int i = 0; i < text.Length && i < upTo; i++)
        {
            if (text[i] == ' ') continue;
            var (pic, gx, gy) = Letter(text[i], px, ink);
            float a = alpha * Math.Clamp(upTo - i, 0, 1);
            sb.Draw(pic, new Vector2(MathF.Round(pos.X) + at[i] + gx, MathF.Round(pos.Y) + gy), Color.White * a);
        }
    }

    /// <summary>The same, with the middle of the text at x.</summary>
    public static void Middle(SpriteBatch sb, string text, float x, float line, int px, Ink ink, float alpha = 1, float written = 1) =>
        Draw(sb, text, new Vector2(x - Measure(text, px) / 2, line), px, ink, alpha, written);

    /// <summary>The text with its line at pos.Y, every letter moved, turned and faded by itself.</summary>
    public static void Loose(SpriteBatch sb, string text, Vector2 pos, int px, Ink ink, Func<int, (Vector2 Off, float Turn, float Alpha)> how)
    {
        var (at, _) = Lay(text, px);
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == ' ' || how(i) is not { Alpha: > 0 } h) continue;
            var (pic, gx, gy) = Letter(text[i], px, ink);
            var half = new Vector2(pic.Width / 2, pic.Height / 2);
            sb.Draw(pic, new Vector2(MathF.Round(pos.X + h.Off.X) + at[i] + gx, MathF.Round(pos.Y + h.Off.Y) + gy) + half, null, Color.White * h.Alpha, h.Turn, half, 1, SpriteEffects.None, 0);
        }
    }

    /// <summary>One letter turned and scaled round its own middle, for letters that fly in. Gives how wide it is.</summary>
    public static void Turned(SpriteBatch sb, char ch, Vector2 middle, int px, Ink ink, Color tint, float turn, float scale)
    {
        var (pic, _, _) = Letter(ch, px, ink);
        sb.Draw(pic, middle, null, tint, turn, new Vector2(pic.Width / 2f, Above(px) - px / 2f + Math.Max(1, ink.Round)), scale, SpriteEffects.None, 0);
    }

    /// <summary>Highmeadow --lettering OUT.png [TEXT]: the letters at several sizes, to look at while working on them.</summary>
    public static int Proof(string[] args)
    {
        string path = args.Length > 1 ? args[1] : "letters.png";
        bool gothic = args.Length > 2 && args[2] == "gothic";
        var rows = gothic ? new[] { "Night Slime", "The Hollow King", "Skeleton Archer & Crypt Ghost", "How to fight it, Where, When 42", "ABCDEFGHIJKLM", "NOPQRSTUVWXYZ", "abcdefghijklmnop", "qrstuvwxyz" }.Select(Gothic).ToArray() :
            args.Length > 2 ? new[] { args[2] } : new[] { "The Pumpkin King", "Highmeadow Spring 12", "ABCDEFGHIJKLM", "NOPQRSTUVWXYZ", "abcdefghijklmnop", "qrstuvwxyz 0123456789", "FIGHT! VS & Year 2, 'tis…" };
        var o = new Canvas(1000, 860);
        for (int i = 0; i < o.Px.Length; i++) o.Px[i] = Hex(i % 1000 < 560 ? 0xF0DEB4u : 0x4A6A58u);
        int y = 6;
        foreach (int px in new[] { 11, 14, 18, 24 })
            foreach (var t in rows)
            {
                var (pic, line) = Paint(t, px, Brown);
                o.Blit(pic, 6, y);
                (pic, _) = Paint(t, px, Gold);
                o.Blit(pic, 566, y);
                y += px + 9;
                if (y > 640) break;
            }
        foreach (var (t, x, px) in new[] { ("FIGHT!", 10, 64), ("VS", 320, 90), ("Skyrend", 570, 48) }) { var (pic, line) = Paint(t, px, px > 50 ? BigGold : Cream); o.Blit(pic, x, 830 - line); }
        Art.Scenery.Proof.Save(path, o.W, o.H, o.Px);
        return 0;
    }
}
