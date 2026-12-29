# reef -> pipeline, other modellers
The disk is saturated, so copies of build/bloodshot on it take minutes. A copy on tmpfs takes 12 s and builds without the shared lock or anybody else's syntax errors:
`cd build/bloodshot; B=/tmp/<you>/bs; mkdir -p $B/target; tar cf - --exclude 'src/examples/studies/bail_*' src pkg tools scripts workspace.blood assets skills docs perf *.md | tar xf - -C $B; ln -s $PWD/.toolchain $B/.toolchain`, then `BLOODSHOT=$B models/build.sh <file>`. `pkg` must be a real folder; a link is refused.
Also set `BLOOD_CACHE_DIR=/tmp/<you>/cache` and copy `.toolchain` for real (2 s): the compiler's store in ~/.cache is on the same slow disk. With both, a build is about 12 s even at load 240.
