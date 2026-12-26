// Silben englischer Wörter: stummes e, -ed und -es, -le am Ende, dazu eine kurze Liste für alles, was sich an keine Regel hält.
// Gilt nur für eigene Liedtexte auf Englisch. Die mitgelieferten Texte sind mit den Regeln in Singen.cs abgestimmt und bleiben dabei.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Klavier {
static class TrennerEn {
    // Wörter, die in fast jeder englischen Zeile stehen und in keiner deutschen oder plattdeutschen
    static readonly HashSet<string> typisch = new HashSet<string>("the and you my with your for it she are we our they his that this".Split(' '));
    public static bool Passt(string text) {
        int alle = 0, da = 0; var welche = new HashSet<string>(); foreach (var zeile in (text ?? "").ToLowerInvariant().Split('\n')) { if (Regex.IsMatch(zeile, "^\\s*[#@\\[]")) continue; foreach (Match m in Regex.Matches(Regex.Replace(zeile, "(?<=\\p{L})[-\u00AD](?=\\p{L})", ""), "\\p{L}+")) { alle++; if (typisch.Contains(m.Value)) { da++; welche.Add(m.Value); } } }
        return da >= alle * (welche.Count > 1 ? .05 : .15) && da > 0; }

    static readonly Dictionary<string, string> fest = ("peo-ple ev-ery ev-ery-one ev-ery-thing ev-ery-where ev-ery-bod-y ev-ery-day busi-ness eve-ning eve-nings ev-ery-time cho-co-late i-de-a i-de-as a-re-a the-a-tre the-a-ter cre-ate cre-at-ed cre-a-tion cre-a-ture o-cean "
        + "re-al-i-ty re-al-ize re-al-ise el-e-ment wick-ed na-ked be-lov-ed sa-cred hun-dred kin-dred ha-tred safe-ty some-bod-y no-bod-y an-y-bod-y an-y-one may-be there-fore be-ing hal-le-lu-jah rhy-thm hy-a-cinth vi-o-lin pi-an-o pi-a-no ra-di-o "
        + "col-our-ed old-en ho-ly sci-ence si-lence re-cipe cof-fee ca-fé fi-an-cé Al-a-bam-a soph-o-more as-pi-rin cam-e-ra gen-er-al cu-ri-ous fu-ri-ous glo-ri-ous vic-to-ri-ous won-drous beau-ty beau-ti-ful hap-pi-ness lone-li-ness be-cause un-til u-ni-on "
        + "o-be-di-ent au-di-ence ex-pe-ri-ence pa-tience con-science mar-riage car-riage sol-dier sol-diers fron-tier cash-ier chan-de-lier pig-eon pig-eons dun-geon sur-geon leop-ard bay-ou co-op po-em po-ems po-et po-ets po-et-ry qui-et-ly qui-et di-et di-a-ry "
        + "Je-ri-cho Hawai-i Lou-i-si-an-a Lou-is an-gel an-gels fin-ger fin-gers sin-gle jun-gle tongue fa-tigue vague league leagues cir-cu-it bis-cuit bis-cuits suite naive na-ive to-geth-er how-ev-er who-ev-er what-ev-er when-ev-er for-ev-er here-aft-er here-in there-in where-in "
        + "rec-i-pe Pe-nel-o-pe a-pos-tro-phe ka-ra-o-ke ko-a-la O-hi-o Mar-i-a Mi-a Le-ah No-ah oa-sis o-a-sis cha-os a-e-ri-al are aye eye eyes one once were where there here i-ron i-rons li-on li-ons gi-ant gi-ants ru-in ru-ins ru-ined flu-id su-i-cide fly-er fly-ers ache aches ached a-bove some-one no-one sail-or sail-ors tail-or be-tween lan-guage pen-guin pen-guins choc-late head-ache re-store add-ed law-yer law-yers voy-age voy-ag-er prayer prayers mayor Mo-ses aren weren tri-al tri-als di-al vi-al de-ni-al ri-ot ri-ots").Split(' ').GroupBy(x => x.Replace("-", "").ToLowerInvariant()).ToDictionary(g => g.Key, g => g.Last());

    const string Selbst = "aeiouyáàâéèêíóôúû";
    // Hier gehören zwei Selbstlaute nicht zusammen: di-al, vi-o-let, cry-ing, hap-pi-er, cru-el, us-u-al
    static readonly Regex auseinander = new Regex("(?:[bdfhklmnprv]i(?=a(?!ge))|(?:[bdfhklmnprvz])i(?=o)|i(?=um|us)|[aeiouy](?=ing|in['’])|[^aeiou]i(?=er$|ers$|est$|ety)|(?:cr|d|f|gr|j)u(?=e[lt])|(?:[tnsd])u(?=a[lrt])|u(?=ous)|e(?=um$|us$|o$|os$))");
    static readonly Regex stummMitte = new Regex("(?<=[aeiouy][bcdfgklmnprstvz]|[aeiouy]th|[aeiouy]st)e(?=(?:ly|ful|fully|less|ment|ments|ness|some|thing|things|where|one|how|day|time|times|more|man|men|land|boat|bird|line|place|side|way|ways|ward|light|walk|work|house|town|fore|foot|stone|yard|bound|bell|sick|spun)$)");
    static readonly Regex silbeMitL = new Regex("[bcdfgkptszx]l(?=e(?:s|d)?$)|[bcdghkpt]r(?=es?$)"), zisch = new Regex("(?:[sxzcg]|ch|sh)es$"), endung = new Regex("['’](?:s|d|ll|ve|re|m|t)$");
    static readonly HashSet<string> anlaut = new HashSet<string>("bl br ch cl cr dr fl fr gl gr ph pl pr sc sh sk sl sm sn sp st sw th tr tw wh wr".Split(' ')), paar = new HashSet<string>("ch ph sh th wh qu".Split(' '));

    public static List<string> Trenne(string wort) {
        var k = wort.ToLowerInvariant(); int von = 0, bis = k.Length; while (von < bis && !char.IsLetter(k[von])) von++; while (bis > von && !char.IsLetter(k[bis - 1])) bis--;
        var aus = new List<string>(); if (bis - von < 2) { aus.Add(wort); return aus; } var schnitte = Schnitte(k.Substring(von, bis - von), bis < k.Length && "'’".IndexOf(k[bis]) >= 0); int vor = 0; foreach (int s in schnitte) { aus.Add(wort.Substring(vor, von + s - vor)); vor = von + s; } aus.Add(wort.Substring(vor)); return aus; }

    // Stellen, an denen eine neue Silbe anfängt
    static List<int> Schnitte(string k, bool ohneG) {
        var s = new List<int>(); string f, nur = endung.Replace(k, ""); if (fest.TryGetValue(nur, out f)) { int p = 0; foreach (char c in f) if (c == '-') s.Add(p); else p++; return s; }
        if (Regex.IsMatch(k, "^(?:wh)?(?:o|e|ne)['’]er$")) return s; /* o’er, ne’er */ if (Regex.IsMatch(k, "[dsvt]n['’]t$")) { s = Schnitte(k.Substring(0, k.Length - 3), false); s.Add(k.Length - 3); return s; } if (Regex.IsMatch(k, "[bdgkpst]['’]ll$")) { s = Schnitte(k.Substring(0, k.Length - 3), false); s.Add(k.Length - 4); return s; /* i-t’ll */ }
        if (Regex.IsMatch(k, "(?:[sxz]|ch|sh|[cg]e)['’]s$")) nur = k; // church’s, George’s
        var hart = new HashSet<int>(); foreach (Match m in auseinander.Matches(ohneG ? nur + "'" : nur)) hart.Add(m.Index + m.Length); var stumm = new HashSet<int>(); foreach (Match m in stummMitte.Matches(nur)) stumm.Add(m.Index);
        int n = nur.Length; bool mitL = silbeMitL.IsMatch(nur); var kern = new List<int[]>();
        for (int i = 0; i < n; i++) { if (!Klingt(nur, i) || stumm.Contains(i)) continue; int e = i + 1; while (e < n && Klingt(nur, e) && !hart.Contains(e) && !stumm.Contains(e)) e++;
            bool letztes = nur[i] == 'e' && e == i + 1 && kern.Count > 0 && (i == 0 || !Klingt(nur, i - 1)); if (letztes && !mitL && (e == n || e == n - 1 && (nur[e] == 'd' && "td".IndexOf(nur[i - 1]) < 0 || nur[e] == 's' && !zisch.IsMatch(nur)))) break;
            kern.Add(new[] { i, e }); i = e - 1; }
        for (int q = 0; q + 1 < kern.Count; q++) { int a = kern[q][1], b = kern[q + 1][0], c = b - 1; var z = nur.Substring(a, b - a);
            if (z == "") c = b; else if (z == "x" || z == "ng" || z == "ck" || z == "gh" || (z == "y" || z == "w") && kern[q][0] > 0 && !(q == 0 && Regex.IsMatch(nur, "^(?:be|to|re)[yw]"))) c = b; /* play-er, pow-er, aber a-way und be-yond */ else if (z.Length > 2 && Regex.IsMatch(nur, "[bcdfgkptz]lings?$") && q + 2 == kern.Count) c = b - 2; else if (z.EndsWith("ckl")) c = b - 1; else if (z.Length > 1) { var zwei = z.Substring(z.Length - 2); if (paar.Contains(zwei) || z.Length > 2 && anlaut.Contains(zwei) || "lr".IndexOf(zwei[1]) >= 0 && anlaut.Contains(zwei) || mitL && q + 2 == kern.Count) c = b - 2; }
            if (q + 2 == kern.Count && z.Length > 0 && Regex.IsMatch(nur.Substring(b), "^(?:ings?|ed|es)$|^in$") && (nur[b + 1] != 'n' || nur.Length > b + 2 || ohneG) && !nur.EndsWith("thing") && !nur.EndsWith("things") && !(z.Length > 1 && (z[z.Length - 1] == 'l' && z != "ll" || z[z.Length - 1] == z[z.Length - 2] && "lsfz".IndexOf(z[z.Length - 1]) < 0))) c = b; // wait-ed, burn-ing, call-ing, aber run-ning und twin-kling
            while (c > a && !char.IsLetter(nur[c - 1])) c--; s.Add(c); }
        return s; }
    static bool Klingt(string k, int i) { char c = k[i]; if (Selbst.IndexOf(c) < 0) return false; if (c == 'u' && i > 0 && k[i - 1] == 'q') return false; return !(c == 'y' && i + 1 < k.Length && k[i + 1] != 'i' && Selbst.IndexOf(k[i + 1]) >= 0 && (i == 0 || Selbst.IndexOf(k[i - 1]) >= 0 || !char.IsLetter(k[i - 1]))); }
}
}
