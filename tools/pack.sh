#!/bin/bash
# Bakes shade into models and packs them for Unity:  tools/pack.sh [names]   (no names: every build/models/*.bsm newer than its packed file; ALL=1: every one)
R="$(cd "$(dirname "$0")/.." && pwd)"; O="$R/game/Assets/Resources/Models"; X="$R/build/pipeline/pack"; mkdir -p "$O" "$R/build/pipeline"
W="$R/build/ram"; [ -d "$W" ] || W="$R/build/pipeline"; W="$W/packed"; mkdir -p "$W"
exec 8>"$W.lock"; flock 8
if [ ! -x "$X" ] || [ "$R/tools/pack.c" -nt "$X" ]; then
  # clang needs libomp for threads; where it is missing gcc has its own.
  M=; C=clang; echo 'int main(){return 0;}' > "$R/build/pipeline/omp.c"; if clang -fopenmp "$R/build/pipeline/omp.c" -o "$R/build/pipeline/omp" 2>/dev/null; then M=-fopenmp; elif command -v gcc > /dev/null; then C=gcc M=-fopenmp; fi
  $C -O3 -march=native -ffast-math -fno-finite-math-only -Wno-unknown-pragmas $M "$R/tools/pack.c" -o "$X.new" -lm && mv "$X.new" "$X" || exit 1
fi
if [ $# = 0 ]; then for f in "$R"/build/models/*.bsm; do [ -e "$f" ] || continue; n=$(basename "$f" .bsm); [ -z "$ALL" ] && [ "$W/$n.bytes" -nt "$f" ] && [ "$W/$n.bytes" -nt "$R/models/materials.txt" ] && [ -f "$O/$n.bytes" ] || set -- "$@" "$n"; done; fi
[ $# -gt 0 ] || { echo "all packed"; exit 0; }
export OMP_WAIT_POLICY=passive OMP_NUM_THREADS=${THREADS:-24}   # more than there are cores: the machine is shared
# Packed in memory first, then copied: many small writes into the project would wait for the disk one by one.
"$X" "$R/models/materials.txt" "$R/build/models" "$W" "$@"; C=$?
for n in "$@"; do [ -f "$W/$n.bytes" ] && ! cmp -s "$W/$n.bytes" "$O/$n.bytes" && echo "$n"; [ -f "$W/$n.bytes" ] || rm -f "$O/$n.bytes"; done | xargs -r -P 8 -I{} cp "$W/{}.bytes" "$O/{}.bytes"; exit $C
