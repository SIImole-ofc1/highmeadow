using Highmeadow;

// "Highmeadow --update" checks GitHub for a newer version, installs it and restarts, without opening the game.
if (args.Contains("--update")) return Updater.RunFromCommandLine();

var dev = DevOptions.Parse(args);
using var game = new HighmeadowGame(dev);
game.Run();
return 0;
