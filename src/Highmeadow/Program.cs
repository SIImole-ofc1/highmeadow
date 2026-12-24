using Highmeadow;

// "Highmeadow --update" checks GitHub for a newer version, installs it and restarts, without opening the game.
if (args.Contains("--update")) return Updater.RunFromCommandLine();

// "Highmeadow --music-check" (or --music-list, --music-wav) works on the music without opening the game.
if (args.Length > 0 && args[0] == "--tones") return Highmeadow.Audio.TonesProof.Run(args);
if (args.Length > 0 && args[0] == "--scenery") return Highmeadow.Art.Scenery.Proof.Run(args);
if (args.Length > 0 && args[0] == "--overlook") return Highmeadow.Art.Scenery.Proof.Look(args);
if (args.Length > 0 && args[0] == "--titleart") return Highmeadow.Art.BoughBoards.Proof(args);
if (args.Length > 0 && args[0] == "--lairs") return Highmeadow.Art.Scenery.Lairs.Show(args);
if (args.Length > 0 && args[0] == "--lettering") return Highmeadow.Engine.Lettering.Proof(args);
if (args.Length > 0 && args[0] == "--cutouts") return Highmeadow.Art.CutoutProof.Run(args);
if (args.Length > 0 && args[0] == "--book") return Highmeadow.Art.BookProof.Run(args);
if (args.Length > 0 && args[0] == "--rucksack") return Highmeadow.Art.Rucksack.Proof(args);
if (args.Length > 0 && args[0] == "--signpost") return Highmeadow.Art.Signpost.Proof(args);
if (args.Length > 0 && args[0] == "--notices") return Highmeadow.Art.Notices.Proof(args);
if (args.Length > 0 && args[0] == "--windows") return Highmeadow.Art.Frames.Proof(args);
if (args.Length > 0 && args[0] == "--victoryart") return Highmeadow.Art.VictoryArt.Proof(args);
if (args.Length > 0 && args[0] == "--growthart") return Highmeadow.Art.GrowthArt.Proof(args);
if (args.Length > 0 && args[0] == "--placeart") return Highmeadow.Art.PlaceArt.Proof(args);
if (args.Length > 0 && args[0] == "--deathart") return Highmeadow.Art.DeathArt.Proof(args);
if (args.Length > 0 && args[0] == "--markart") return Highmeadow.Art.MarkArt.Proof(args);
if (args.Length > 0 && args[0] == "--shopsigns") return Highmeadow.Art.ShopSigns.Proof(args);
if (args.Length > 0 && args[0] == "--padsigns") return Highmeadow.Engine.PadSigns.Proof(args);
if (args.Length > 0 && args[0] == "--tome") return Highmeadow.Art.Tome.Proof(args);
if (args.Length > 0 && args[0].StartsWith("--music-")) return Highmeadow.Audio.Music.MusicTool.Run(args);

var dev = DevOptions.Parse(args);
if (dev.Unknown is { } what)
{
    Console.Error.WriteLine($"Highmeadow doesn't know the option {what}.");
    return 2;
}
using var game = new HighmeadowGame(dev);
game.Run();
return 0;
