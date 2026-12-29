using System;
using System.Globalization;

namespace Bail.Rules
{
    /// <summary>Numbers as people like to read them.</summary>
    public static class Fmt
    {
        static readonly CultureInfo C = CultureInfo.InvariantCulture; static readonly string[] Small = { "", " k", " m", " bn", " tn", " qd", " qn" };
        /// <summary>1,234 then 12.3 k, 4.56 m, 7.8 bn ... then letters aa, ab.</summary>
        public static string Coin(double v)
        {
            if (double.IsNaN(v)) return "0"; if (v < 0) return "-" + Coin(-v); if (double.IsInfinity(v)) return "plenty"; if (v < 10 && v != Math.Floor(v)) return (Math.Floor(v * 10) / 10).ToString("0.#", C); if (v < 10000) return Math.Floor(v).ToString("#,0", C);
            int e = 0; while (v >= 1000 && e < 700) { v /= 1000; e++; } if (v >= 999.5) { v /= 1000; e++; }
            string n = v < 10 ? Down(v, 100).ToString("0.00", C) : v < 100 ? Down(v, 10).ToString("0.0", C) : Down(v, 1).ToString("0", C); return n + (e < Small.Length ? Small[e] : " " + (char)('a' + (e - Small.Length) / 26 % 26) + (char)('a' + (e - Small.Length) % 26));
        }
        static double Down(double v, double k) => Math.Floor(v * k + 1e-9) / k;
        /// <summary>Litres, then baths (150 L), swimming pools (2.5 million L), lakes (300 billion L), then seas.</summary>
        public static string Litres(double v)
        {
            if (double.IsNaN(v) || v < 0) v = 0; if (v < 10) return v.ToString("0.0", C) + " L"; if (v < 3000) return Math.Floor(v).ToString("#,0", C) + " L"; if (v < 2.5e6 * 1.5) return Of(v / 150, "bath"); if (v < 3e11 * 1.5) return Of(v / 2.5e6, "swimming pool"); if (v < 3e17 * 1.5) return Of(v / 3e11, "lake"); return Of(v / 3e17, "sea");
        }
        static string Of(double n, string w) => (n < 10 ? n.ToString("0.0", C) : Coin(n)) + " " + w + "s";
        /// <summary>4.2 cm changes show: two decimals up to 100 m, then one.</summary>
        public static string Metres(double v) { if (double.IsNaN(v)) v = 0; return v.ToString(Math.Abs(v) < 100 ? "0.00" : Math.Abs(v) < 10000 ? "#,0.0" : "#,0", C) + " m"; }
        /// <summary>A drop or a speed: 4 cm, 1.2 m, 3 mm.</summary>
        public static string Drop(double v) { if (double.IsNaN(v)) v = 0; double a = Math.Abs(v); return a < .01 ? (v * 1000).ToString("0.#", C) + " mm" : a < 1 ? (v * 100).ToString("0.#", C) + " cm" : v.ToString("0.##", C) + " m"; }
        public static string Time(double s) { if (double.IsNaN(s) || s < 0) s = 0; if (s > 8.64e8) return "a very long time"; long t = (long)s; return t < 60 ? t + " s" : t < 3600 ? t / 60 + " min " + (t % 60).ToString("00") + " s" : t < 86400 ? t / 3600 + " h " + (t / 60 % 60).ToString("00") + " min" : t / 86400 + " d " + t / 3600 % 24 + " h"; }
    }
}
