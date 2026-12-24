#!/bin/bash
# Plays the whole test bot on a release build, its parts side by side (five at a time), and prints what went wrong:
#   scripts/bot.sh [more options for the game, like --hitches]
# The logs go to build/bot, over the last run's.
set -u
cd "$(dirname "$0")/.."
dotnet build src/Highmeadow -c Release -v q -nologo | grep -E "error|Error" | sort -u
mkdir -p build/bot
PARTS="days fights ruins summons:1/2 summons:2/2 bosses victories growth pad ranks works brews shops friends talks quests girls powers music homestead guide stables"

play() {
    local part=$1 log
    log=build/bot/$(echo "$part" | tr ':/' '-_').log
    shift
    SECONDS=0
    src/Highmeadow/bin/Release/net11.0/Highmeadow --scene play --botonly "$part" "$@" > "$log" 2>&1
    echo "$part: $(grep -c '^bot: ok' "$log") ok, $(grep -c '^bot: FAIL' "$log") failed, $(grep -c '^HITCH' "$log") slow frames, ${SECONDS}s$(grep -q '^bot: done' "$log" || echo ', and it never finished')"
    grep "FAIL\|Unhandled\|   at Highmeadow" "$log"
    return 0
}
export -f play
echo "$PARTS" | tr ' ' '\n' | xargs -P 5 -I{} bash -c 'play "$@"' _ {} "$@"
