using Highmeadow;

var dev = DevOptions.Parse(args);
using var game = new HighmeadowGame(dev);
game.Run();
