namespace Highmeadow.Play;

/// <summary>What the dark says while the heart lies broken: a few hundred lines, one each time, never the same twice running.</summary>
public static class DeathLines
{
    static readonly string Written =
        "Life does not end here.|You can still continue.|The valley is not done with you.|Get up. The fields are waiting.|" +
        "This is not how your story ends.|The dark took you. Take yourself back.|Breathe. Then rise.|One more try.|" +
        "The soil remembers your hands.|Even broken hearts still beat.|The night was longer than you.|Not yet. Not like this.|" +
        "Someone still waits for you at home.|The seeds you planted are still growing.|Rise, farmer.|You fell. Everyone falls.|" +
        "Death is only a long night.|The bones won tonight. Not tomorrow.|Your story has more pages.|Mend it. Go on.|" +
        "The crows are not done laughing.|Your goat would miss you.|The morning will come anyway.|Pain is a teacher.|" +
        "Darkness is patient. So are you.|Stand up. Again.|The ground is cold. Get off it.|They hit hard. Hit harder.|" +
        "There is still light somewhere.|A heart can be put back together.|You are not finished.|Your lantern is still burning.|" +
        "The harvest needs you.|You have died a little. Live a lot.|The monsters will remember you.|The road goes on without fear.|" +
        "Fall seven times. Stand up eight.|This valley grows heroes slowly.|Even the oak was once cut down.|The river keeps flowing. So will you.|" +
        "Ashes make good soil.|Spring always comes back.|Close your eyes. Then open them.|The crypt keeps its dead. Not you.|" +
        "Tonight you lost. That is all.|The stars saw you fall. Let them see you rise.|Your sword is still sharp.|Don't let the skeletons gloat.|" +
        "Every scar is a lesson.|There is no shame in falling.|There is shame in staying down.|The farm is quiet without you.|" +
        "Pick yourself up like a fallen apple.|The well still has water.|The chickens still need feeding.|You owe the night a rematch.|" +
        "Death knocked. Don't answer.|You were brave. Be brave again.|Your heart broke. Hearts mend.|The fog lifts at dawn.|" +
        "Blood dries. Courage doesn't.|The valley chose you. Choose it back.|You have more lives than you think.|Not the end. A pause.|" +
        "Rest a moment. Only a moment.|The fight is not over.|They can break you. They can't keep you.|Return stronger.|" +
        "Your name is not on a tombstone yet.|The roots run deep. So do you.|Even winter ends.|Shake off the dirt.|" +
        "You are harder to kill than they hoped.|The ruins whisper your name.|Your story is still being written.|Light the torch again.|" +
        "The crops won't harvest themselves.|Get up before the slimes notice.|The dark is not forever.|Hold on.|" +
        "Somewhere a rooster is about to crow.|The meadow still blooms for you.|You fell in battle. That counts for something.|Try again, wiser.|" +
        "The gnomes are laughing. Make them stop.|You've survived worse winters.|A farmer never quits.|The plough is still in the shed.|" +
        "Your boots are not empty yet.|Heal. Return. Repeat.|The earth gave you back.|Wake up.|" +
        "The candle flickers but doesn't go out.|Courage is getting up.|The night monsters don't get the last word.|Bandage it. Move on.|" +
        "Even the moon sets.|This was only one night.|Your hands still know the way.|There is work to be done.|" +
        "The fire in you isn't out.|Some battles are lost. The war isn't.|You still have a home.|Sleep is not death.|" +
        "You blinked. Now open your eyes.|The hills still call your name.|Death is a doorway. Walk back through.|Grit your teeth.|" +
        "Your heart is cracked, not gone.|The village needs you.|The bones will rattle again. Be ready.|The dawn is closer than it looks.|" +
        "You are the farmer of Highmeadow.|Dust off your hat.|There is always tomorrow.|Tomorrow has room for you.|" +
        "Let the pain make you careful.|Let the pain make you angry.|The field forgives.|The stones remember the fallen. Not today.|" +
        "You still have seeds to plant.|You still have songs to hear.|Come back.|Come back to the light.|" +
        "The world is still turning.|Your shadow is still here.|You have friends in the village.|Mend the heart. Mend the fence. Go on.|" +
        "Monsters fear those who return.|You have walked through darker things.|The bell has not tolled for you.|Not today, death.|" +
        "Your fields are still green.|Your boots still fit.|You are allowed one bad night.|The blade remembers your grip.|" +
        "Breathe in. Breathe out. Stand.|A little rest, then the road.|Those bones were lucky.|Next time, bring a torch.|" +
        "Next time, eat something first.|Next time, run.|Next time, swing first.|Even heroes faint.|" +
        "You lived. Barely. Barely counts.|The ruins will wait for you.|The castle is still standing. So are you, almost.|The ground is not your bed.|" +
        "The fireflies are looking for you.|The bees still hum your name.|Your journey is not over.|There is more valley to see.|" +
        "The ghosts of the crypt are jealous. You get to go back.|You are not a ghost yet.|Hearts were made to be mended.|Life is stubborn. Be stubborn.|" +
        "It hurts. Go on anyway.|The pain fades. The farm stays.|The darkness blinked first.|Feel the sun coming.|" +
        "Every farmer falls in the mud sometimes.|The rain washes everything clean.|Your heart is still yours.|Hold the broken pieces together.|" +
        "There is a bed waiting for you.|A warm meal is waiting.|You still have gold in your pocket. Some of it.|Rise and shine.|" +
        "You were not alone out there.|They won the night. You win the morning.|Death is just a bad dream.|Wake from the bad dream.|" +
        "The scarecrow is still watching the crops.|Your tools are still where you left them.|The valley still needs a farmer.|Get back to work.|" +
        "Life is waiting outside this dark.|You still have tomorrow.|You still have time.|It isn't over until you say so.";

    static readonly string[] Starts = { "Rise", "Get up", "Stand", "Wake", "Breathe", "Mend", "Return", "Keep going", "Hold on", "Come back" };
    static readonly string[] Ends =
    {
        "the fields are waiting", "the night is almost over", "the valley still needs you", "your heart can heal",
        "the sun is coming", "this is not the end", "the dark cannot keep you", "there is more to grow",
        "your home is waiting", "they have not won", "the dawn is near", "you are not finished",
    };

    /// <summary>Every line: the written ones, then the spoken shapes ("Rise, farmer. The sun is coming.").</summary>
    public static readonly string[] All = Build();

    static string[] Build()
    {
        var list = Written.Split('|').ToList();
        foreach (var s in Starts)
            foreach (var e in Ends)
                list.Add($"{s}, farmer. {char.ToUpperInvariant(e[0])}{e[1..]}.");
        return list.Distinct().ToArray();
    }

    static int _last = -1;

    public static string Pick(Random rng)
    {
        int i;
        do i = rng.Next(All.Length); while (i == _last && All.Length > 1);
        _last = i;
        return All[i];
    }
}
