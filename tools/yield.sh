#!/bin/bash
# While it runs, model compiles, bakes and renders of this project step back so that the Unity build gets the processor:  tools/yield.sh [seconds]
E=$((SECONDS + ${1:-1500})); G=$(cut -d: -f3 /proc/self/cgroup)
while [ $SECONDS -lt $E ]; do
  for p in $(cat "/sys/fs/cgroup$G/cgroup.procs"); do read -r c < /proc/$p/comm 2>/dev/null || continue
    case "$c" in blood|clang*|ld|ld.lld|lld|bail_*|pack|bakeao|look*|celadon|magick|python*|b2|view|chrome|node) [ "$(ps -o ni= -p $p)" -lt 15 ] 2>/dev/null && renice -n 19 -p $p > /dev/null 2>&1;;    Bail.x86_64|kwin_wayland|Xwayland) pgrep -f "Unity -batchmode -projectPath $PWD" > /dev/null && [ "$(ps -o ni= -p $p)" -lt 15 ] 2>/dev/null && renice -n 15 -p $p > /dev/null 2>&1;;
    dotnet) grep -qa "Bot.dll" /proc/$p/cmdline 2>/dev/null && renice -n 19 -p $p > /dev/null 2>&1;; esac; done; sleep 2; done
