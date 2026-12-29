# Puts the numbers from "bot/run.sh tune N costs" (build/rules/tuned.txt and tuned.txt.lpm) into the rules.
#   bot/run.sh tune 60 costs; python3 bot/apply.py build/rules/tuned.txt < build/rules/tuned.txt.lpm
import re, sys, os
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__))) + "/game/Assets/Scripts/Rules/"
def edit(name, change):
    s = open(R + name).read(); t = change(s); open(R + name, "w").write(t)
def shop(s):
    for l in open(sys.argv[1]):
        k, v = l.strip().split(" ", 1)
        s = re.sub(r'(U\("%s", Kind\.\w+, \d, [\d.]+, )[\d.e+]+' % k, lambda m: m[1] + v, s) if k != "pontoon" else s
        s = re.sub(r'(Id = "%s".*?Cost = )[\d.e+]+' % k, lambda m: m[1] + v, s)
    return s
if len(sys.argv) > 1:
    edit("Shop.cs", shop); p = [l.strip().split(" ", 1)[1] for l in open(sys.argv[1]) if l.startswith("pontoon ")][0]
    edit("Sim.cs", lambda s: re.sub(r"PontoonCost = \{[^}]*\}", "PontoonCost = { " + p + " }", s))
lpm = [l for l in sys.stdin if "double[] Lpm" in l][-1].strip()
edit("Sim.Flow.cs", lambda s: re.sub(r"public static double\[\] Lpm = .*", lambda m: lpm, s))
