# Puts the numbers from "bot/run.sh tune N costs" (build/rules/tuned.txt and the Lpm line on stdin) into Shop.cs and Sim.Flow.cs.
import re, sys, os
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__))) + "/game/Assets/Scripts/Rules/"
s = open(R + "Shop.cs").read(); lpm = [l for l in sys.stdin if "double[] Lpm" in l][-1].strip()
if len(sys.argv) > 1:
    for l in open(sys.argv[1]):
        p = l.split()
        if len(p) == 2: s = re.sub(r'(U\("%s", Kind\.\w+, \d, [\d.]+, )[\d.e+]+' % p[0], lambda m: m[1] + p[1], s)
        if len(p) == 3: s = re.sub(r'(Id = "%s".*?Cost = )[\d.e+]+(.*?Rate = )[\d.e+]+' % p[0], lambda m: m[1] + p[1] + m[2] + p[2], s)
    open(R + "Shop.cs", "w").write(s)
f = open(R + "Sim.Flow.cs").read(); f = re.sub(r"public static double\[\] Lpm = .*", lambda m: lpm, f); open(R + "Sim.Flow.cs", "w").write(f)
