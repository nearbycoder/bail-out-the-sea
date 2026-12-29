#!/bin/bash
# Draws the trailer's lettering with the site's own fonts:  trailer/captions.sh   -> trailer/art/*.png (transparent). Needs rsvg-convert.
set -euo pipefail
R="$(cd "$(dirname "$0")/.." && pwd)"; O="$R/trailer/art"; T="$R/build/trailer"; mkdir -p "$O" "$T/cache"
cat > "$T/fonts.conf" <<X
<?xml version="1.0"?><!DOCTYPE fontconfig SYSTEM "fonts.dtd"><fontconfig><dir>$R/site/fonts</dir><cachedir>$T/cache</cachedir></fontconfig>
X
export FONTCONFIG_FILE="$T/fonts.conf"
SH='<filter id="s" x="-20%" y="-40%" width="140%" height="200%"><feGaussianBlur in="SourceAlpha" stdDeviation="14"/><feMerge><feMergeNode/><feMergeNode in="SourceGraphic"/></feMerge></filter>'
svg() { local f="$1" w="$2" h="$3"; { echo "<svg xmlns='http://www.w3.org/2000/svg' width='$w' height='$h' viewBox='0 0 $w $h'><defs>$SH</defs>"; cat; echo "</svg>"; } > "$T/$f.svg"; rsvg-convert "$T/$f.svg" -o "$O/$f.png"; echo "trailer/art/$f.png"; }
say() { local f="$1"; shift; local y=$((950-($#-1)*122)); { echo "<g font-family='Bevan' font-size='112' letter-spacing='-1' fill='#f4ead3' filter='url(#s)'>"; for l in "$@"; do echo "<text x='190' y='$y'>$l</text>"; y=$((y+122)); done; echo "</g>"; } | svg "$f" 1920 1080; }
say t01-boat "The sea is" "1,000 metres deep."
say t02-scoop "You have a bucket."
say t04-rooftops "Throw it" "somewhere else."
say t06-street "There was a city" "under there."
say t07-line "Get help."
say t09-fleet "Get a bigger bucket."
say t10-trench "It gets dark."
svg title 1920 1080 <<X
<g fill="#f4ead3" filter="url(#s)"><g font-family="Bevan" font-size="236" letter-spacing="-5"><text x="184" y="400">Bail Out</text><text x="184" y="640">the Sea</text></g><text x="194" y="748" font-family="Besley" font-weight="600" font-size="46">Free in your browser, and on Windows, Mac, Linux and Android</text></g>
<rect x="190" y="812" width="1130" height="108" rx="54" fill="#c8371f"/><text x="755" y="882" text-anchor="middle" font-family="Besley" font-weight="700" font-size="50" fill="#fff8ea">nearbycoder.github.io/bail-out-the-sea</text>
X
# The tide gauge: 1,000 m at 8 px a metre, with half a window above and below.
{ echo '<rect width="100" height="9080" fill="#f1e6cd"/><rect x="100" width="4" height="9080" fill="#0e3b40"/>'; awk 'BEGIN{for(m=0;m<=1000;m+=2){y=540+m*8;w=(m%4)?11:30;printf "<rect x=\"%d\" y=\"%d\" width=\"%d\" height=\"16\" fill=\"#0e3b40\"/>",100-w,y,w;if(m%10==0)printf "<text x=\"62\" y=\"%d\" text-anchor=\"end\" font-family=\"Bevan\" font-size=\"23\" fill=\"#c8371f\">%d</text>\n",y+8,m}}'; } | svg gauge 104 9080
svg mark 120 60 <<< '<path d="M0 2H98L118 30L98 58H0Z" fill="#c8371f"/><path d="M14 30H88" stroke="#fff8ea" stroke-width="5" stroke-linecap="round"/>'
