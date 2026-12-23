using System.Globalization;

namespace Highmeadow.Audio.Music;

/// <summary>
/// The music of the castles and crypts: dark, slow and frightening, and the only music there is down
/// there. Every piece is written out by hand, for the instruments in DreadVoices.cs. In the castles
/// it's organs, low brass, monks and war drums; in the crypts bells, whispers, bones, a heartbeat, a
/// broken music box and strings that slide and screech. A score is plain text:
/// <code>
/// plan I A A+war B A+war+organ E     the sections in order; + lays others over the first, for as long as it lasts
/// [A]                                a section; the longest of its lines says how long it is, shorter ones go round
/// monks .5>.8: d3+a3 _ f3 _ | ...    an instrument, how loud (from > to), and its notes, bar by bar
/// </code>
/// A bar's slots share the bar evenly. A note starts, _ holds it (over the bar line too), . is
/// silence, % plays the last bar once more, a+b sounds together, ! leans on a note and ~ is soft.
/// </summary>
public static class Dread
{
    public static bool Has(string name) => Scores.ContainsKey(name);

    static readonly Dictionary<string, string> Scores = new()
    {
        // ───────────── The castles ─────────────

        // A bass that keeps going down the same dark stairs, and the monks and the organ above it.
        ["The Throne Is Not Empty"] = """
            plan I A+chant B A+chant+organ+steps C A+chant+organ+steps+high+war E

            [I]
            drone .6: d1+a1 _ _ _ | _ _ _ _ | _ _ _ _
            toll .8: d3 . . . | . . . . | d3~ . . .
            whisper .5: . . c4 _ | _ _ _ . | . . . .
            scrape .4: . . . . | . . a4 _ | _ _ _ _

            [A]
            pedal .8: d2 _ _ _ | c#2 _ _ _ | c2 _ _ _ | b1 _ _ _ | bb1 _ _ _ | a1 _ _ _ | g#1 _ _ _ | a1 _ _ _

            [chant]
            monks .55>.8: d3+a3 _ _ f3+a3 | e3+a3 _ _ _ | f3+a3 _ _ c3+a3 | d3+g#3 _ _ _ | d3+bb3 _ a3 f3 | d3+a3 _ _ _ | d3+b3 _ f3 d3 | c#3+g3 _ _ _

            [organ]
            organ .55>.85: a3+d4+f4 _ _ _ | g3+c#4+e4 _ _ _ | a3+c4+f4 _ _ _ | g#3+d4+f4 _ _ _ | bb3+d4+f4 _ _ _ | a3+d4+f4 _ _ _ | b3+d4+f4 _ _ _ | bb3+c#4+g4 _ a3+c#4+g4 _

            [steps]
            wardrum .6: d2! . . . | . . d2~ d2~

            [high]
            ghost .55>.8: d5 _ _ f5 | e5 _ _ _ | f5 _ a5 _ | g#5 _ _ _ | bb5 _ a5 f5 | d5 _ _ _ | f5 _ e5 d5 | c#5 _ _ _

            [war]
            army .7: d2! . . . d2 . d2~ d2~
            brass .6: . . . . | . . . . | . . . . | . . f2 f#2 | bb2! _ _ _ | . . . . | . . g#2 _ | a2! _ _ _

            [B]
            drone .7: eb1+bb1 _ _ _ | _ _ _ _ | d1+a1 _ _ _ | _ _ _ _ | eb1+bb1 _ _ _ | g#1+d2 _ _ _
            heart .8: d1 . d1 .
            gather .35>.6: . . . . | g4 _ _ _ | _ _ . . | . . . . | . . a4 _ | _ _ _ _
            brass .5: eb2 _ _ _ | _ _ . . | d2 _ _ _ | _ _ . . | eb2 _ gb2 _ | f2 _ e2 _
            toll .6: . . . . | . . . . | d3 . . . | . . . . | . . . . | g#2 . . .

            [C]
            drone .6: a1+bb1 _ _ _ | _ _ _ _
            climb .7: a4 _ _ _ | _ _ _ .
            army .5>1: a1 . a1 . a1 . a1 . | a1 a1 a1 a1 a1 a1 a1! .

            [E]
            pedal .9: d2 _ _ _ | _ _ _ _ | . . . .
            organ .9: d3+a3+eb4+a4 _ _ _ | _ _ . . | . . . .
            army .9: d2! . . . | . . . . | . . . .
            toll .8: d3 . . . | . . d3~ . | . . . .
            sink .4: . . . . | . a4 _ _ | _ _ . .
            """,

        // The guard is still marching, though there's nothing left inside the armour.
        ["March of the Hollow Guard"] = """
            plan I A A+iron B A+iron+call C A+iron+call+storm E

            [I]
            army .35>.6: c2! . . c2~ c2 . c2~ c2~ | c2! . . c2~ c2 . c2 c2
            anvil .3: . . . . f5 . . . | . . . . f5 . . .
            drone .5: c1+g1 _ _ _ | _ _ _ _

            [A]
            army .75: c2! . . c2~ c2 . c2~ c2~ | c2! . . c2~ c2 . c2 c2
            basses .8: c2 _ _ db2 c2 _ _ _ | c2 _ _ gb2 f2 _ db2 _ | c2 _ _ db2 c2 _ bb1 _ | ab1 _ g1 _ _ _ _ _
            monks .55>.7: c3+g3 _ _ _ db3+ab3 _ c3+g3 _ | _ _ _ _ gb3+db4 _ f3+c4 _ | c3+g3 _ _ _ eb3+bb3 _ db3+ab3 _ | c3+ab3 _ b2+g3 _ _ _ _ _

            [iron]
            anvil .55: . . . . f5 . . . | . . . . f5 . . e5~
            brass .7: . . . . . . c3 db3 | eb3 _ _ _ db3 _ c3 _ | . . . . . . c3 eb3 | gb3! _ f3 _ db3 _ c3 _

            [call]
            horns .7: g3 _ _ _ ab3 _ g3 _ | _ _ . . db4 _ c4 _ | g3 _ _ _ bb3 _ ab3 _ | f3 _ g3 _ _ _ _ _

            [storm]
            shiver .3>.6: g5 _ _ _ | _ _ _ _ | ab5 _ _ _ | g5 _ _ _
            timpani .7: c2 . . . | . . . . | c2 . . . | ab1 . g1 g1 g1 g1 g1 g1

            [B]
            toll .8: c3 . . . | . . . . | gb2 . . . | . . . . | c3 . . . | . . . .
            monks .7: c3 _ db3 _ | eb3 _ db3 c3 | b2 _ c3 _ | _ _ . . | c3 _ eb3 _ | f3 gb3 f3 _
            drone .55: c1+g1 _ _ _ | _ _ _ _ | gb1+c2 _ _ _ | _ _ _ _ | c1+g1 _ _ _ | db1+ab1 _ _ _
            whisper .5: . . . . | . . c4 _ | . . . . | . c4 _ _ | . . . . | . . . .
            anvil .3: . . . . | . . . d5 | . . . . | . . . . | . . f5 . | . . . .

            [C]
            swell .8: c2+g2 _ _ _ | _ _ _ _ | db2+ab2 _ _ _ | _ _ _ .
            climb .55: . . . . | . . . . | g4 _ _ _ | _ _ _ .
            army .4>1: c2 . . . | c2 . . . | c2 . c2 . | c2 c2 c2 c2 c2 c2 c2! .

            [E]
            army .9>.3: c2! . . c2~ c2 . c2~ c2~ | c2! . . c2~ c2 . . . | c2 . . . . . . . | c2~ . . . . . . .
            basses .8>.4: c2 _ _ db2 c2 _ _ _ | _ _ _ _ _ _ _ _ | . . . . . . . . | . . . . . . . .
            anvil .5>.2: . . . . f5 . . . | . . . . f5 . . . | . . . . f5 . . . | . . . . . . . .
            toll .6: . . . . | . . . . | . . . . | c3 . . .
            """,

        // The dead king has his evensong. They sing it alone, and then the organ comes in, wrong.
        ["Vespers for a Dead King"] = """
            plan I A B A2 C B2 E

            [I]
            toll .9: f#2 . . . | . . . . | f#2 . . .
            drone .4: . . . . | f#1+c#2 _ _ _ | _ _ _ _

            [A]
            monks .75: f#3 _ g3 f#3 | e3 f#3 _ _ | a3 _ g3 f#3 | g3 _ f#3 _ | f#3 _ e3 d3 | e3 f#3 g3 _ | f#3 _ e3 g3 | f#3 _ _ .
            drone .35: f#1+c#2 _ _ _ | _ _ _ _ | _ _ _ _ | _ _ _ _ | _ _ _ _ | _ _ _ _ | _ _ _ _ | _ _ _ _
            toll .5: . . . . | . . . . | . . . . | . . . . | . . . . | . . . . | . . . . | . . f#2 .

            [B]
            organ .9: f#3+c4+g4 _ _ _ | _ _ _ . | e3+bb3+f#4 _ _ _ | d#3+a3+f#4+c5 _ _ .
            pedal .9: f#1 _ _ _ | _ _ _ . | c2 _ _ _ | b1 _ _ .
            wardrum .9: f#1! . . . | . . . . | f#1! . . . | . . . f#1
            scatter .4: . . . . | c5 _ _ _ | . . . . | . . . .

            [A2]
            monks .8: f#2+f#3 _ g2+g3 f#2+f#3 | e2+e3 f#2+f#3 _ _ | a2+a3 _ g2+g3 f#2+f#3 | c3+g3 _ b2+f#3 _ | f#2+f#3 _ e2+e3 d2+d3 | e2+e3 f#2+f#3 g2+g3 _ | f#2+f#3 _ e2+e3 g2+g3 | f#2+f#3 _ _ .
            ghost .5>.8: . . . . | . . c#5 _ | . . . . | . . g5 f#5 | . . . . | . . b4 c5 | . . c#5 _ | _ _ _ .
            pedal .6: f#1 _ _ _ | _ _ _ _ | d2 _ _ _ | c2 _ b1 _ | f#1 _ _ _ | e1 _ g1 _ | f#1 _ _ _ | _ _ _ .
            heart .6: f#1 . f#1 .

            [C]
            whisper .7: c4 _ _ _ | _ _ . . | . . . . | c4 _ _ _
            drone .7: c1+f#1 _ _ _ | _ _ _ _ | _ _ _ _ | _ _ _ _
            gather .3>.6: . . . . | f#4 _ _ _ | _ _ . . | c5 _ _ _
            knock .7: . . . . | . . . . | c3 . c3 . . . . . | . . . . . . . .

            [B2]
            organ .75>1: f#3+a3+c#4 _ _ _ | g3+b3+d4 _ _ _ | f#3+a3+c#4+f#4 _ g3+c#4+e4+g4 _ | a3+c4+d#4+f#4 _ _ _ | g3+b3+d4+g4 _ _ _ | f#3+c4+e4+a#4 _ _ _
            pedal .9: f#1 _ _ _ | g1 _ _ _ | f#1 _ e1 _ | d#1 _ _ _ | g1 _ _ _ | c2 _ c1 _
            monks .8: c#4 _ b3 a3 | d4 _ b3 g3 | c#4 _ e4 _ | d#4 _ c4 _ | d4 _ b3 _ | c4 _ a#3 _
            army .6>.9: f#1! . . . | . . . . | f#1! . . . | . . f#1 f#1 | g1! . . . | c2! c2 c2 c2
            climb .5: . . . . | . . . . | . . . . | . . . . | . . . . | f#4 _ _ _

            [E]
            toll .9>.5: f#2 . . . | . . . . | f#2 . . .
            monks .6>.4: f#2+c#3 _ _ _ | _ _ _ _ | _ _ . .
            drone .4: f#1 _ _ _ | _ _ _ _ | _ _ . .
            """,

        // Riders, a long way off, and coming nearer.
        ["Black Banners"] = """
            plan I A A+ride B A+ride+horn A3+ride+horn+fire C E

            [I]
            wardrum .4>.7: a1! . a1~ . a1 . a1~ a1~ | a1! . a1~ . a1 . a1 a1
            swell .6: a1+e2 _ _ _ | _ _ _ .

            [A]
            spiccato .65>.75: a2! a2 c3 a2 bb2 a2 e2 a2 | a2! a2 c3 a2 d3 c3 bb2 a2 | a2! a2 c3 a2 eb3 d3 c3 a2 | bb2! a2 g2 a2 bb2 g2 e2 g#2
            basses .7: a1 _ _ _ | _ _ _ _ | eb2 _ d2 _ | bb1 _ e2 _

            [ride]
            wardrum .7: a1! . a1~ . a1 . a1~ a1~ | a1! . a1~ . a1 . a1 a1
            monks .65: a2+e3 _ _ _ | bb2+f3 _ a2+e3 _ | c3+a3 _ bb2+g3 _ | bb2+f3 _ b2+e3 _

            [horn]
            horns .8: . . e3 f3 | e3 _ _ a3 | c4 _ bb3 a3 | bb3 _ g#3 _
            timpani .6: a1 . . . | . . . . | a1 . . . | e2 . e2 e2

            [fire]
            shiver .35>.55: e5 _ _ _ | f5 _ e5 _ | a5 _ g5 _ | f5 _ e5 _
            brass .75: a2! _ _ . | . . . . | eb3! _ d3 _ | bb2 _ e3! _

            [A3]
            spiccato .8>.95: a2! a2 c3 a2 bb2 a2 e3 a2 | a2! a2 c3 a2 f3 e3 d3 c3 | a2! a2 c3 a2 eb3 d3 c3 a2 | bb2! c3 d3 f3 e3 d3 b2 g#2 | a2! a2 c3 a2 bb2 a2 e3 a2 | a2! a2 e3 a2 f3 e3 d3 c3 | eb3! eb3 gb3 eb3 d3 d3 f3 d3 | bb2! bb2 d3 bb2 e3 e3 g#3 b3
            basses .8: a1 _ _ _ | _ _ _ _ | eb2 _ d2 _ | bb1 _ e2 _ | a1 _ _ _ | _ _ _ _ | eb2 _ d2 _ | bb1 _ e2 _

            [B]
            drone .7: bb1+e2 _ _ _ | _ _ _ _ | a1+e2 _ _ _ | _ _ _ _ | bb1+e2 _ _ _ | _ _ _ _
            monks .6: bb2 _ a2 _ | g2 a2 _ _ | c3 _ bb2 _ | a2 _ _ _ | bb2 _ d3 _ | e3 _ _ _
            wardrum .4: a1 . . . | . . . . | a1 . . . | . . . . | a1 . . . | . . a1 a1
            ghost .5: . . . . | . . . e5 | f5 _ e5 _ | . . . . | . . bb5 _ | a5 _ g#5 _

            [C]
            climb .7: e4 _ _ _ | _ _ _ .
            army .4>1: a1 . a1 . a1 . a1 . | a1 a1 a1 a1 a1 a1 a1! .
            swell .8: e2+b2 _ _ _ | _ _ _ .

            [E]
            army 1: a1! . . . | . . . . | . . . .
            brass 1: a1+e2+bb2 _ _ _ | _ . . . | . . . .
            organ .8: a3+e4+bb4 _ _ _ | _ . . . | . . . .
            toll .6: . . . . | a2 . . . | . . a2~ .
            whisper .4: . . . . | . . c4 _ | _ . . .
            """,

        // Behind the last door somebody is playing the organ, faster and faster.
        ["The Last Door"] = """
            plan I A A+mass B A2+mass+peal C A2+mass+peal+roar E

            [I]
            knock .9: c3! . c3! . c3! . . . | . . . . . . . . | c3! . c3! . c3! . . .
            drone .5: . . . . | g1+d2 _ _ _ | _ _ _ _
            scrape .5: . . . . | . f#4 _ _ | _ _ . .

            [A]
            organ .5>.65: g3 bb3 d4 g4 d4 bb3 g3 bb3 eb4 bb3 g3 eb3 | f#3 a3 c4 eb4 c4 a3 f#3 a3 d4 a3 f#3 d3 | f3 bb3 d4 f4 d4 bb3 e3 g3 c#4 e4 c#4 g3 | eb3 g3 c4 eb4 c4 g3 d3 f#3 a3 c4 a3 f#3
            pedal .75: g1 _ eb2 _ | c2 _ d2 _ | bb1 _ c#2 _ | c2 _ d2 _

            [mass]
            monks .7: g3 _ _ _ | f#3 _ a3 _ | bb3 _ g3 _ | g3 _ f#3 _
            wardrum .6: g1! . . . | . . g1 . | g1! . . . | . . g1 g1

            [peal]
            toll .5: g3 . . . | . . . . | c#3 . . . | . . . .
            horns .65: g3 _ _ bb3 | a3 _ _ d4 | f4 _ e4 _ | eb4 _ d4 _

            [roar]
            swell .8: g2+d3 _ _ _ | _ _ _ . | bb2+e3 _ _ _ | d3+f#3 _ _ .
            army .8: g1! . . g1 g1 . g1 . | g1! . . g1 g1 . g1 g1
            shiver .45: d6 _ _ _ | eb6 _ d6 _ | f6 _ e6 _ | eb6 _ d6 _

            [A2]
            organ .7>.9: g3 bb3 d4 g4 bb4 g4 g3 c4 eb4 g4 c5 g4 | f#3 a3 c4 eb4 a4 eb4 f#3 a3 d4 f#4 a4 d4 | f3 bb3 d4 f4 bb4 f4 e3 g3 c#4 e4 bb4 e4 | eb3 g3 c4 eb4 g4 c4 d3 f#3 a3 c4 f#4 c4
            pedal .85: g1 _ eb2 _ | c2 _ d2 _ | bb1 _ c#2 _ | c2 _ d2 _

            [B]
            drone .6: c#2+g2 _ _ _ | _ _ _ _ | c2+f#2 _ _ _ | _ _ _ _
            ghost .6: g5 _ f5 e5 | c#5 _ _ _ | f#5 _ e5 eb5 | c5 _ _ _
            heart .7: g1 . g1 .
            whisper .5: . . . . | . . c4 _ | _ . . . | . c4 _ _

            [C]
            organ .5>1: d3+f#3 _ _ _ | d3+f#3+a3 _ _ _ | d3+f#3+a3+c4 _ _ _ | d3+f#3+a3+c4+eb4 _ _ .
            army .3>.9: d2 . . . | d2 . d2 . | d2 d2 d2 d2 | d2 d2 d2 d2 d2 d2 d2! .
            climb .5: . . . . | . . . . | a4 _ _ _ | _ _ _ .

            [E]
            organ 1: g3+bb3+d4+g4 _ _ _ | f#3+a3+c4+eb4+a4 _ _ _ | g2+d3+g3+c#4+g4 _ _ _ | _ _ . .
            pedal 1: g1 _ _ _ | g1 _ _ _ | g1 _ _ _ | _ _ . .
            army .9: g1! . . . | . . . . | g1! . . . | . . . .
            knock .9: . . . . | . . . . | . . . . | . . . . . c3! . .
            """,

        // ───────────── The crypts ─────────────

        // Hardly any notes in it at all. Something is breathing in there, and it isn't you.
        ["What the Walls Remember"] = """
            plan I A B A2 C B2 E

            [I]
            drone .6: c#1+g#1 _ _ _ | _ _ _ _ | _ _ _ _
            whisper .4: . . . . | c4 _ _ . | . . . .
            heart .5: . . . . | . . . . | c#1 . . .

            [A]
            drone .65: c#1+d1 _ _ _ | _ _ _ _ | _ _ _ _ | _ _ _ _ | c1+g1 _ _ _ | _ _ _ _
            heart .6>.75: c#1 . c#1 .
            whisper .6: . . c4 _ | _ . . . | . . . . | . a3 _ _ | . . . . | . . c4 _
            scrape .5: . . . . | . . e5 _ | _ _ . . | . . . . | . bb4 _ _ | _ . . .
            piano .5: . . . . | . . . . | c#2+d2 . . . | . . . . | . . . . | . . . g1+g#1

            [B]
            gather .3>.6: g4 _ _ _ | _ _ . . | . . . . | d5 _ _ _ | _ _ . .
            drone .6: g1+c#2 _ _ _ | _ _ _ _ | _ _ _ _ | g#1+d2 _ _ _ | _ _ _ _
            monks .6: . . . . | . . c#3+d3 _ | _ _ _ . | . . . . | d3+eb3+g#3 _ _ _
            wardrum .8: . . . . | . . c#2 . | . . . . | . . . . | d2 . . .

            [A2]
            drone .7: c#1+g1 _ _ _ | _ _ _ _ | d1+g#1 _ _ _ | _ _ _ _ | c#1+g1 _ _ _ | _ _ _ _
            ghost .6: g#4 _ a4 _ | g4 _ _ _ | . . . . | g#4 _ c5 _ | b4 _ _ _ | bb4 _ g4 _
            heart .7: c#1 . c#1 .
            whisper .6: . . . . | . . . . | c4 _ _ . | . . . . | . . . . | . c4 _ _
            piano .5: . . c#1+c1 . | . . . . | . . . . | . . . . | . . d2+eb2 . | . . . .

            [C]
            shiver .2>.7: c#5 _ _ _ | _ _ _ _ | _ _ _ _ | _ _ _ .
            heart .6>1: c#1 . c#1 . | c#1 . c#1 . | c#1 c#1 c#1 c#1 | c#1 c#1 c#1 .
            swell .8: . . . . | . . . . | c#2+g2 _ _ _ | _ _ _ .
            whisper .5>.9: c4 _ _ _ | _ _ _ _ | _ _ _ _ | _ _ _ .

            [B2]
            army .9: c#2! . . . | . . . . | . . . . | d2! . . . | . . . .
            sink .6: g5 _ _ _ | _ _ . . | . . . . | a5 _ _ _ | _ _ . .
            drone .7: c#1+d1 _ _ _ | _ _ _ _ | _ _ _ _ | c1+c#1 _ _ _ | _ _ _ _
            monks .7: . . . . | . . c#3+g3 _ | _ _ _ . | . . . . | . . d3+g#3 _

            [E]
            drone .6: c#1+g#1 _ _ _ | _ _ _ _ | _ _ . .
            heart .6>.3: c#1 . . . | c#1 . . . | . . . .
            whisper .3: . . . . | . . c4 _ | _ . . .
            """,

        // A bell under the ground, and what it wakes.
        ["Nine Fathoms Under Stone"] = """
            plan I A A+low B A+low+cry C A+low+cry+deep E

            [I]
            toll 1: e2 . . . | . . . . | e2 . . .
            drone .45: . . . . | e1+b1 _ _ _ | _ _ _ _

            [A]
            toll .8: e2 . . . | . . . . | f2 . . . | . . . .
            drone .55: e1+b1 _ _ _ | _ _ _ _ | f1+b1 _ _ _ | _ _ _ _
            monks .6: e3+bb3 _ _ _ | d3+g#3 _ e3+bb3 _ | f3+b3 _ _ _ | e3+bb3 _ d#3+a3 _

            [low]
            basses .7: . . e2 f2 | g2 _ f2 e2 | . . f2 g2 | bb2 _ a2 g#2
            wardrum .6: e1! . . . | . . . e1~

            [cry]
            ghost .65: b5 _ _ _ | bb5 _ g5 _ | . . . . | a5 g#5 e5 _
            scrape .35: . . . . | . . . . | b4 _ _ _ | _ . . .

            [deep]
            brass .7: e2 _ _ _ | _ _ bb1 _ | b1 _ _ _ | f2 _ e2 _
            organ .55: e3+g3+bb3 _ _ _ | d3+f3+g#3 _ e3+g3+bb3 _ | f3+g#3+b3 _ _ _ | e3+g3+c#4 _ d#3+a3+c4 _
            army .6: e1! . . . e1 . . . | . . . . e1 . e1 e1

            [B]
            drip .5: b5 . . . . . f5 . | . . . . . . . . | . . e6 . . . . . | . . . . . bb5 . .
            drone .6: e1+f1 _ _ _ | _ _ _ _ | _ _ _ _ | _ _ _ _
            gather .25>.5: . . . . | b4 _ _ _ | _ _ . . | . . . .
            heart .7: . . . . | e1 . . . | e1 . . . | e1 . e1 .
            whisper .5: . . . . | . . . . | . . c4 _ | _ _ . .

            [C]
            toll .9: e2 . . e2 | . . e2 . | . e2 . e2 | e2 e2 e2 .
            shiver .3>.7: bb4 _ _ _ | _ _ _ _ | b4 _ _ _ | _ _ _ .
            army .4>1: e1 . . . | e1 . . . | e1 . e1 . | e1 e1 e1! .
            monks .5>.8: e3+f3 _ _ _ | _ _ _ _ | e3+f3+bb3 _ _ _ | _ _ _ .

            [E]
            toll 1>.5: e2 . . . | . . . . | e2 . . . | . . . .
            drone .5: e1+b1 _ _ _ | _ _ _ _ | _ _ _ _ | . . . .
            sink .35: . . . . | . e5 _ _ | _ _ . . | . . . .
            """,

        // The ones in the ossuary have been wanting to dance for a while.
        ["Waltz for Nobody Living"] = """
            plan I A A+tune B A+tune+more C A+tune+more+all E

            [I]
            bones .5: g4 . . bb4 . . | g4 . . f#4 . . | g4 . . bb4 . . | c#5 . . c5 . .
            pizz .6: g2 . . | c#2 . . | g2 . . | d2 . .

            [A]
            pizz .7: g2 bb3+d4 bb3+d4 | eb2 g3+c4 g3+c4 | c#2 g3+bb3 g3+bb3 | d2 f#3+c4 f#3+c4 | g2 bb3+d4 bb3+d4 | ab2 c4+eb4 c4+eb4 | c#2 g3+bb3+e4 g3+bb3+e4 | d2 f#3+c4 .

            [tune]
            bones .75: g4 . bb4 . d5 . | eb5 . d5 c5 g4 . | bb4 . g4 . e4 . | f#4 . a4 c5 eb5 . | d5 . bb4 . g4 . | ab4 . c5 eb5 ab5 . | g5 . e5 . c#5 . | d5 . c5 a4 f#4 .
            drone .35: g1+d2 _ _ | eb2 _ _ | c#2 _ _ | d2 _ _ | g1+d2 _ _ | ab1 _ _ | c#2 _ _ | d2 _ _

            [more]
            ghost .6: d5 _ _ | c5 _ _ | bb4 _ c#5 | c5 _ _ | bb4 _ d5 | eb5 _ _ | e5 _ _ | d5 _ _
            wardrum .5: g1 . . | . . . | g1 . . | . . g1~

            [all]
            monks .65: g3+d4 _ _ | g3+c4 _ _ | g3+bb3 _ _ | f#3+c4 _ _ | g3+d4 _ _ | ab3+eb4 _ _ | g3+c#4 _ _ | f#3+c4 _ _
            organ .45: g3+bb3+d4 _ _ | g3+c4+eb4 _ _ | g3+bb3+c#4 _ _ | f#3+a3+c4 _ _ | g3+bb3+d4 _ _ | ab3+c4+eb4 _ _ | g3+c#4+e4 _ _ | f#3+c4+d4 _ _
            anvil .35: . g5 . | . g5 .

            [B]
            fiddle .75: g3 _ _ _ g#3 _ | a3 _ c4 _ eb4 _ | d4 _ _ _ _ _ | c#4 _ c4 _ bb3 _ | a3 _ _ _ bb3 _ | c4 _ eb4 _ gb4 _ | f4 _ _ _ e4 _ | eb4 _ d4 _ _ _
            drone .5: g1+c#2 _ _ | _ _ _ | _ _ _ | _ _ _ | f#1+c2 _ _ | _ _ _ | _ _ _ | d1+a1 _ _
            whisper .4: . . . | . . . | . c4 _ | _ . . | . . . | . . . | . c4 _ | _ _ .
            bones .4: . . . . . . | . . . . . . | . . d6 d6 d6 . | . . . . . . | . . . . . . | . . . . . . | . . c6 c6 c6 . | . . . . . .

            [C]
            bones .4>.9: d5 eb5 d5 eb5 d5 eb5 | d5 eb5 d5 eb5 d5 eb5 | f#5 g5 f#5 g5 f#5 g5 | a5 bb5 a5 bb5 c6! .
            climb .5: d4 _ _ | _ _ _ | _ _ _ | _ _ .
            army .3>.9: d2 . . | d2 . . | d2 d2 d2 | d2 d2 d2 d2 d2! .

            [E]
            bones .7>.4: g4 . bb4 . d5 . | eb5 . . . . . | c#5 . . . . . | . . . . g3 g3
            pizz .7: g2 bb3+d4 bb3+d4 | eb2 g3+c4 . | c#2 . . | . . g1
            sink .4: . . . | . . . | g5 _ _ | _ . .
            """,

        // A child's tune, coming up through the boards. The box has been broken for a hundred years.
        ["Lullaby Under the Floor"] = """
            plan I A A+under B A2+under C A+under+more E

            [I]
            box .5: a5 . . | . . . | . . . | a5 . g#5
            drone .35: . . . | a1+e2 _ _ | _ _ _ | _ _ _

            [A]
            box .7: a5 _ e5 | c6 _ b5 | a5 _ f5 | e5 _ _ | d5 _ f5 | a5 _ g#5 | b5 _ g#5 | bb5 _ _
            drone .4: a1+e2 _ _ | _ _ _ | f1+c2 _ _ | _ _ _ | d1+a1 _ _ | _ _ _ | e1+b1 _ _ | e1+bb1 _ _

            [under]
            piano .45: a1+bb1 . . | . . . | . . . | . . e1 | d1+eb1 . . | . . . | . . . | e1+f1 . .
            whisper .4: . . . | . . . | . c4 _ | _ _ . | . . . | . . . | . . . | c4 _ _
            shiver .2>.4: . . . | . . . | a5 _ _ | _ _ _ | . . . | . . . | g#5 _ _ | _ _ .

            [more]
            ghost .6: a4 _ _ | e5 _ _ | f5 _ e5 | c5 _ _ | d5 _ _ | f5 _ e5 | d5 _ b4 | bb4 _ _
            heart .7: a1 . .
            monks .5: a2+e3 _ _ | _ _ _ | a2+f3 _ _ | _ _ _ | a2+d3 _ _ | _ _ _ | g#2+d3 _ _ | bb2+e3 _ _

            [A2]
            box .7: a5 _ e5 | c6 _ b5 | bb5 _ f5 | eb5 _ _ | d5 _ f5 | . . g#5 | . . . | b5 b5 b5
            drone .5: a1+eb2 _ _ | _ _ _ | f1+b1 _ _ | _ _ _ | d1+g#1 _ _ | _ _ _ | e1+bb1 _ _ | _ _ _

            [B]
            drone .6: a1+bb1 _ _ | _ _ _ | _ _ _ | _ _ _ | _ _ _ | _ _ _
            scrape .5: . . . | d#5 _ _ | _ _ . | . . . | . a4 _ | _ _ .
            steps .6: a2 . . | . . . | a2 . . | . . . | a2 . . | a2 . .
            fiddle .5: . . . | . . . | e4 _ _ | f4 _ e4 | eb4 _ _ | _ _ .

            [C]
            box .8: e6 e6 e6 | . . . | . . . | . . .
            scatter .6: . . . | a5 _ _ | _ _ . | . . .
            army .9: . . . | a1! . . | . . . | . . .
            piano .7: . . . | a0+bb0+b0 . . | . . . | . . .

            [E]
            box .6>.35: a5 _ e5 | c6 _ b5 | a5 _ . | . . . | g#5 . .
            drone .4: a1+e2 _ _ | _ _ _ | _ _ _ | _ _ _ | _ . .
            """,

        // Eight legs, and it knows you're here.
        ["The Widow's Thread"] = """
            plan I A A+silk B A+silk+eyes C A2+silk+eyes E

            [I]
            pizz .4: b4 . c5 . . . b4 . | . . . . f5 . . . | b4 c5 b4 . . . . . | . . . . . . . .
            scrape .4: . . . . | . . . . | . f#5 _ _ | _ _ . .
            drone .35: b1+f#2 _ _ _ | _ _ _ _ | _ _ _ _ | _ _ _ _

            [A]
            pizz .6: b2 . b3 c4 . b3 . f3 . b3 . c4 b3 . a#3 . | b2 . b3 c4 . d4 . f4 . e4 . c4 b3 . f3 . | b2 . b3 c4 . b3 . f3 . b3 . c4 b3 . a#3 . | g2 . g3 a#3 . c#4 . e4 f#2 . a#3 c4 e4 . f#4 .
            drone .4: b1+f#2 _ _ _ | _ _ _ _ | b1+f2 _ _ _ | g1+c#2 _ f#1+c2 _

            [silk]
            fiddle .6: . . f#4 g4 | f#4 _ e4 d4 | . . f4 f#4 | c#4 _ c4 _
            shiver .25>.4: f#5 _ _ _ | _ _ _ _ | f5 _ _ _ | g5 _ f#5 _

            [eyes]
            bones .45: . . . . b5 . b5 c6 . . . . . . . . | . . . . . . . . f6 f6 . f6 . . . . | . . b5 c6 b5 . . . . . . . . . . . | . . . . . . . . f#6 f#6 f#6 f#6 . . . .
            heart .6: b1 . b1 .
            monks .5: b2+f#3 _ _ _ | _ _ _ _ | b2+f3 _ _ _ | g2+c#3 _ f#2+c3 _

            [B]
            scrape .6: c5 _ _ _ | _ . . . | . . . . | f#5 _ _ _ | _ . . .
            drone .6: c1+f#1 _ _ _ | _ _ _ _ | _ _ _ _ | _ _ _ _ | _ _ _ _
            pizz .45: . . . . . . . . | . . . . b4 c5 b4 c5 | . . . . . . . . | . . . . . . . . | f5 f#5 f5 f#5 b5 . . .
            whisper .5: . . . . | . . . . | c5 _ _ . | . . . . | . . . .

            [C]
            pizz .3>.9: b3 c4 b3 c4 b3 c4 b3 c4 | d4 eb4 d4 eb4 d4 eb4 d4 eb4 | f4 f#4 f4 f#4 f4 f#4 f4 f#4 | a4 bb4 a4 bb4 b4! . . .
            climb .5: b4 _ _ _ | _ _ _ _ | _ _ _ _ | _ _ . .
            wardrum .3>.8: f#1 . . . | f#1 . . . | f#1 . f#1 . | f#1 f#1 f#1! .

            [A2]
            pizz .75: b2 . b3 c4 . b3 . f3 . b3 . c4 b3 . a#3 . | b2 . b3 c4 . d4 . f4 . e4 . c4 b3 . f3 . | c3 . c4 c#4 . c4 . f#3 . c4 . c#4 c4 . b3 . | g2 . g3 a#3 . c#4 . e4 f#2 . a#3 c4 e4 . f#4 . | b2 . b3 c4 . b3 . f3 . b3 . c4 b3 . a#3 . | b2 . b3 c4 . d4 . f4 . e4 . c4 b3 . f3 . | c3 . c4 c#4 . c4 . f#3 . c4 . c#4 c4 . b3 . | g2 . g3 a#3 . c#4 . e4 f#2 . a#3 c4 e4 . f#4 .
            basses .6: b1 _ _ _ | _ _ _ _ | c2 _ _ _ | g1 _ f#1 _ | b1 _ _ _ | _ _ _ _ | c2 _ _ _ | g1 _ f#1 _
            wardrum .6: b1! . . . | . . b1~ .

            [E]
            pizz .6>.3: b2 . b3 c4 . b3 . . | . . f5 . . . . . | . . . . . . b4 c5 | b4 . . . . . . .
            scatter .4: . . . . | . f#5 _ _ | . . . . | . . . .
            drone .4: b1+f#2 _ _ _ | _ _ _ _ | _ _ _ _ | . . . .
            """,

        // ───────────── Anywhere under old stone ─────────────

        // Up one step. Listen. Up another.
        ["Something on the Stairs"] = """
            plan I A A+creep B A2+creep C D A2+creep+run E

            [I]
            steps .3>.4: f2 . . . . . . . | . . . . f2 . . . | . . . . . . . .
            drone .4: f1+c2 _ _ _ | _ _ _ _ | _ _ _ _

            [A]
            steps .5>.7: f2 . . . f2 . . . | f2 . . . . . . . | f2 . . . f2 . . . | . . . . f2 . . .
            basses .5: f2 _ _ _ _ _ gb2 _ | f2 _ _ _ _ _ _ _ | f2 _ _ _ ab2 _ g2 _ | gb2 _ _ _ f2 _ _ _
            drone .4: f1+c2 _ _ _ | _ _ _ _ | f1+b1 _ _ _ | _ _ _ _

            [creep]
            pizz .5: . . c4 . . . db4 . | . . . . d4 . eb4 . | . . e4 . . . f4 . | . . gb4 . . . . .
            clarinet .5: . . . . | c4 _ db4 _ | . . . . | e4 _ eb4 _
            whisper .4: . . . . | . . . . | . . . . | . . c4 _

            [run]
            heart .7: f1 . f1 .
            brass .6: . . . . | f2 _ gb2 _ | . . . . | b2 _ bb2 _
            monks .6: f3+c4 _ _ _ | gb3+db4 _ _ _ | f3+b3 _ _ _ | e3+bb3 _ _ _

            [B]
            steps .7: f2 . . . . . . . | . . . . . . . . | . . . . . . . . | . . . . . . f2 f2
            scrape .5: . . . . | . b4 _ _ | _ _ . . | . . . .
            ghost .5: . . . . | . . . . | . . c5 _ | db5 _ _ .
            drone .5: f1+gb1 _ _ _ | _ _ _ _ | _ _ _ _ | _ _ _ _

            [A2]
            steps .6>.9: f2 . f2 . f2 . f2 . | f2 . f2 . f2 . . . | f2 . f2 . f2 . f2 . | f2 f2 f2 f2 f2 . . .
            basses .7: f2 _ gb2 _ f2 _ ab2 _ | g2 _ gb2 _ f2 _ _ _ | f2 _ ab2 _ g2 _ b2 _ | bb2 _ a2 _ ab2 _ g2 _
            drone .5: f1+c2 _ _ _ | _ _ _ _ | f1+b1 _ _ _ | _ _ _ _

            [C]
            climb .8: f4 _ _ _ | _ _ _ _ | _ _ _ .
            army .3>1: f1 . f1 . f1 . f1 . | f1 f1 f1 f1 f1 f1 f1 f1 | f1 f1 f1 f1 f1 f1 f1! .
            shiver .3>.7: c5 _ _ _ | _ _ _ _ | _ _ _ .

            [D]
            whisper .3: . . . . | . . . c4 | _ . . .
            heart .8>.6: . . f1 . | f1 . f1 . | f1 . . .

            [E]
            army 1: f1! . . . | . . . . | . . . .
            scatter .6: b5 _ _ _ | . . . . | . . . .
            brass .9: f2+b2+e3 _ _ _ | . . . . | . . . .
            steps .5>.3: . . . . . . . . | . . f2 . . . . . | f2 . . . . . . .
            """,

        // It has been down here a long time without anything to eat.
        ["Hunger"] = """
            plan I A B A+wake C B+wake A+wake+jaws E

            [I]
            drone .7: eb1+bb1 _ _ _ | _ _ _ _ | _ _ _ _
            heart .4>.6: . . . . | eb1 . . . | eb1 . . .

            [A]
            swell .7: eb2 _ _ _ | _ _ _ . | e2 _ _ _ | _ _ _ .
            heart .7: eb1 . eb1 .
            drone .5: eb1+bb1 _ _ _ | _ _ _ _ | e1+bb1 _ _ _ | _ _ _ _
            monks .5: . . . . | . . eb3+a3 _ | _ _ . . | . . e3+bb3 _

            [wake]
            fiddle .65: bb3 _ _ a3 | bb3 _ _ _ | b3 _ _ bb3 | db4 _ c4 _
            shiver .25>.45: . . . . | eb5 _ _ _ | . . . . | e5 _ _ _
            wardrum .6: eb1! . . . | . . eb1~ . | eb1! . . . | . . eb1 eb1

            [jaws]
            brass .8: a2! _ . . . . a2! _ | bb2 _ . . . . . . | bb2! _ . . . . bb2! _ | db3 _ c3 _ . . . .
            organ .5: eb3+gb3+a3 _ _ _ | _ _ _ _ | e3+g3+bb3 _ _ _ | db3+e3+bb3 _ _ _
            army .7: eb1! . . eb1 . . eb1 . | eb1! . . eb1 . . eb1 eb1

            [B]
            gather .3>.55: a4 _ _ _ | _ _ . . | . . . . | bb4 _ _ _ | _ _ . . | . . . .
            drone .6: a1+eb2 _ _ _ | _ _ _ _ | _ _ _ _ | bb1+e2 _ _ _ | _ _ _ _ | _ _ _ _
            ghost .55: . . . . | . . eb5 _ | d5 _ db5 _ | . . . . | . . e5 _ | eb5 _ bb4 _
            piano .5: . . . . | . . . . | eb1+e1 . . . | . . . . | . . . . | e1+f1 . . .

            [C]
            scrape .7: d5 _ _ _ | _ _ . . | . . . . | . . . .
            swell .9: . . . . | eb2+a2 _ _ _ | _ _ _ _ | _ _ _ .
            army .3>1: . . . . | eb1 . . . | eb1 . eb1 . | eb1 eb1 eb1 eb1 eb1 eb1 eb1! .
            whisper .6: c4 _ _ _ | _ _ _ _ | . . . . | . . . .

            [E]
            brass .9: eb2+a2 _ _ _ | _ . . . | . . . .
            army .9: eb1! . . . | . . . . | . . . .
            sink .6: eb5 _ _ _ | _ _ . . | . . . .
            heart .6>.35: . . . . | eb1 . . . | eb1 . . .
            drone .5: eb1+bb1 _ _ _ | _ _ _ _ | _ _ . .
            """,

        // They lit one for each of them. Now there's a draught.
        ["Candles, Going Out"] = """
            plan I A A+sigh B A2+sigh+toll C A+sigh+toll+full E

            [I]
            celesta .4: d5 . . . | . . c#5 . | . . . . | d5 . . .
            drone .4: d1+a1 _ _ _ | _ _ _ _ | _ _ _ _ | _ _ _ _

            [A]
            harp .6: d3 a3 d4 f4 a4 f4 d4 a3 | d3 bb3 d4 g4 bb4 g4 d4 bb3 | c#3 g3 bb3 e4 g4 e4 bb3 g3 | d3 a3 c#4 f4 a4 f4 c#4 a3
            basses .55: d2 _ _ _ | g1 _ _ _ | c#2 _ _ _ | d2 _ _ _

            [sigh]
            fiddle .65: a4 _ _ g#4 | bb4 _ _ a4 | g4 _ e4 _ | f4 _ _ _
            monks .5: d3+a3 _ _ _ | d3+bb3 _ _ _ | e3+bb3 _ _ _ | f3+a3 _ _ _

            [toll]
            toll .6: d3 . . . | . . . . | c#3 . . . | . . . .
            heart .6: d1 . . . | d1 . . .
            whisper .4: . . . . | . . c4 _ | . . . . | . . . .

            [full]
            horns .6: a3 _ _ f3 | bb3 _ _ g3 | bb3 _ g3 _ | a3 _ _ _
            wardrum .6: d2! . . . | . . . d2~
            shiver .3: d6 _ _ _ | _ _ _ _ | c#6 _ _ _ | d6 _ _ _

            [B]
            drone .6: eb1+a1 _ _ _ | _ _ _ _ | d1+g#1 _ _ _ | _ _ _ _ | _ _ _ _
            celesta .45: eb6 . a5 . . . . . | . . . . . . . . | d6 . g#5 . . . . . | . . . . . . . . | . . . . . . . .
            scrape .45: . . . . | . c5 _ _ | _ . . . | . . . . | . . . .
            sink .35: . . . . | . . . . | . . . . | a5 _ _ _ | _ . . .

            [A2]
            harp .65: d3 a3 d4 f4 a4 f4 d4 a3 | eb3 bb3 eb4 g4 bb4 g4 eb4 bb3 | c#3 g3 bb3 e4 g4 e4 bb3 g3 | d3 g#3 b3 f4 g#4 f4 b3 g#3
            basses .65: d2 _ _ _ | eb2 _ _ _ | c#2 _ _ _ | b1 _ bb1 _

            [C]
            organ .3>.8: d3+a3 _ _ _ | d3+a3+eb4 _ _ _ | d3+g#3+a3+eb4 _ _ _ | d3+g#3+a3+eb4+bb4 _ _ .
            climb .5: . . . . | . . . . | d5 _ _ _ | _ _ _ .
            army .3>.9: d2 . . . | d2 . . . | d2 . d2 . | d2 d2 d2! .

            [E]
            celesta .5>.3: d5 . . . | c#5 . . . | . . . . | d5 . . .
            harp .5: d3+a3+f4 . . . | c#3+g3+e4 . . . | . . . . | . . . .
            drone .4: d1+a1 _ _ _ | _ _ _ _ | _ _ _ _ | _ . . .
            whisper .3: . . . . | . . . . | . c4 _ _ | . . . .
            """,
    };

    // ───────────────────────── The band ─────────────────────────

    /// <summary>One instrument: what plays it, how loud it is in the band, how much hall it gets, where it stands, and how loosely it plays.</summary>
    readonly record struct Seat(Voice Voice, float Gain, float Send, float Pan = 0, float Loose = 0.012f);

    static Seat Take(string name) => name switch
    {
        "drone" => new(new Abyss(), 0.3f, 0.25f, 0, 0.03f),
        "pedal" => new(Organ.Pedal(), 0.36f, 0.3f),
        "organ" => new(Organ.Full(), 0.44f, 0.5f, 0, 0.006f),
        "monks" => new(new Monks(), 0.6f, 0.6f, 0, 0.03f),
        "ghost" => new(new Ghost(), 0.46f, 0.85f, 0.2f, 0.03f),
        "gather" => new(new Swarm { How = Swarming.Gather }, 0.48f, 0.55f),
        "scatter" => new(new Swarm { How = Swarming.Scatter }, 0.48f, 0.6f),
        "climb" => new(new Swarm { How = Swarming.Climb, Width = 0.9f, Release = 0.12f }, 0.62f, 0.6f),
        "sink" => new(new Swarm { How = Swarming.Sink }, 0.48f, 0.6f),
        "shiver" => new(new Swarm { How = Swarming.Shiver, Glassy = 0.8f }, 0.42f, 0.5f),
        "scrape" => new(new Scrape(), 0.42f, 0.7f, 0.25f),
        "whisper" => new(new Whisper(), 0.34f, 0.4f),
        "wardrum" => new(new WarDrum(), 0.72f, 0.45f, -0.1f),
        "army" => new(new WarDrum { Drummers = 4, Slap = 0.4f, Ring = 1.7f }, 0.8f, 0.5f),
        // The same drum, small and close: feet on a stair, knuckles on a door.
        "steps" => new(new WarDrum { Ring = 0.3f, Slap = 0.5f }, 0.7f, 0.6f, -0.3f),
        "knock" => new(new WarDrum { Ring = 0.22f, Slap = 0.8f }, 0.9f, 0.75f, 0.3f, 0.004f),
        "heart" => new(new Heart(), 0.55f, 0.12f, 0, 0.004f),
        "brass" => new(new DarkBrass(), 0.55f, 0.45f, 0.1f),
        "swell" => new(new DarkBrass { Swells = true, Attack = 0.3f, Release = 0.2f, Bright = 1 }, 0.55f, 0.45f),
        "horns" => new(new Horn { Bright = 0.75f, Attack = 0.12f, Release = 0.4f }, 0.55f, 0.6f, -0.25f),
        "toll" => new(Mallet.Toll(), 0.7f, 0.5f, -0.15f, 0.004f),
        "anvil" => new(Mallet.Anvil(), 0.3f, 0.6f, 0.4f, 0.006f),
        "bones" => new(Mallet.Bones(), 0.65f, 0.4f, 0.15f, 0.007f),
        "box" => new(Mallet.BrokenBox(), 0.6f, 0.55f, 0.1f, 0.02f),
        "celesta" => new(Mallet.Celesta(), 0.5f, 0.65f, 0.25f),
        "drip" => new(new Mallet { Modes = new[] { (1f, 1f, 1f), (2.7f, 0.2f, 0.4f) }, Decay = 0.7f, Click = 0.03f, RefPitch = 82 }, 0.4f, 0.9f, 0.35f),
        "piano" => new(new Piano { Bright = 0.45f, Decay = 2.2f, Release = 1.2f }, 0.7f, 0.55f, -0.2f),
        "harp" => new(new Pluck { Bright = 0.42f, Sustain = 4f, Release = 1.4f, Position = 0.3f, Body = 0.2f, BodyHz = 180, RefPitch = 62 }, 0.5f, 0.5f, -0.2f),
        "pizz" => new(new Pluck { Bright = 0.34f, Sustain = 0.7f, Release = 0.2f, Position = 0.4f, Body = 0.5f, BodyHz = 220, RefPitch = 60 }, 0.55f, 0.45f, 0.1f, 0.008f),
        "spiccato" => new(new Bowed { Players = 3, Attack = 0.014f, Release = 0.1f, Bright = 0.75f, Vibrato = 0, Detune = 9, Noise = 0.03f, RefPitch = 48 }, 0.58f, 0.35f, 0.15f, 0.006f),
        "basses" => new(new Bowed { Players = 3, Attack = 0.12f, Release = 0.35f, Bright = 0.5f, Vibrato = 0.06f, Detune = 9, RefPitch = 43 }, 0.45f, 0.35f, 0.15f),
        "fiddle" => new(Bowed.Cello(), 0.6f, 0.6f, -0.15f),
        "clarinet" => new(new Wind { Harmonics = new[] { 1f, 0.05f, 0.42f, 0.03f, 0.2f, 0.02f, 0.08f }, Breath = 0.01f, Chiff = 0.02f, Attack = 0.07f, Release = 0.16f, Vibrato = 0, RefPitch = 62 }, 0.4f, 0.6f, 0.3f),
        "timpani" => new(new WarDrum { Ring = 1.9f, Slap = 0.08f }, 0.6f, 0.5f, -0.3f),
        _ => throw new FormatException("Unknown instrument of dread: " + name),
    };

    // ───────────────────────── Reading a score ─────────────────────────

    sealed record Line(string Voice, float From, float To, List<string[]> Bars);

    static float Num(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    static (string[] Plan, Dictionary<string, List<Line>> Sections) Parse(string name, string text)
    {
        string[]? plan = null;
        var sections = new Dictionary<string, List<Line>>();
        List<Line>? cur = null;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0) continue;
            if (line.StartsWith("plan ")) plan = line[5..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            else if (line.StartsWith('[')) sections[line.Trim('[', ']')] = cur = new();
            else
            {
                int colon = line.IndexOf(':');
                if (cur == null || colon < 0) throw new FormatException($"{name}: what is '{line}'?");
                var head = line[..colon].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var loud = (head.Length > 1 ? head[1] : ".7").Split('>');
                var bars = new List<string[]>();
                foreach (var bar in line[(colon + 1)..].Split('|'))
                {
                    var slots = bar.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (slots.Length == 0) throw new FormatException($"{name}: an empty bar in '{line}'");
                    bars.Add(slots is ["%"] ? bars[^1] : slots);
                }
                cur.Add(new(head[0], Num(loud[0]), Num(loud[^1]), bars));
            }
        }
        return (plan ?? throw new FormatException(name + " has no plan"), sections);
    }

    /// <summary>A note name such as c4 (middle C), f#5 or bb3, as a MIDI number.</summary>
    static int Note(string s, string where)
    {
        int pc = s.Length > 0 ? s[0] switch { 'c' => 0, 'd' => 2, 'e' => 4, 'f' => 5, 'g' => 7, 'a' => 9, 'b' => 11, _ => -99 } : -99, i = 1;
        if (s.Length > 2 && s[1] is '#' or 'b')
        {
            pc += s[1] == '#' ? 1 : -1;
            i = 2;
        }
        if (pc < -1 || !int.TryParse(s[i..], out int octave)) throw new FormatException($"{where}: '{s}' isn't a note");
        return (octave + 1) * 12 + pc;
    }

    // ───────────────────────── Playing it ─────────────────────────

    public static Song Write(TrackSpec t)
    {
        var (plan, sections) = Parse(t.Name, Scores[t.Name]);
        var parts = new Dictionary<string, Part>();
        double at = 0;
        var ends = new List<double>();
        foreach (var step in plan)
        {
            var names = step.Split('+');
            int bars = 0;
            for (int n = 0; n < names.Length; n++)
            {
                if (!sections.TryGetValue(names[n], out var lines)) throw new FormatException($"{t.Name}: the plan names [{names[n]}], which isn't written");
                // The first one named says how long it goes on.
                if (n == 0) bars = lines.Max(l => l.Bars.Count);
                foreach (var line in lines)
                {
                    if (!parts.TryGetValue(line.Voice, out var part))
                    {
                        var seat = Take(line.Voice);
                        parts[line.Voice] = part = new Part(line.Voice, seat.Voice) { Pan = seat.Pan, Send = seat.Send, Gain = seat.Gain, Humanize = seat.Loose, VelJitter = 0.06f };
                    }
                    Play(part, line, at, bars, t.Meter, t.Name);
                }
            }
            at += bars * t.Meter;
            ends.Add(at);
        }

        // It leans back a little at the end of every section, and comes to a stop at the end.
        double total = at, slowFrom = total - 2 * t.Meter;
        var map = new TimeMap(t.Bpm, total + 8, b =>
        {
            if (b >= slowFrom) return 1 + 0.3 * Math.Min(1, (b - slowFrom) / (total - slowFrom));
            foreach (double end in ends)
                if (b >= end - 2 && b < end) return 1.06;
            return 1;
        }, 0.5, 1);
        var song = new Song { Spec = t, Map = map, Beats = total };
        song.Parts.AddRange(parts.Values);
        return song;
    }

    static void Play(Part part, Line line, double start, int bars, int meter, string name)
    {
        // Every slot of the section in order, the line going round for as long as the section lasts.
        var slots = new List<(double Beat, string Tok, bool Down)>();
        for (int b = 0; b < bars; b++)
        {
            var bar = line.Bars[b % line.Bars.Count];
            for (int i = 0; i < bar.Length; i++) slots.Add((start + (b + i / (double)bar.Length) * meter, bar[i], i == 0));
        }
        double end = start + bars * meter;
        for (int k = 0; k < slots.Count; k++)
        {
            var (beat, tok, down) = slots[k];
            if (tok is "." or "_") continue;
            int j = k + 1;
            while (j < slots.Count && slots[j].Tok == "_") j++;
            double until = j < slots.Count ? slots[j].Beat : end;
            float weight = down ? 1.05f : 1;
            if (tok[^1] is '!' or '~')
            {
                weight *= tok[^1] == '!' ? 1.3f : 0.6f;
                tok = tok[..^1];
            }
            float loud = line.From + (line.To - line.From) * (float)((beat - start) / (end - start));
            foreach (var note in tok.Split('+')) part.Add(beat, (until - beat) * 0.97, Note(note, $"{name} {line.Voice}"), loud * weight);
        }
    }
}
