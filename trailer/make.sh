#!/bin/bash
# Cuts the trailer from real captures:  trailer/make.sh            needs build/captures/t*.mp4 (see SHOTS.md) and ffmpeg
#   -> site/assets/trailer.mp4, site/assets/trailer-poster.jpg, press/loop.mp4, and switches the trailer on in site/assets/media.json
#   MUSIC=<file> OFFSET=<seconds into it>   POSTER=<seconds, default 11>   DRAFT=1 half size and quick   LOOP="clip clip ..." for the press loop
set -euo pipefail
R="$(cd "$(dirname "$0")/.." && pwd)"; C="$R/build/captures"; A="$R/trailer/art"; T="$R/build/trailer"; S="$R/site/assets"; mkdir -p "$T"; rm -f "$T"/seg-*.mp4
[ -f "$A/title.png" ] || "$R/trailer/captions.sh"
FPS=60; CRF=19; PRE=medium; SIZE=1920:1080; [ "${DRAFT:-0}" = 1 ] && { FPS=30; CRF=26; PRE=veryfast; SIZE=960:540; }
# clip | seconds | level at the start | level at the end
SHOTS="t01-boat|4|0|0
t02-scoop|3|0|0.4
t03-throw|3.5|0.4|3
t04-rooftops|3.5|3|24
t05-clean|3|24|32
t06-street|4|32|46
t07-line|3.5|46|75
t08-kelp|3.5|75|120
t09-fleet|4|120|330
t10-trench|4|330|780
t11-chain|3|780|840"
N=0; TOTAL=0; : > "$T/list.txt"; LAST=
enc=(-an -r "$FPS" -c:v libx264 -crf 12 -preset veryfast -pix_fmt yuv420p)
# The level falls with an ease in the first 1.2 s of a shot; the strip is 8 px a metre and the marker stands still at the middle.
gauge() { echo "-8*($1+($2-($1))*(1-pow(1-min(t/1.2,1),3)))"; }
while IFS='|' read -r n s a b <&3; do
  f="$C/$n.mp4"; [ -f "$f" ] || { echo "skipped: no build/captures/$n.mp4"; continue; }
  have=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$f"); st=$(awk -v h="$have" -v s="$s" 'BEGIN{x=h-s-.05; print (x<0?0:(x>.5?.5:x))}'); N=$((N+1)); o="$T/seg-$(printf %02d $N).mp4"
  base="[0:v]trim=start=$st:duration=$s,setpts=PTS-STARTPTS,scale=1920:1080:force_original_aspect_ratio=increase,crop=1920:1080,setsar=1,fps=$FPS,tpad=stop_mode=clone:stop_duration=1[v];[1:v]format=rgba[g];[v][g]overlay=x=0:y='$(gauge "$a" "$b")':eval=frame[w];[w][2:v]overlay=x=0:y=510[x]"
  if [ -f "$A/$n.png" ]; then e=$(awk -v s="$s" 'BEGIN{print s-.35}'); ffmpeg -v error -y -i "$f" -loop 1 -i "$A/gauge.png" -loop 1 -i "$A/mark.png" -loop 1 -i "$A/$n.png" -filter_complex "$base;[3:v]format=rgba,fade=in:st=.25:d=.35:alpha=1,fade=out:st=$e:d=.3:alpha=1[c];[x][c]overlay=x=0:y='26*pow(1-min(max(t-.25,0)/.5,1),3)':eval=frame,scale=$SIZE[o]" -map '[o]' -t "$s" "${enc[@]}" "$o"
  else ffmpeg -v error -y -i "$f" -loop 1 -i "$A/gauge.png" -loop 1 -i "$A/mark.png" -filter_complex "$base;[x]scale=$SIZE[o]" -map '[o]' -t "$s" "${enc[@]}" "$o"; fi
  echo "file '$o'" >> "$T/list.txt"; TOTAL=$(awk -v a="$TOTAL" -v b="$s" 'BEGIN{print a+b}'); LAST="$f"; echo "$n  $s s"
done 3<<< "$SHOTS"
[ "$N" -gt 0 ] || { echo "nothing to cut: film the shots in trailer/SHOTS.md first"; exit 1; }
# Title: the first shot again (the boat, the vane, the moon), going soft, with the name over it.
BACK="$C/t01-boat.mp4"; [ -f "$BACK" ] || BACK="$LAST"
ffmpeg -v error -y -sseof -1 -i "$BACK" -loop 1 -i "$A/title.png" -filter_complex "[0:v]trim=duration=.9,setpts=PTS-STARTPTS,scale=1920:1080:force_original_aspect_ratio=increase,crop=1920:1080,setsar=1,fps=$FPS,gblur=sigma=5,eq=brightness=-.10:saturation=1.05,tpad=stop_mode=clone:stop_duration=6,fade=in:d=.4[v];[1:v]format=rgba,fade=in:st=.3:d=.4:alpha=1[c];[v][c]overlay=0:0,fade=out:st=4.2:d=.8,scale=$SIZE[o]" -map '[o]' -t 5 "${enc[@]}" "$T/seg-99.mp4"
echo "file '$T/seg-99.mp4'" >> "$T/list.txt"; TOTAL=$(awk -v a="$TOTAL" 'BEGIN{print a+5}')
MUSIC="${MUSIC:-$(ls "$C"/music.{wav,ogg,mp3,flac} 2>/dev/null | head -1 || true)}"
[ -n "$MUSIC" ] || MUSIC=$(find "$R/game/Assets/Resources/Audio" -type f \( -name '*.ogg' -o -name '*.wav' -o -name '*.mp3' \) -printf '%s %p\n' 2>/dev/null | sort -rn | head -1 | cut -d' ' -f2-)
end=$(awk -v t="$TOTAL" 'BEGIN{print t-2.2}'); v=(-c:v libx264 -crf "$CRF" -preset "$PRE" -profile:v high -pix_fmt yuv420p -maxrate 9M -bufsize 18M -movflags +faststart)
if [ -n "$MUSIC" ]; then echo "music: ${MUSIC#"$R"/}"; ffmpeg -v error -y -f concat -safe 0 -i "$T/list.txt" -stream_loop -1 -ss "${OFFSET:-0}" -i "$MUSIC" -filter_complex "[1:a]aresample=48000,afade=in:d=.15,afade=out:st=$end:d=2.2,loudnorm=I=-15:TP=-1.5:LRA=11[a]" -map 0:v -map '[a]' -t "$TOTAL" "${v[@]}" -c:a aac -b:a 160k -ar 48000 "$T/trailer.mp4"
else echo "no music found: the trailer is silent"; ffmpeg -v error -y -f concat -safe 0 -i "$T/list.txt" "${v[@]}" "$T/trailer.mp4"; fi
cp "$T/trailer.mp4" "$S/trailer.mp4"; echo '{ "trailer": true }' > "$S/media.json"
P=$(awk -v p="${POSTER:-11}" -v t="$TOTAL" 'BEGIN{print (p<t-5?p:t/3)}'); ffmpeg -v error -y -ss "$P" -i "$T/trailer.mp4" -frames:v 1 -vf scale=1920:1080 -q:v 3 "$S/trailer-poster.jpg"
# Eight silent seconds for the shared site, under 4 MB
: > "$T/loop.txt"; k=0; for n in ${LOOP:-t03-throw t04-rooftops t06-street t09-fleet}; do [ -f "$C/$n.mp4" ] || continue; k=$((k+1)); ffmpeg -v error -y -ss .6 -t 2 -i "$C/$n.mp4" -vf scale=1280:720:force_original_aspect_ratio=increase,crop=1280:720,fps=30 -an -c:v libx264 -crf 14 -preset veryfast -pix_fmt yuv420p "$T/loop-$k.mp4"; echo "file '$T/loop-$k.mp4'" >> "$T/loop.txt"; done
[ "$k" -gt 0 ] && ffmpeg -v error -y -f concat -safe 0 -i "$T/loop.txt" -an -c:v libx264 -crf 25 -maxrate 3.4M -bufsize 5M -preset slow -pix_fmt yuv420p -movflags +faststart "$R/press/loop.mp4"
ls -la "$S/trailer.mp4" "$S/trailer-poster.jpg" "$R/press/loop.mp4" | awk '{print $5, $9}' | sed "s#$R/##"; echo "$N shots, $TOTAL s"
