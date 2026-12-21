namespace Highmeadow.Audio.Music;

/// <summary>
/// The calm piano pieces: slow, quiet songs written out note by note instead of by the
/// <see cref="Composer"/>. A soft felt piano plays with the pedal down: the left hand breaks the
/// chords into a slow figure, and the right hand sings a short tune over them. A warm pad, glass
/// bells, a music box or a soft synth joins in on some passes. Each score is plain text:
/// <code>
/// plan I A A+pad B+pad A+pad+bell O E    the sections in order, with what joins in on each pass
/// pat  0 1 2 1 3 1 2 1                    the left hand's figure: notes of the chord, by number
/// [A]                                     a section
/// lh   c3 g3 d4 e4 | e3 b3 d4 g4 | ...    a chord a bar (a comma splits a bar between two)
/// rh   . . g5 _ e5 _ d5 _ | ...           the tune: a note starts, _ holds it, . is silence
/// </code>
/// A bar's slots give its own grid: eight in 4/4 are eighths, twelve are triplets, sixteen are
/// sixteenths. In a figure, x is the whole chord at once, r the chord rolled, 0+2 two notes.
/// A tune note may end in ! (leaned on) or ~ (soft), and e5+g5 is two at once. Pieces are written
/// in C major (A minor, D dorian, F lydian, G mixolydian) and moved to the key the track names.
/// In the plan, +pad, +bell (the bell line, or bells doubling the tune), +lead (a soft synth
/// doubling the tune), -rh (no piano tune) and ^ (the tune an octave up) change one pass.
/// </summary>
public static class Calm
{
    // ───────────────────────── The scores ─────────────────────────

    static readonly Dictionary<string, string> Scores = new()
    {
        ["Snowmelt"] = """
            plan I A A2+pad B+pad A+pad+bell O E
            pat 0 1 2 1 3 1 2 1
            echo 0.75 0.16

            [I]
            lh c3 g3 d4 e4 | e3 b3 d4 g4 | f2 c3 g3 a3 | g2 d3 a3 b3

            [A]
            lh c3 g3 d4 e4 | e3 b3 d4 g4 | f2 c3 g3 a3 | g2 d3 a3 b3
            lh a2 e3 b3 c4 | f2 c3 g3 a3 | d3 a3 c4 f4 | g2 d3 a3 c4
            rh . . g5 _ e5 _ d5 _ | _ _ _ _ . . . . | . . a5 _ g5 _ e5 _ | _ _ _ _ d5 _ _ _
            rh . . c6 _ b5 _ g5 _ | _ _ _ _ e5 _ _ _ | . . f5 _ e5 _ d5 _ | _ _ _ _ _ _ . .

            [A2]
            lh c3 g3 d4 e4 | e3 b3 d4 g4 | f2 c3 g3 a3 | g2 d3 a3 b3
            lh a2 e3 b3 c4 | f2 c3 g3 a3 | d3 a3 c4 f4 , g2 d3 b3 f4 | c3 g3 d4 e4
            rh . . g5 _ e5 _ d5 _ | _ _ _ _ . . . . | . . a5 _ g5 _ e5 _ | _ _ _ _ d5 _ _ _
            rh . . c6 _ b5 _ g5 _ | _ _ _ _ e5 _ _ _ | . . f5 _ e5 _ d5 _ | c5 _ _ _ _ _ . .

            [B]
            lh f2 c3 g3 a3 | g2 d3 a3 b3 | e3 b3 d4 g4 | a2 e3 b3 c4
            lh f2 c3 g3 a3 | g2 d3 a3 b3 | a2 e3 b3 c4 | g2 d3 a3 c4
            rh a5 _ g5 a5 c6 _ _ _ | b5 _ a5 g5 d5 _ _ _ | g5 _ e5 _ b4 _ _ _ | c5 _ _ _ _ _ . .
            rh a5 _ g5 a5 c6 _ e6 _ | d6 _ _ _ b5 _ g5 _ | a5 _ _ _ e5 _ _ _ | d5 _ _ _ _ _ . .

            [O]
            lh c3 g3 d4 e4 | f2 c3 g3 a3 | c3 g3 d4 e4 | f2 c3 g3 a3
            rh . . g5 _ e5 _ d5 _ | _ _ _ _ . . . . | . . g5 _ e5 _ c5 _ | _ _ _ _ _ _ . .

            [E]
            pat r _ _ _ _ _ _ _
            lh c2 g2 d3 e3 g3
            rh e5 _ _ _ _ _ _ _
            """,

        ["Hayloft"] = """
            plan I A A+pad B+pad A+pad+bell O E
            pat r _ _ _ 3 _ 2 _

            [I]
            lh f2 c3 g3 a3 e4 | f2 d3 g3 b3 d4 | f2 c3 g3 a3 e4 | f2 d3 g3 b3 d4

            [A]
            lh f2 c3 g3 a3 e4 | f2 d3 g3 b3 d4 | f2 c3 g3 a3 e4 | f2 d3 g3 b3 d4
            lh a2 e3 g3 c4 e4 | d2 a2 e3 f3 c4 | g2 d3 e3 b3 d4 | e2 c3 g3 b3 e4
            rh . . c5 _ e5 _ g5 _ | a5 _ _ _ g5 _ d5 _ | e5 _ _ _ _ _ c5 _ | b4 _ _ _ _ _ . .
            rh . . c5 _ e5 _ a5 _ | _ _ _ _ g5 _ f5 _ | e5 _ _ _ d5 _ b4 _ | c5 _ _ _ _ _ . .

            [B]
            lh d2 a2 e3 f3 c4 | e2 b2 d3 g3 b3 | f2 c3 g3 a3 e4 | f2 d3 g3 b3 d4
            lh d2 a2 e3 f3 c4 | a2 e3 g3 c4 e4 | f2 d3 g3 b3 d4 | e2 c3 g3 b3 e4
            rh f5 _ _ _ e5 _ _ _ | d5 _ _ _ b4 _ _ _ | c5 _ _ _ a4 _ _ _ | b4 _ _ _ _ _ _ _
            rh a5 _ _ _ g5 _ _ _ | e5 _ _ _ c5 _ _ _ | d5 _ _ _ b4 _ d5 _ | e5 _ _ _ _ _ . .

            [O]
            lh f2 c3 g3 a3 e4 | f2 d3 g3 b3 d4 | f2 c3 g3 a3 e4 | f2 d3 g3 b3 d4
            rh . . c5 _ e5 _ g5 _ | a5 _ _ _ _ _ . . | . . c5 _ e5 _ g5 _ | _ _ _ _ _ _ . .

            [E]
            pat r _ _ _ _ _ _ _
            lh f2 c3 g3 a3 e4
            rh . . e5 _ _ _ _ _
            """,

        ["Woodsmoke"] = """
            plan I A A+pad B+pad+lead A+pad O E
            pat 0+1 _ _ 2 3 _ 2 _

            [I]
            lh a2 e3 b3 c4 | f2 c3 e3 a3 | a2 e3 b3 c4 | f2 c3 e3 a3

            [A]
            lh a2 e3 b3 c4 | f2 c3 e3 a3 | c3 g3 c4 e4 | g2 d3 g3 b3
            lh a2 e3 b3 c4 | f2 c3 e3 a3 | d3 a3 c4 f4 | e2 b2 d3 g3
            rh . . e5 _ _ _ d5 _ | c5 _ _ _ _ _ . . | . . e5 _ _ _ g5 _ | d5 _ _ _ _ _ . .
            rh . . e5 _ _ _ a5 _ | g5 _ _ _ e5 _ c5 _ | d5 _ _ _ _ _ f5 _ | e5 _ _ _ _ _ . .

            [B]
            lh f2 c3 e3 a3 | g2 d3 g3 b3 | c3 g3 c4 e4 | a2 e3 b3 c4
            lh f2 c3 e3 a3 | g2 d3 g3 b3 | a2 e3 b3 c4 | e2 b2 d3 g3
            rh a5 _ _ _ g5 _ _ _ | b5 _ _ _ a5 _ g5 _ | _ _ _ _ e5 _ c5 _ | a4 _ _ _ _ _ . .
            rh a5 _ _ _ g5 _ _ _ | b5 _ _ _ d6 _ _ _ | c6 _ _ _ b5 _ a5 _ | g5 _ _ _ _ _ . .

            [O]
            lh a2 e3 b3 c4 | f2 c3 e3 a3 | a2 e3 b3 c4 | f2 c3 e3 a3
            rh . . e5 _ _ _ d5 _ | c5 _ _ _ _ _ . . | . . e5 _ _ _ b4 _ | c5 _ _ _ _ _ . .

            [E]
            pat r _ _ _ _ _ _ _
            lh a1 e2 a2 e3 b3 c4
            rh e5 _ _ _ _ _ _ _
            """,

        ["Paper Boats"] = """
            plan I A A+bell B A+pad+bell O E
            pat 0 . 2+3 . 1 . 2+3 .
            pedal half
            rhpedal none
            bell musicbox
            echo 0.5 0.18

            [I]
            lh c3 g3 e4 g4 | a2 e3 c4 e4 | f2 c3 a3 c4 | g2 d3 b3 d4

            [A]
            lh c3 g3 e4 g4 | a2 e3 c4 e4 | f2 c3 a3 c4 | g2 d3 b3 d4
            lh c3 g3 e4 g4 | a2 e3 c4 e4 | d3 a3 d4 f4 | g2 d3 b3 d4
            rh e5 . g5 . c6 _ b5 . | a5 _ _ _ e5 _ . . | f5 . a5 . c6 _ a5 . | g5 _ _ _ d5 _ . .
            rh e5 . g5 . c6 _ d6 . | e6 _ _ _ c6 _ a5 . | f5 _ e5 _ d5 _ a5 _ | g5 _ _ _ _ _ . .

            [B]
            lh a2 e3 c4 e4 | e3 b3 e4 g4 | f2 c3 a3 c4 | c3 g3 e4 g4
            lh a2 e3 c4 e4 | e3 b3 e4 g4 | f2 c3 a3 c4 | g2 d3 b3 d4
            rh c6 _ b5 _ a5 _ e5 _ | g5 _ _ _ _ _ . . | a5 _ g5 _ f5 _ c5 _ | e5 _ _ _ _ _ . .
            rh c6 _ b5 _ a5 _ e6 _ | d6 _ _ _ b5 _ g5 _ | a5 _ _ _ c6 _ _ _ | b5 _ _ _ d6 _ _ _

            [O]
            lh c3 g3 e4 g4 | a2 e3 c4 e4 | f2 c3 a3 c4 | g2 d3 b3 d4
            rh e5 . g5 . c6 _ b5 . | a5 _ _ _ e5 _ . . | f5 . a5 . c6 _ a5 . | g5 _ _ _ _ _ . .

            [E]
            pat r _ _ _ _ _ _ _
            lh c3 g3 c4 e4 g4
            rh . . . . c6 _ _ _
            """,

        ["Wren"] = """
            plan I A A+bell B+pad A+pad+bell O+bell E
            pat 0 1 2 3 4 3 2 1 0 1 2 3 4 3 2 1
            pedal half
            lhvel 0.7
            bell celesta

            [I]
            lh c3 g3 d4 e4 g4 | c3 a3 c4 f4 g4 | c3 g3 d4 e4 g4 | c3 a3 c4 f4 g4

            [A]
            lh c3 g3 d4 e4 g4 | c3 a3 c4 f4 g4 | c3 g3 d4 e4 g4 | c3 a3 c4 f4 g4
            lh a2 e3 b3 c4 e4 | f2 c3 g3 a3 e4 | d3 a3 c4 e4 f4 | g2 d3 a3 b3 d4
            rh g5 _ _ _ e5 _ g5 _ | a5 _ _ _ _ _ . . | g5 _ _ _ e5 _ d5 _ | c5 _ _ _ _ _ . .
            rh . . e5 _ a5 _ b5 _ | c6 _ _ _ b5 _ a5 _ | a5 _ _ _ g5 _ f5 _ | g5 _ _ _ _ _ . .
            bell . . . . . . . . | . . . . . . . . . . . . g6 a6 g6 . | . . . . . . . . | . . . . . . . . . . . . e6 g6 e6 .
            bell . . . . . . . . | . . . . . . . . . . . . a6 c7 a6 . | . . . . . . . . | . . . . . . . . . . . . g6 b6 d7 .

            [B]
            lh f2 c3 g3 a3 e4 | g2 d3 a3 b3 d4 | e2 b2 g3 d4 e4 | a2 e3 b3 c4 e4
            lh d3 a3 c4 e4 f4 | g2 d3 a3 b3 d4 | f2 c3 g3 a3 e4 | g2 d3 a3 b3 d4
            rh a5 _ _ _ c6 _ e6 _ | d6 _ _ _ _ _ b5 _ | g5 _ _ _ b5 _ d6 _ | c6 _ _ _ _ _ . .
            rh f5 _ _ _ a5 _ c6 _ | b5 _ _ _ a5 _ g5 _ | a5 _ _ _ g5 _ e5 _ | d5 _ _ _ _ _ . .

            [O]
            lh c3 g3 d4 e4 g4 | c3 a3 c4 f4 g4 | c3 g3 d4 e4 g4 | c3 a3 c4 f4 g4
            rh g5 _ _ _ e5 _ g5 _ | a5 _ _ _ _ _ . . | g5 _ _ _ e5 _ d5 _ | _ _ _ _ _ _ . .
            bell . . . . . . . . | . . . . . . . . . . . . g6 a6 g6 . | . . . . . . . . | . . . . . . . . . . . . e6 g6 c7 .

            [E]
            pat r _ _ _ _ _ _ _
            lh c2 g2 d3 e3 g3 c4
            rh e5+g5 _ _ _ _ _ _ _
            """,

        ["Sundial"] = """
            plan I A A+bell B+pad A+pad B+pad A+pad+bell O E
            pat 0 3 2 3 1 3 2 3

            [I]
            lh d3 a3 e4 f4 | d3 b3 d4 g4 | d3 a3 e4 f4 | d3 b3 d4 g4

            [A]
            lh d3 a3 e4 f4 | d3 b3 d4 g4 | d3 a3 e4 f4 | d3 b3 d4 g4
            lh d3 g3 c4 e4 | d3 a3 c4 e4 | f2 c3 e3 a3 | g2 d3 g3 b3
            rh a5 _ _ _ _ _ _ _ | b5 _ _ _ _ _ _ _ | c6 _ _ _ _ _ _ _ | d6 _ _ _ b5 _ _ _
            rh e6 _ _ _ _ _ _ _ | c6 _ _ _ a5 _ _ _ | a5 _ _ _ g5 _ f5 _ | e5 _ _ _ _ _ _ _

            [B]
            lh f2 c3 e3 a3 | c3 g3 c4 e4 | g2 d3 g3 b3 | d3 a3 e4 f4
            lh f2 c3 e3 a3 | c3 g3 c4 e4 | g2 d3 g3 b3 | g2 d3 g3 b3
            rh a5 _ _ _ g5 _ a5 _ | e5 _ _ _ _ _ g5 _ | d5 _ _ _ b4 _ d5 _ | a5 _ _ _ _ _ . .
            rh c6 _ _ _ a5 _ c6 _ | g5 _ _ _ _ _ e5 _ | d5 _ _ _ g5 _ b5 _ | a5 _ _ _ _ _ . .

            [O]
            lh d3 a3 e4 f4 | d3 b3 d4 g4 | d3 a3 e4 f4 | d3 b3 d4 g4
            rh a5 _ _ _ _ _ _ _ | b5 _ _ _ _ _ _ _ | a5 _ _ _ _ _ _ _ | _ _ _ _ _ _ . .

            [E]
            pat r _ _ _ _ _ _ _
            lh d2 a2 f3 b3 e4
            rh . . a5 _ _ _ _ _
            """,

        ["Long Shadows"] = """
            plan I A A+pad B+pad+lead A+pad O E
            pat 0 _ 1 _ 2 _ 3 _

            [I]
            lh g2 d3 a3 b3 | f2 c3 a3 c4 | g2 d3 a3 b3 | f2 c3 a3 c4

            [A]
            lh g2 d3 a3 b3 | f2 c3 a3 c4 | c3 g3 c4 e4 | g2 d3 a3 b3
            lh e2 b2 g3 d4 | a2 e3 g3 c4 | f2 c3 a3 c4 | g2 d3 a3 b3
            rh . . b4 _ d5 _ _ _ | c5 _ _ _ a4 _ _ _ | . . g4 _ c5 _ e5 _ | d5 _ _ _ _ _ . .
            rh . . b4 _ d5 _ g5 _ | e5 _ _ _ _ _ c5 _ | a4 _ _ _ c5 _ f5 _ | d5 _ _ _ _ _ . .

            [B]
            lh a2 e3 g3 c4 | e2 b2 g3 d4 | f2 c3 a3 c4 | c3 g3 c4 e4
            lh d3 a3 c4 f4 | a2 e3 g3 c4 | f2 c3 a3 c4 | f2 c3 a3 c4
            rh e5 _ _ _ g5 _ a5 _ | b5 _ _ _ _ _ g5 _ | a5 _ _ _ _ _ f5 _ | e5 _ _ _ _ _ . .
            rh f5 _ _ _ a5 _ c6 _ | b5 _ _ _ a5 _ e5 _ | f5 _ _ _ e5 _ c5 _ | d5 _ _ _ _ _ . .

            [O]
            lh g2 d3 a3 b3 | f2 c3 a3 c4 | c3 g3 c4 e4 | g2 d3 a3 b3
            rh . . b4 _ d5 _ _ _ | c5 _ _ _ a4 _ _ _ | . . g4 _ c5 _ e5 _ | d5 _ _ _ _ _ . .

            [E]
            pat r _ _ _ _ _ _ _
            lh g2 d3 a3 b3 d4
            rh . . . . b4 _ _ _
            """,

        ["Dandelion Clock"] = """
            plan I+bell A A2+pad B+pad A2+bell B A2+pad O+bell E
            pat 0 1 2 3 2 1
            bell musicbox

            [I]
            lh c3 g3 c4 e4 | b2 d3 g3 d4 | a2 e3 a3 c4 | g2 e3 g3 b3
            bell g6 _ _ _ e6 _ | d6 _ _ _ g5 _ | c6 _ _ _ e6 _ | b5 _ _ _ _ _

            [A]
            lh c3 g3 c4 e4 | b2 d3 g3 d4 | a2 e3 a3 c4 | g2 e3 g3 b3
            lh f2 c3 f3 a3 | e2 c3 g3 c4 | d3 a3 c4 f4 | g2 d3 f3 b3
            rh g5 _ _ _ e5 _ | d5 _ _ _ g4 _ | c5 _ _ _ e5 _ | b4 _ _ _ _ _
            rh a4 _ c5 _ f5 _ | e5 _ _ _ c5 _ | d5 _ _ _ a4 _ | b4 _ _ _ _ _

            [A2]
            lh c3 g3 c4 e4 | b2 d3 g3 d4 | a2 e3 a3 c4 | g2 e3 g3 b3
            lh f2 c3 f3 a3 | e2 c3 g3 c4 | g2 d3 f3 b3 | c3 g3 c4 e4
            rh g5 _ _ _ e5 _ | d5 _ _ _ g4 _ | c5 _ _ _ e5 _ | b4 _ _ _ _ _
            rh a4 _ c5 _ f5 _ | e5 _ _ _ c5 _ | f5 _ _ _ d5 _ | c5 _ _ _ _ _

            [B]
            lh f2 c3 f3 a3 | f2 c3 f3 ab3 | e2 c3 g3 c4 | a2 e3 a3 c4
            lh d3 a3 c4 f4 | g2 d3 f3 b3 | g2 e3 g3 b3 | g2 d3 f3 b3
            rh a5 _ _ _ g5 _ | ab5 _ _ _ g5 _ | _ _ _ _ e5 _ | c5 _ _ _ _ _
            rh f5 _ _ _ e5 _ | d5 _ _ _ f5 _ | e5 _ _ _ g5 _ | d5 _ _ _ _ _

            [O]
            lh c3 g3 c4 e4 | b2 d3 g3 d4 | a2 e3 a3 c4 | g2 e3 g3 b3
            bell g6 _ _ _ e6 _ | d6 _ _ _ g5 _ | c6 _ _ _ e6 _ | d6 _ _ _ _ _

            [E]
            pat r _ _ _ _ _
            lh c2 g2 e3 g3 c4
            rh . . e5 _ _ _
            """,

        ["Weathervane"] = """
            plan I A+lead-rh A+pad B+pad+lead A+pad+lead O+lead E
            pat 0 1 2 3 2 1 0 1 2 3 2 1

            [I]
            lh d3 a3 c4 f4 | e3 b3 d4 g4 | d3 a3 c4 f4 | e3 b3 d4 g4

            [A]
            lh d3 a3 c4 f4 | e3 b3 d4 g4 | f2 c3 e3 a3 | g2 d3 g3 b3
            lh d3 a3 c4 f4 | e3 b3 d4 g4 | f2 c3 e3 a3 | a2 e3 g3 c4
            rh a5 _ _ _ d6 _ e6 _ | g6 _ _ _ _ _ e6 _ | f6 _ _ _ e6 _ c6 _ | d6 _ _ _ _ _ . .
            rh a5 _ _ _ d6 _ e6 _ | g6 _ _ _ _ _ d6 _ | e6 _ _ _ c6 _ a5 _ | a5 _ _ _ _ _ . .

            [B]
            lh f2 c3 e3 a3 | c3 g3 c4 e4 | g2 d3 g3 b3 | d3 a3 c4 f4
            lh f2 c3 e3 a3 | c3 g3 c4 e4 | g2 d3 g3 b3 | g2 d3 g3 b3
            rh c6 _ _ _ a5 _ _ _ | g5 _ _ _ e5 _ _ _ | d5 _ _ _ g5 _ b5 _ | a5 _ _ _ _ _ . .
            rh c6 _ _ _ a5 _ c6 _ | e6 _ _ _ d6 _ c6 _ | b5 _ _ _ d6 _ b5 _ | a5 _ _ _ _ _ . .

            [O]
            lh d3 a3 c4 f4 | e3 b3 d4 g4 | d3 a3 c4 f4 | e3 b3 d4 g4
            rh a5 _ _ _ d6 _ e6 _ | g6 _ _ _ _ _ e6 _ | d6 _ _ _ _ _ _ _ | _ _ _ _ _ _ . .

            [E]
            pat r _ _ _ _ _ _ _
            lh d2 a2 d3 f3 a3 e4
            rh . . a5 _ _ _ _ _
            """,

        ["Sleeping Hills"] = """
            plan I+pad A+pad B+pad A+pad+bell O+pad E
            pat 0 _ 1 _ 2 _ _ _

            [I]
            lh c2 g2 e3 | f2 c3 e3 | c2 g2 e3 | f2 c3 e3

            [A]
            lh c2 g2 e3 | f2 c3 e3 | c2 g2 e3 | f2 c3 e3
            lh a2 e3 g3 | e2 b2 g3 | f2 c3 e3 | g2 d3 b3
            rh . . . . e5 _ _ _ | . . . . a4 _ _ _ | . . . . g5 _ e5 _ | _ _ _ _ _ _ . .
            rh . . . . c5 _ b4 _ | _ _ _ _ g4 _ _ _ | . . . . a4 _ c5 _ | d5 _ _ _ _ _ . .
            bell . . . . . . . . | . . . . . . e6 _ | . . . . . . . . | . . . . c6 _ _ _
            bell . . . . . . . . | . . . . . . b5 _ | . . . . . . . . | . . . . d6 _ _ _

            [B]
            lh a2 e3 g3 | e2 b2 g3 | f2 c3 e3 | c2 g2 e3
            lh a2 e3 g3 | e2 b2 g3 | d2 a2 f3 | g2 d3 b3
            rh . . e5 _ _ _ a5 _ | g5 _ _ _ _ _ . . | . . f5 _ _ _ e5 _ | c5 _ _ _ _ _ . .
            rh . . e5 _ _ _ a5 _ | b5 _ _ _ _ _ g5 _ | a5 _ _ _ _ _ f5 _ | d5 _ _ _ _ _ . .

            [O]
            lh c2 g2 e3 | f2 c3 e3 | c2 g2 e3 | f2 c3 e3
            rh . . . . e5 _ _ _ | . . . . a4 _ _ _ | . . . . g5 _ _ _ | _ _ _ _ _ _ . .

            [E]
            pat r _ _ _ _ _ _ _
            lh c2 g2 e3 g3 d4
            rh . . . . e5 _ _ _
            """,
    };

    /// <summary>Writes out the piece a calm track names.</summary>
    public static Song Write(TrackSpec t)
    {
        if (!Scores.TryGetValue(t.Name, out var text)) throw new FormatException("No score for " + t.Name);
        return new Writer(t, Parse(t.Name, text, t.Meter)).Write();
    }

    // ───────────────────────── Reading a score ─────────────────────────

    sealed class Sec
    {
        public required string Name;
        /// <summary>Each bar's chords (one, or more sharing the bar), each a voicing low to high.</summary>
        public readonly List<int[][]> Lh = new();
        public string[]? Pat;
        public readonly List<string[]> Rh = new(), Bell = new(), Lead = new();
        public float Vel = 1;
        public string? Pedal;
    }

    sealed class Score
    {
        public readonly Dictionary<string, Sec> Secs = new();
        public readonly List<(Sec Sec, HashSet<string> Mods)> Plan = new();
        public string[] Pat = { "0", "1", "2", "1", "3", "1", "2", "1" };
        public string Pedal = "bar";
        public string? RhPedal;
        public float LhVel = 1;
        public double EchoBeats;
        public float EchoGain;
        public string Bell = "glass", Lead = "sine";
    }

    static Score Parse(string name, string text, int meter)
    {
        var s = new Score();
        Sec? cur = null;
        string? plan = null;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            int note = line.IndexOf("//", StringComparison.Ordinal);
            if (note >= 0) line = line[..note].Trim();
            if (line.Length == 0) continue;
            if (line.StartsWith('['))
            {
                cur = new Sec { Name = line.Trim('[', ']') };
                s.Secs[cur.Name] = cur;
                continue;
            }
            int sp = line.IndexOf(' ');
            string key = sp < 0 ? line : line[..sp];
            string rest = sp < 0 ? "" : line[(sp + 1)..].Trim();
            string where = cur == null ? name : $"{name} [{cur.Name}]";
            if (cur == null)
            {
                switch (key)
                {
                    case "plan": plan = rest; break;
                    case "pat": s.Pat = Slots(rest, meter, where + " pat"); break;
                    case "pedal": s.Pedal = rest; break;
                    case "rhpedal": s.RhPedal = rest; break;
                    case "lhvel": s.LhVel = Num(rest); break;
                    case "bell": s.Bell = rest; break;
                    case "lead": s.Lead = rest; break;
                    case "echo":
                        var e = rest.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        s.EchoBeats = Num(e[0]);
                        s.EchoGain = Num(e[1]);
                        break;
                    default: throw new FormatException($"{where}: what is '{key}'?");
                }
                continue;
            }
            switch (key)
            {
                case "lh":
                    foreach (var bar in rest.Split('|'))
                        cur.Lh.Add(bar.Split(',').Select(c => c.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(n => Note(n, where)).ToArray()).ToArray());
                    break;
                case "pat": cur.Pat = Slots(rest, meter, where + " pat"); break;
                case "rh": Bars(cur.Rh, rest, meter, where + " rh"); break;
                case "bell": Bars(cur.Bell, rest, meter, where + " bell"); break;
                case "lead": Bars(cur.Lead, rest, meter, where + " lead"); break;
                case "vel": cur.Vel = Num(rest); break;
                case "pedal": cur.Pedal = rest; break;
                default: throw new FormatException($"{where}: what is '{key}'?");
            }
        }
        foreach (var sec in s.Secs.Values)
        {
            if (sec.Lh.Count == 0) throw new FormatException($"{name} [{sec.Name}] has no chords");
            foreach (var (line, label) in new[] { (sec.Rh, "rh"), (sec.Bell, "bell"), (sec.Lead, "lead") })
                if (line.Count != 0 && line.Count != sec.Lh.Count)
                    throw new FormatException($"{name} [{sec.Name}] {label} has {line.Count} bars, the chords {sec.Lh.Count}");
            foreach (var line in new[] { sec.Rh, sec.Bell, sec.Lead })
                foreach (var bar in line)
                    foreach (var tok in bar)
                        if (tok is not ("_" or ".")) Chord(tok, $"{name} [{sec.Name}]");
        }
        if (plan == null) throw new FormatException(name + " has no plan");
        foreach (var step in plan.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            int cut = step.IndexOfAny(new[] { '+', '-', '^' });
            string id = cut < 0 ? step : step[..cut];
            if (!s.Secs.TryGetValue(id, out var sec)) throw new FormatException($"{name}: the plan names [{id}], which isn't written");
            var mods = new HashSet<string>();
            for (int i = cut < 0 ? step.Length : cut; i < step.Length;)
            {
                char sign = step[i++];
                if (sign == '^')
                {
                    mods.Add("^");
                    continue;
                }
                int j = i;
                while (j < step.Length && char.IsLetter(step[j])) j++;
                mods.Add(sign + step[i..j]);
                i = j;
            }
            s.Plan.Add((sec, mods));
        }
        return s;
    }

    static float Num(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>One bar's slots, which must divide the bar evenly into one to four per beat.</summary>
    static string[] Slots(string bar, int meter, string where)
    {
        var t = bar.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (t.Length == 0 || t.Length % meter != 0 || t.Length / meter > 4)
            throw new FormatException($"{where}: {t.Length} slots don't fill a bar of {meter}");
        return t;
    }

    static void Bars(List<string[]> into, string text, int meter, string where)
    {
        foreach (var bar in text.Split('|')) into.Add(Slots(bar, meter, $"{where} bar {into.Count + 1}"));
    }

    /// <summary>A note name such as c4 (middle C), f#5 or bb3, as a MIDI number.</summary>
    static int Note(string s, string where)
    {
        int pc = s.Length > 0 ? s[0] switch { 'c' => 0, 'd' => 2, 'e' => 4, 'f' => 5, 'g' => 7, 'a' => 9, 'b' => 11, _ => -1 } : -1;
        int i = 1;
        if (pc >= 0 && i < s.Length && s[i] == '#')
        {
            pc++;
            i++;
        }
        else if (pc >= 0 && i + 1 < s.Length && s[i] == 'b' && (char.IsDigit(s[i + 1]) || s[i + 1] == '-'))
        {
            pc--;
            i++;
        }
        if (pc < -1 || pc == -1 && s.Length > 0 && s[0] != 'c' || !int.TryParse(s[i..], out int octave))
            throw new FormatException($"{where}: '{s}' isn't a note");
        return (octave + 1) * 12 + pc;
    }

    /// <summary>A tune slot's notes (e5, or e5+g5), and whether it leans (!) or is soft (~).</summary>
    static (int[] Notes, float Weight) Chord(string tok, string where)
    {
        float weight = 1;
        if (tok.EndsWith('!'))
        {
            weight = 1.25f;
            tok = tok[..^1];
        }
        else if (tok.EndsWith('~'))
        {
            weight = 0.75f;
            tok = tok[..^1];
        }
        return (tok.Split('+').Select(n => Note(n, where)).ToArray(), weight);
    }

    // ───────────────────────── Playing it ─────────────────────────

    static Voice MakeVoice(string name) => name switch
    {
        // A felt piano: soft hammers, warm, a long ring.
        "piano" => new Piano { Bright = 0.3f, Hammer = 0.012f, Decay = 1.6f, Release = 0.55f },
        // A warm analogue pad: three soft saws drifting against each other.
        "pad" => new Bowed { Players = 3, Attack = 1.5f, Release = 2.2f, Bright = 0.14f, Vibrato = 0, Detune = 6, Noise = 0.0015f, Body = 0.05f, Spread = 0.8f, RefPitch = 60 },
        // A soft synth, nearly a sine, with a little air.
        "sine" => new Wind { Harmonics = new[] { 1f, 0.06f, 0.02f }, Breath = 0.004f, Chiff = 0, Attack = 0.14f, Release = 0.7f, Vibrato = 0.035f, VibHz = 4.5f, VibDelay = 0.6f, RefPitch = 74 },
        "glass" => new Mallet { Modes = new[] { (1f, 1f, 1f), (2.0f, 0.22f, 0.6f), (3.0f, 0.09f, 0.4f), (5.4f, 0.04f, 0.2f) }, Decay = 3.6f, Click = 0.01f, Attack = 0.004f, RefPitch = 76 },
        "musicbox" => Mallet.MusicBox(),
        "celesta" => Mallet.Celesta(),
        _ => throw new FormatException("Unknown calm instrument: " + name),
    };

    /// <summary>The key a piece is written in (C major, A minor, D dorian...), as a pitch class.</summary>
    static int WrittenTonic(Mode m) => m switch
    {
        Mode.Minor or Mode.HarmonicMinor => 9,
        Mode.Dorian => 2,
        Mode.Phrygian => 4,
        Mode.Lydian => 5,
        Mode.Mixolydian => 7,
        _ => 0,
    };

    sealed class Writer
    {
        readonly TrackSpec _t;
        readonly Score _s;
        readonly int _meter, _shift;
        readonly Part _left, _right, _pad, _bells, _lead;
        readonly Dictionary<Part, Dictionary<int, int>> _sounding = new();
        // Where the pedal comes up: at each change of chord; at each half bar too, or each beat.
        readonly List<double> _byChord = new(), _byHalf = new(), _byBeat = new();
        readonly List<double> _sectionEnds = new();
        double _beats;

        public Writer(TrackSpec t, Score s)
        {
            _t = t;
            _s = s;
            _meter = t.Meter;
            int shift = ((TrackSpec.TonicOf(t.Key) - WrittenTonic(t.Mode)) % 12 + 12) % 12;
            _shift = shift > 5 ? shift - 12 : shift;
            _left = new Part("left", MakeVoice("piano")) { Pan = -0.14f, Send = 0.38f, Gain = 0.88f, Humanize = 0.009f, VelJitter = 0.07f };
            _right = new Part("melody", MakeVoice("piano")) { Pan = 0.1f, Send = 0.38f, Gain = 1f, Humanize = 0.007f, VelJitter = 0.06f, EchoBeats = s.EchoBeats, EchoGain = s.EchoGain };
            _pad = new Part("pad", MakeVoice("pad")) { Send = 0.6f, Gain = 0.3f, Humanize = 0.02f, VelJitter = 0.02f };
            _bells = new Part("bells", MakeVoice(s.Bell)) { Pan = 0.3f, Send = 0.55f, Gain = 0.5f, Humanize = 0.006f };
            _lead = new Part("lead", MakeVoice(s.Lead)) { Pan = -0.1f, Send = 0.5f, Gain = 0.55f, Humanize = 0.006f, VelJitter = 0.03f };
            foreach (var p in new[] { _left, _right, _pad, _bells, _lead }) _sounding[p] = new();
        }

        public Song Write()
        {
            // The pedal's lifts and the sections' ends, in beats.
            double at = 0;
            foreach (var (sec, _) in _s.Plan)
            {
                foreach (var bar in sec.Lh)
                {
                    for (int c = 1; c < bar.Length; c++) _byChord.Add(at + c * _meter / (double)bar.Length);
                    if (_meter % 2 == 0) _byHalf.Add(at + _meter / 2.0);
                    for (int b = 1; b < _meter; b++) _byBeat.Add(at + b);
                    at += _meter;
                    _byChord.Add(at);
                }
                _sectionEnds.Add(at);
            }
            _beats = at;
            // The last chord rings on past the end.
            _byChord[^1] = _beats + 2 * _meter;
            _byHalf.AddRange(_byChord);
            _byBeat.AddRange(_byChord);
            _byChord.Sort();
            _byHalf.Sort();
            _byBeat.Sort();

            // The passes rise a little towards the middle of the piece and settle again at the end.
            double start = 0;
            for (int k = 0; k < _s.Plan.Count; k++)
            {
                var (sec, mods) = _s.Plan[k];
                float arch = 0.9f + 0.14f * MathF.Sin(MathF.PI * k / Math.Max(1, _s.Plan.Count - 1));
                WriteSection(sec, mods, start, arch);
                start += sec.Lh.Count * _meter;
            }

            var song = new Song { Spec = _t, Map = TimeMap(), Beats = _beats };
            foreach (var p in new[] { _left, _right, _pad, _bells, _lead })
                if (p.Events.Count > 0) song.Parts.Add(p);
            return song;
        }

        /// <summary>Steady, easing a little at the end of each section, and slowing to a stop at the very end.</summary>
        TimeMap TimeMap()
        {
            var ends = _sectionEnds.Take(_sectionEnds.Count - 1).ToArray();
            double total = _beats, slowFrom = Math.Max(0, total - 3 * _meter);
            return new TimeMap(_t.Bpm, total + 8, b =>
            {
                if (b >= total) return 1.45;
                if (b >= slowFrom) return 1 + 0.42 * Math.Pow((b - slowFrom) / (total - slowFrom), 1.5);
                double k = 1;
                foreach (double end in ends)
                    if (b >= end - _meter && b < end) k = 1 + 0.07 * Math.Pow((b - (end - _meter)) / _meter, 2);
                return k;
            }, 0.5, 1);
        }

        List<double> Lifts(string pedal) => pedal switch
        {
            "half" => _byHalf,
            "beat" => _byBeat,
            _ => _byChord,
        };

        /// <summary>When a note let go at <paramref name="end"/> stops sounding, with the pedal working as asked.</summary>
        double Sound(double end, string pedal)
        {
            if (pedal == "none") return end;
            var lifts = Lifts(pedal);
            int lo = 0, hi = lifts.Count - 1;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (lifts[mid] >= end - 1e-6) hi = mid;
                else lo = mid + 1;
            }
            return Math.Max(end, lifts[lo]);
        }

        /// <summary>Plays a note; the same key struck again first stops it sounding.</summary>
        void Play(Part p, double beat, double len, int written, float vel)
        {
            int pitch = written + _shift;
            var sounding = _sounding[p];
            if (sounding.TryGetValue(pitch, out int i))
            {
                var e = p.Events[i];
                if (e.Beat + e.Len > beat - 0.01) p.Events[i] = e with { Len = Math.Max(0.06, beat - e.Beat - 0.03) };
            }
            p.Add(beat, len, pitch, vel);
            sounding[pitch] = p.Events.Count - 1;
        }

        void WriteSection(Sec sec, HashSet<string> mods, double start, float arch)
        {
            string pedal = sec.Pedal ?? _s.Pedal;
            string rhPedal = _s.RhPedal ?? pedal;
            var pat = sec.Pat ?? _s.Pat;
            double end = start + sec.Lh.Count * _meter;
            // The left hand stays under the tune: its pedalled notes pile up.
            float lhVel = 0.3f * _s.LhVel * sec.Vel * arch;
            for (int b = 0; b < sec.Lh.Count; b++) LeftHand(sec.Lh[b], pat, start + b * _meter, lhVel, pedal);

            if (mods.Contains("+pad")) Pad(sec, start);

            int up = mods.Contains("^") ? 12 : 0;
            float tuneVel = 0.56f * sec.Vel * arch;
            if (sec.Rh.Count > 0 && !mods.Contains("-rh"))
                Line(_right, sec.Rh, start, end, tuneVel, up, rhPedal, ring: 0);
            if (mods.Contains("+lead"))
            {
                var line = sec.Lead.Count > 0 ? sec.Lead : sec.Rh;
                if (line.Count > 0) Line(_lead, line, start, end, 0.55f * sec.Vel * arch, up, "none", ring: 0.04);
            }
            if (mods.Contains("+bell"))
            {
                if (sec.Bell.Count > 0) Line(_bells, sec.Bell, start, end, 0.42f * sec.Vel * arch, 0, "none", ring: 1.5);
                // No bell part written: the bells double the tune, up an octave where it sits low.
                else if (sec.Rh.Count > 0) Line(_bells, sec.Rh, start, end, 0.34f * sec.Vel * arch, up, "none", ring: 1.5, doubling: true);
            }
        }

        void LeftHand(int[][] chords, string[] pat, double bar0, float vel, string pedal)
        {
            int slots = pat.Length;
            double each = _meter / (double)slots;
            double roll = 0.055 * _t.Bpm / 60.0;
            int last = 0;
            for (int i = 0; i < slots; i++)
            {
                int ci = Math.Min(chords.Length - 1, i * chords.Length / slots);
                var v = chords[ci];
                bool change = ci != last;
                last = ci;
                string tok = pat[i];
                int j = i + 1;
                while (j < slots && pat[j] == "_") j++;
                double beat = bar0 + i * each;
                double sound = Sound(bar0 + j * each, pedal) - beat;
                float accent = i == 0 ? 1.12f : 1;
                var picks = new List<int>();
                bool rolled = tok == "r";
                if (tok is "x" or "r") picks.AddRange(Enumerable.Range(0, v.Length));
                else if (tok is not ("_" or "."))
                    foreach (var n in tok.Split('+')) picks.Add(int.Parse(n));
                // A new chord partway through a bar always brings its bass.
                if (change && !picks.Contains(0)) picks.Insert(0, 0);
                for (int k = 0; k < picks.Count; k++)
                {
                    int idx = picks[k];
                    int note = v[idx % v.Length] + 12 * (idx / v.Length);
                    double off = rolled ? k * roll : 0;
                    float shade = 1 - 0.035f * Math.Min(idx, 5) - (rolled ? 0.02f * k : 0);
                    Play(_left, beat + off, Math.Max(0.1, sound - off), note, vel * accent * shade);
                }
            }
        }

        /// <summary>A tune: its notes in order across the bars, a hold carrying a note over the bar line.</summary>
        void Line(Part p, List<string[]> bars, double start, double end, float vel, int up, string pedal, double ring, bool doubling = false)
        {
            var flat = new List<(double Beat, string Tok, bool Down)>();
            for (int b = 0; b < bars.Count; b++)
            {
                double each = _meter / (double)bars[b].Length;
                for (int i = 0; i < bars[b].Length; i++) flat.Add((start + b * _meter + i * each, bars[b][i], i == 0));
            }
            for (int k = 0; k < flat.Count; k++)
            {
                var (beat, tok, down) = flat[k];
                if (tok is "_" or ".") continue;
                int m = k + 1;
                while (m < flat.Count && flat[m].Tok == "_") m++;
                double let = m < flat.Count ? flat[m].Beat : end;
                double len = Sound(let, pedal) - beat + ring;
                var (notes, weight) = Chord(tok, _t.Name);
                foreach (int written in notes)
                {
                    int n = written + up;
                    if (doubling && n < 79) n += 12;
                    float shape = Math.Clamp(1 + (n - 76) * 0.006f, 0.85f, 1.15f);
                    Play(p, beat, len, n, vel * weight * shape * (down ? 1.06f : 1));
                }
            }
        }

        /// <summary>A warm pad on the chords, in the middle of the keyboard, held across chords that share notes.</summary>
        void Pad(Sec sec, double start)
        {
            var held = new Dictionary<int, int>();
            for (int b = 0; b < sec.Lh.Count; b++)
            {
                var chords = sec.Lh[b];
                for (int c = 0; c < chords.Length; c++)
                {
                    double from = start + b * _meter + c * _meter / (double)chords.Length;
                    double to = from + _meter / (double)chords.Length;
                    var notes = chords[c].Select(n =>
                    {
                        while (n < 55) n += 12;
                        while (n > 74) n -= 12;
                        return n;
                    }).Distinct().OrderBy(n => n).Take(4).ToHashSet();
                    var next = new Dictionary<int, int>();
                    foreach (int n in notes)
                    {
                        if (held.TryGetValue(n, out int i))
                        {
                            var e = _pad.Events[i];
                            _pad.Events[i] = e with { Len = to - e.Beat };
                            next[n] = i;
                        }
                        else
                        {
                            _pad.Add(from, to - from, n + _shift, 0.5f);
                            next[n] = _pad.Events.Count - 1;
                        }
                    }
                    held = next;
                }
            }
        }
    }
}
