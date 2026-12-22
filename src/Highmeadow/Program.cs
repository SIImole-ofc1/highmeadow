using Highmeadow;

// "Highmeadow --update" checks GitHub for a newer version, installs it and restarts, without opening the game.
if (args.Contains("--update")) return Updater.RunFromCommandLine();

// "Highmeadow --music-check" (or --music-list, --music-wav) works on the music without opening the game.
if (args.Length > 0 && args[0] == "--scenery") return Highmeadow.Art.Scenery.Proof.Run(args);
if (args.Length > 0 && args[0].StartsWith("--music-")) return Highmeadow.Audio.Music.MusicTool.Run(args);

var dev = DevOptions.Parse(args);
using var game = new HighmeadowGame(dev);
game.Run();
return 0;
