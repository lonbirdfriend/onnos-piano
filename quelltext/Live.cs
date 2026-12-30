// Live: derselbe Song zum Spielen. Kachel = Spur mal Teil. Jede Spur hat einen eigenen Ablauf, der in ihrer Kachel im Kreis läuft. Regeln in arbeit/studio-konzept.md, Abschnitt 4
//
// Es gibt nur eine Zahl: die Schläge, seit der führende Teil gestartet ist. Daraus ergibt sich für jede Kachel, wo sie steht, und jeder Wechsel liegt auf einem ganzen Takt.
// Die Abläufe laufen weiter in den Schlägen der Zeitleiste. Darum gelten Verläufe, Effekte und Feinheiten ohne Umrechnen.
// Die Oberfläche baut im eigenen Faden ein fertiges Bild von dem, was gelten soll. Der Klangfaden tauscht es auf dem Takt ein und fasst sonst nichts an
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
partial class Ablauf {
    // Für eine Spur in Live. Was zuletzt an einen Kanal ging, wissen alle gemeinsam, denn ein Kanal gehört immer nur einem zur Zeit
    public Ablauf(Ablauf q) { k = q.k; pegel = q.pegel; versatz = q.versatz; gesetzt = q.gesetzt; mitten = q.mitten; bunt = q.bunt; pegelEcho = q.pegelEcho; war = q.war; gefahren = q.gefahren; fremd = q.fremd; Bereit = q.Bereit; Schlag = q.Schlag; Rate = q.Rate; Dauer = q.Dauer; Tempo = q.Tempo; Um = q.Um; Fertig = true; Bis = 1e9; }
    // Neue Töne mitten im Lauf: Ab hier ist noch nichts angeschlagen. Endete der letzte Schritt genau auf einem Ton, käme der sonst ein zweites Mal
    double schwelle = double.NaN; public double Schwelle { get { return !double.IsNaN(schwelle) ? schwelle : idx > 0 && idx <= F.Length && F[idx - 1].T > Pos - 1e-6 ? F[idx - 1].T + 1e-8 : Pos - 1e-6; } } int Ab(double g) { return Such(g + 1e-7); }
    public void Rueck(double um) { schwelle = Schwelle + um; Pos += um; } // Die Musik ist auf der Zeitleiste umgezogen, was klingt, klingt weiter. Danach kommt Neu
    public void Setze(SEr[] f, double p, double ab = double.NaN) { F = f; Pos = p; Fertig = false; schwelle = double.NaN; idx = double.IsNaN(ab) ? Such(p) : Ab(ab); }
    // Alles, was gerade klingt, zieht hierher um. Töne und Echos merken sich ihr Ende auf der Uhr ihres Ablaufs
    public void Uebernimm(Ablauf q, HashSet<int> kan, int spur) {
        double um = m - q.m; for (int i = 0; i < q.aus.Count; i++) { var a = q.aus[i]; if (!kan.Contains(a.K) && !kan.Contains(a.K - Studio.EchoAb)) continue; a.T += um; a.Ab += um; aus.Add(a); q.aus.RemoveAt(i--); }
        for (int i = 0; i < q.echo.Count; i++) { var e = q.echo[i]; if (!kan.Contains(e.K - Studio.EchoAb)) continue; e.T += um; echo.Add(e); q.echo.RemoveAt(i--); } int p = Platz(spur); if (nach[p] = q.nach[p]) nachda = true; }
    public bool Kante; /* am Ende ist Schluss: Was über den Schlussstrich in eine Idee hinein klänge, hört dort auf */ public void Loslassen() { for (int i = aus.Count - 1; i >= 0; i--) if (aus[i].K < Studio.EchoAb + Studio.ErsterKanal) { k.Aus(aus[i].K, aus[i].Ton); aus.RemoveAt(i); } } // Echos klingen zu Ende
    // Was hier gerade gehalten würde, klingt gleich mit. Bei Schlägen vom Schlagzeug wäre das ein Schlag zu viel
    public void Mitten(HashSet<int> ohne) { for (int i = 0; i < idx; i++) { var n = F[i]; if (n.Zug == 0 && !n.Fahne && n.T + n.D > Pos + .2 && !ohne.Contains(n.K) && !(Spuren != null && n.Spur < Spuren.Count && Studio.Schweigt(Spuren, n.Spur))) An(n.K, n.Ton, n.V, m + n.T + n.D - Pos, n); } }
}

partial class Studio {
    LiveSpiel live; public LiveSpiel Live { get { return live ?? (live = new LiveSpiel(this)); } }
    int[] ersatz; bool ersatzZieht; // nur beim Aufschreiben einer Kachel: Akkorde vom führenden Teil statt der eigenen
    // Was sonst der eine Ablauf macht, machen hier alle
    void Stille(Func<int, bool> welche = null) { lauf.Still(welche); if (live != null) live.Stille(welche); } void Vergessen(int kan) { lauf.Vergiss(kan); }

    internal partial class LiveSpiel {
        // ---------- Bild: wer führt und was jede Spur spielt, mit fertig aufgeschriebenen Tönen. Ändert sich nie mehr, nur die Verweise auf Teile ziehen beim Umbauen mit ----------
        class Plan { public SongTeil F; public SongTeil[] W = new SongTeil[MaxSpuren]; public int Zahl; public Plan Kopie() { return new Plan { F = F, W = (SongTeil[])W.Clone(), Zahl = Zahl }; } public bool Gleich(Plan p) { return F == p.F && W.SequenceEqual(p.W); } } // W: null = still
        class Kachel { public int Von, Takte; public SEr[][] F; public bool Leer, Zieht; public double[] Tritte; public Stoff S; public string Bild; }
        class Bild { public Plan P; public int Von, Takte; public int[] H; public Kachel[] K = new Kachel[MaxSpuren]; public HashSet<int>[] Kan = new HashSet<int>[MaxSpuren]; public HashSet<int> Beat; public bool Neustart; }
        readonly Studio s; readonly Ablauf[] a = new Ablauf[MaxSpuren]; Bild jetzt, bald; bool an, endet, frisch; double T, bestellt; int takt, zaehler, ziel; SongTeil her; bool neuZuordnen; readonly Dictionary<string, Kachel> fertig = new Dictionary<string, Kachel>(); static readonly SEr[] leer = new SEr[0];
        public LiveSpiel(Studio s) { this.s = s; for (int i = 0; i < a.Length; i++) a[i] = new Ablauf(s.lauf); foreach (var x in a) { var l = x; l.SeitTrommel = p => SeitTrittBei(l, p); } }

        // Wo eine Kachel steht: Passen die Längen zusammen, läuft die längere durch, sonst fängt jede mit der Runde des führenden Teils neu an
        static void Ort(int lk, int lf, int takt, out int runde, out int o) { bool passt = lk % lf == 0 || lf % lk == 0; int t = takt % (passt ? Math.Max(lk, lf) : lf); runde = t / lk; o = t % lk; }
        static string Platzname(int spur, int teil) { return spur + "|" + teil; }

        Bild Baue(Plan p) {
            var b = new Bild { P = p, Von = p.F.Von, Takte = p.F.Takte, H = s.Harmonie.Skip(p.F.Von).Take(p.F.Takte).ToArray(), Beat = new HashSet<int>() }; for (int i = 0; i < MaxSpuren; i++) b.Kan[i] = new HashSet<int>(); foreach (var x in s.kanal) b.Kan[int.Parse(x.Key.Substring(0, x.Key.IndexOf('|')))].Add(x.Value); int c; foreach (var x in s.Bausteine) if (x.M.Beat || x.M.Mit.Gruppe == "Trommeln") { var i = s.Klingt(x); if (s.kanal.TryGetValue(Schluessel(x, i), out c)) b.Beat.Add(c); }
            for (int i = 0; i < s.Spuren.Count && i < MaxSpuren; i++) if (p.W[i] != null) b.K[i] = Hole(i, p.W[i], p.F); return b; }
        Kachel Hole(int spur, SongTeil t, SongTeil f) {
            Kachel r; var name = spur + "|" + t.Von + "|" + f.Von; if (fertig.TryGetValue(name, out r)) return r; int lk = t.Takte, lf = f.Takte; r = new Kachel { Von = t.Von, Takte = lk, Zieht = t != f && Gezogen(spur, t), Leer = !s.HatWas(spur, t) }; double von = t.Start, bis = t.Ende;
            int runden = t == f || lk >= lf ? 1 : (lf + lk - 1) / lk; r.F = new SEr[runden][]; var da = new Dictionary<string, SEr[]>(); for (int n = 0; n < runden; n++) {
                if (r.Leer) { r.F[n] = leer; continue; } var h = (int[])s.Harmonie.Clone(); if (t != f) { for (int j = 0; j < lk; j++) h[t.Von + j] = s.Harmonie[f.Von + (n * lk + j) % lf]; for (int j = 0; j < t.Von; j++) h[j] = h[t.Von]; } var bild = string.Join("", h.Skip(t.Von).Take(lk).Select(x => x.ToString()).ToArray()); if (da.TryGetValue(bild, out r.F[n])) continue; int c;
                try { s.ersatz = t == f ? null : h; s.ersatzZieht = r.Zieht; da[bild] = r.F[n] = s.Toene((b, i) => s.kanal.TryGetValue(Schluessel(b, i), out c) ? c : -1, b => b.Spur == spur && b.Start < bis - 1e-6 && b.Ende > von + 1e-6).Where(x => x.T < bis - 1e-7 && (x.T >= von - 1e-7 || x.T + x.D > von + .05)).ToArray(); } finally { s.ersatz = null; s.ersatzZieht = false; } }
            r.Tritte = r.F[0].Where(x => (x.Ton == 35 || x.Ton == 36) && x.T >= von - 1e-7 && s.Bausteine.Any(b => b.Spur == spur && b.M.Beat && x.T >= b.Start - 1e-6 && x.T < b.Ende)).Select(x => x.T).ToArray(); if (schreibt && !r.Leer) { r.Bild = s.TeilBild(spur, t); r.S = s.Schnitt(spur, t.Von, lk, true); foreach (var x in stoffe) if (x.Key == spur + "|" + r.Bild) { r.S = x.Value; break; } stoffe[spur + "|" + r.Bild] = r.S; } return fertig[name] = r; }
        Plan Spalte(SongTeil f, Plan bisher) { var p = new Plan { F = f, Zahl = s.Spuren.Count }; for (int i = 0; i < p.Zahl; i++) p.W[i] = bisher != null && LaeuftWeiter(i, f) && !s.HatWas(i, f) ? bisher.W[i] : f; return p; } // Leere Kacheln vom führenden Teil laufen leer mit: Wird eine gefüllt, ist sie sofort zu hören

        // ---------- Klangfaden, alles im Schloss ----------
        public bool Laeuft { get { return an || endet; } }
        void Stimme(int i, bool gleich) { // gleich: dieselbe Kachel wie eben. Steht sie schon richtig, klingt sie ungestört weiter
            var l = a[i]; var n = jetzt.K[i]; if (n == null) { if (!l.Fertig) { l.Loslassen(); l.F = leer; l.Fertig = true; } return; } int r, o; Ort(n.Takte, jetzt.Takte, takt, out r, out o); double p = (n.Von + o) * Takt + T - takt * Takt; var f = n.F[r % n.F.Length];
            if (gleich && !l.Fertig && Math.Abs(l.Pos - p) < 1e-6) { if (l.F != f) { l.Pos = p; l.Neu(f); } else l.Pos = p; return; } l.Loslassen(); l.Setze(f, p); l.Stelle(p); l.Mitten(jetzt.Beat); }
        public void Beginne() { takt = 0; T = 0; frisch = true; ausklang = false; Spiegle(); }
        public double Schritt(double d) { // was übrig bleibt, wenn der Song übernimmt
            if (s.vorlauf > 0) { double alt = s.vorlauf; s.vorlauf -= d; if (s.vorlauf > 0) { if (Math.Ceiling(s.vorlauf) != Math.Ceiling(alt)) s.Klick(false); return 0; } d = -s.vorlauf; s.vorlauf = 0; if (s.Metronom) s.Klick(true); }
            if (frisch) { frisch = false; for (int i = 0; i < MaxSpuren; i++) { a[i].Fertig = true; Stimme(i, false); } AufBeginn(); Notiere(true); }
            while (d > 1e-12) { double rest = (takt + 1) * Takt - T; bool grenze = d >= rest - 1e-9; double x = grenze ? Math.Max(0, rest) : d; if (x > 1e-12) for (int i = 0; i < MaxSpuren; i++) if (!a[i].Fertig || a[i].Klingt) a[i].Vor(x); bool klick = s.aufnahme != null && !aufWartet && s.Metronom;
                if (!grenze) { if (klick && Math.Floor(T + x) != Math.Floor(T)) s.Klick(false); T += x; break; } d -= x; T = ++takt * Takt; if (Grenze()) return Math.Max(0, d); if (klick && s.aufnahme != null) s.Klick(true); }
            Spiegle(); Horche(); if (ausklang) Ausklingen(); return 0; }
        bool Grenze() {
            bool runde = takt % jetzt.Takte == 0, spalte = bald != null && bald.Neustart, nahm = s.aufnahme != null; if (s.aufnahme != null && !aufWartet && (T - aufAb >= s.aufnahme.Lang - 1e-6 || spalte)) AufEnde(); if (endet && runde) { InSong(ziel * Takt, false); return true; }
            if (bald == null && s.aufnahme == null && (ausklang || runde && !nahm && s.IstEnde(jetzt.P.F))) { if (!ausklang) { ausklang = true; schlag = T; foreach (var x in a) x.Fertig = true; } if (schreibt && schrift.Count > 0 && schrift.Count < MaxTakte) schrift.Add(new Zeile { Akkord = jetzt.H[jetzt.Takte - 1] }); return false; } // Leere Takte fallen am Ende weg, wenn keine Taste hineinspielt
            if (ausklang) { ausklang = false; spalte = true; takt = 0; T = 0; }
            if (bald != null) { if (spalte) { takt = 0; T = 0; } var alt = jetzt; jetzt = bald; bald = null; zaehler++; for (int i = 0; i < MaxSpuren; i++) Stimme(i, alt.P.W[i] == jetzt.P.W[i]); } else for (int i = 0; i < MaxSpuren; i++) Stimme(i, true);
            AufBeginn(); Notiere(spalte); return false; }
        // Der Schluss läuft nicht im Kreis: Er spielt einmal, klingt aus, und die Musik hält an. Ein Wunsch vor dem nächsten Takt holt sie zurück
        bool ausklang; double schlag; // ausklang: ab diesem Schlag
        void Ausklingen() /* ein Schlag Luft für den letzten Griff auf den Tasten, nach zwei Takten ist Ruhe */ { if (bald != null || s.aufnahme != null || T < schlag + 1 || T < schlag + 8 && (liegt.Count > 0 || a.Any(x => x.Klingt))) return; foreach (var x in a) x.Still(); Halt(); s.spielt = false; s.Anfang = jetzt.Von * Takt; Spiegle(); s.Version++; }
        // Der eine Ablauf vom Song zeigt immer auf den führenden Teil. So stimmen Strich, Reinhören und Mitlernen, ohne etwas von Live zu wissen
        public void Spiegle() { var l = s.lauf; l.Von = jetzt.Von * Takt; l.Bis = l.Von + jetzt.Takte * Takt; l.Kreis = true; l.Fertig = false; l.Pos = ausklang ? l.Bis - .001 : l.Von + T % (jetzt.Takte * Takt); }
        // So viele Schläge ist die letzte große Trommel her, gleich auf welcher Spur. Zum Pumpen: Ein Ablauf kennt in Live nur die Töne seiner eigenen
        public double SeitTritt { get { double r = 1e9; for (int i = 0; i < MaxSpuren; i++) { var n = jetzt.K[i]; if (n == null || a[i].Fertig || n.Tritte.Length == 0) continue; double p = a[i].Pos; int j = Array.BinarySearch(n.Tritte, p + 1e-9); if (j < 0) j = ~j - 1; r = Math.Min(r, j >= 0 ? p - n.Tritte[j] : p + n.Takte * Takt - n.Tritte[n.Tritte.Length - 1]); } return r < 1e8 ? r : T - Math.Floor(T + 1e-9); } }
        public void Teilen(Teil[] t) { lock (s.schloss) for (int i = 0; i < MaxSpuren; i++) a[i].Teile = t.Where(x => x.Spur == i).ToArray(); }
        public void Stille(Func<int, bool> welche) { foreach (var x in a) x.Still(welche); }
        public void Halt() { if (bald != null) { jetzt = bald; bald = null; zaehler++; } aufWartet = false; frisch = ausklang = false; takt = 0; T = 0; foreach (var x in a) x.Fertig = true; if (endet) { endet = false; s.Anfang = ziel * Takt; s.Grenzen(); } }
        void Hinein() { // Song nach Live, mitten im Takt
            T = Math.Max(0, s.lauf.Pos - jetzt.Von * Takt) % (jetzt.Takte * Takt); takt = (int)(T / Takt + 1e-9); T = Math.Max(T, takt * Takt); double um = s.lauf.Pos - s.lauf.Schwelle; for (int i = 0; i < MaxSpuren; i++) { var n = jetzt.K[i]; a[i].Uebernimm(s.lauf, jetzt.Kan[i], i); a[i].Fertig = true; if (n == null) continue; int r, o; Ort(n.Takte, jetzt.Takte, takt, out r, out o); double p = (n.Von + o) * Takt + T - takt * Takt; a[i].Setze(n.F[r % n.F.Length], p, p - um); }
            s.lauf.Still(); frisch = false; Spiegle(); }
        void InSong(double p, bool nahtlos) {
            var l = s.lauf; double um = nahtlos ? a.Where(x => !x.Fertig).Select(x => x.Pos - x.Schwelle).DefaultIfEmpty(1e-6).Min() : 0; for (int i = 0; i < MaxSpuren; i++) { if (!nahtlos) a[i].Loslassen(); l.Uebernimm(a[i], jetzt.Kan[i], i); a[i].Still(); a[i].F = leer; a[i].Fertig = true; } an = endet = false; bald = null; l.Setze(l.F, p, p - um); if (!nahtlos) { l.Stelle(p); l.Mitten(jetzt.Beat); } s.Grenzen(); s.Version++; }

        // ---------- Von Studio.Neu aus: neue Töne für alles, was läuft oder bestellt ist ----------
        public Action Bereite(Teil[] teile) {
            fertig.Clear(); if (!Laeuft) { neuZuordnen = false; return null; } Plan pj, pb; int z; lock (s.schloss) { pj = jetzt.P.Kopie(); pb = bald == null ? null : bald.P.Kopie(); z = zaehler; } bool steht = !s.Spielt; Zuordnen(pj); if (pb != null) Zuordnen(pb); her = Finde(her) ?? s.songteile[0]; if (s.IstIdee(her)) her = s.songteile[s.schlussNr - 1]; neuZuordnen = false; Ansehen();
            if (fuellTeil != null) { var w = pb ?? pj.Kopie(); if (s.songteile.Contains(fuellTeil) && w.W[fuellSpur] != fuellTeil) { w.W[fuellSpur] = fuellTeil; if (steht) pj = w; else pb = w; } fuellTeil = null; } var bj = Baue(pj); var bb = pb == null || pb.Gleich(pj) ? null : Baue(pb); if (bb != null) bb.Neustart = pb.F != pj.F; int zi = Ziel(pj.F); var sp = s.Spuren.ToList(); var je = Enumerable.Range(0, MaxSpuren).Select(i => teile.Where(x => x.Spur == i).ToArray()).ToArray();
            return () => { foreach (var x in a) x.Spuren = sp; for (int i = 0; i < MaxSpuren; i++) a[i].Teile = je[i]; if (!Laeuft) return; ziel = zi; if (z != zaehler && bb != null) { bj = bb; bb = null; } var alt = jetzt; jetzt = bj; bald = bb; if (!s.spielt || frisch || ausklang) return; // in der Zwischenzeit kann der Wechsel schon gewesen sein
                for (int i = 0; i < MaxSpuren; i++) { var v = alt.K[i]; var n = jetzt.K[i]; if (v != null && n != null && v.Von != n.Von) a[i].Rueck((n.Von - v.Von) * Takt); Stimme(i, v != null); } Spiegle(); }; }
        // Nach Öffnen, Rückgängig und Umbauen: dieselben Teile wiederfinden
        class Alt { public string Name; public int Von, Takte, Platz; } readonly Dictionary<SongTeil, Alt> gesehen = new Dictionary<SongTeil, Alt>();
        SongTeil Finde(SongTeil t) {
            if (t == null || s.songteile.Contains(t)) return t; Alt x; if (!gesehen.TryGetValue(t, out x)) x = new Alt { Name = t.Name, Von = t.Von, Takte = t.Takte }; if (!neuZuordnen) return null; var l = s.songteile; Func<string, string> kurz = n => zahlHinten.Replace(n, ""); return l.FirstOrDefault(y => y.Name == x.Name && y.Von == x.Von && y.Takte == x.Takte) ?? (x.Platz < l.Count && l[x.Platz].Name == x.Name ? l[x.Platz] : null) ?? l.FirstOrDefault(y => y.Name == x.Name) ?? l.FirstOrDefault(y => kurz(y.Name) == kurz(x.Name)) ?? l[Math.Min(x.Platz, l.Count - 1)]; }
        void Zuordnen(Plan p) {
            var f = p.F; p.F = Finde(f); if (p.F == null) { Alt x; gesehen.TryGetValue(f, out x); p.F = s.songteile[Math.Min(x == null ? 0 : x.Platz, s.songteile.Count - 1)]; } for (int i = 0; i < MaxSpuren; i++) p.W[i] = i >= s.Spuren.Count ? null : i >= p.Zahl ? p.F : p.W[i] == f ? p.F : Finde(p.W[i]); p.Zahl = s.Spuren.Count; }
        void Ansehen() { gesehen.Clear(); for (int i = 0; i < s.songteile.Count; i++) { var t = s.songteile[i]; gesehen[t] = new Alt { Name = t.Name, Von = t.Von, Takte = t.Takte, Platz = i }; } }
        public void Neuzuordnen() { neuZuordnen = true; }
        // „Neuer Teil daraus“: Was im alten spielte, spielt im neuen weiter
        public void Umziehen(SongTeil t, SongTeil n) { lock (s.schloss) foreach (var b in new[] { jetzt, bald }) if (b != null) { if (b.P.F == t) b.P.F = n; for (int i = 0; i < MaxSpuren; i++) if (b.P.W[i] == t) b.P.W[i] = n; } if (her == t) her = n; }
        public void SpurRueckt(int ab, int um) { lock (s.schloss) {
            if (um < 0) { var x = a[ab]; for (int i = ab; i + 1 < MaxSpuren; i++) a[i] = a[i + 1]; a[MaxSpuren - 1] = x; } else { var x = a[MaxSpuren - 1]; for (int i = MaxSpuren - 1; i > ab; i--) a[i] = a[i - 1]; a[ab] = x; } foreach (var b in new[] { jetzt, bald }) if (b != null) { Rueck(b.P.W, ab, um); Rueck(b.K, ab, um); Rueck(b.Kan, ab, um); b.P.Zahl += um; } foreach (var z in schrift) Rueck(z.Q, ab, um); MehrRueckt(ab, um);
            if (AufSpur >= ab) AufSpur += um; } }
        static void Rueck<X>(X[] l, int ab, int um) { if (um < 0) { for (int i = ab; i + 1 < l.Length; i++) l[i] = l[i + 1]; l[l.Length - 1] = default(X); } else { for (int i = l.Length - 1; i > ab; i--) l[i] = l[i - 1]; l[ab] = ab > 0 ? l[ab - 1] : default(X); } }
        SongTeil fuellTeil; int fuellSpur; public void Gefuellt(int spur, SongTeil t) { if (Laeuft) { fuellTeil = t; fuellSpur = spur; } }

        // ---------- Für die Oberfläche ----------
        int Ziel(SongTeil f) { return s.IstIdee(f) ? (her ?? s.songteile[0]).Von : f.Von; }
        // Umschalten beim Spielen. Zum Song: Klingt gerade genau ein Teil vom Song, geht es sofort und ohne Naht. Sonst läuft die Runde zu Ende (Endet), und der Song geht mit dem führenden Teil weiter
        public bool An { get { return an; } set {
            if (value == an) return; if (!value) { if (ausklang) s.Halt(); Plan p; lock (s.schloss) p = jetzt.P; bool rein = !s.IstIdee(p.F) && Enumerable.Range(0, s.Spuren.Count).All(i => p.W[i] == p.F || p.W[i] == null && !s.HatWas(i, p.F)); int zi = Ziel(p.F); if (s.aufnahme != null) s.AufnahmeFertig();
                lock (s.schloss) { if (jetzt.P != p) { rein = false; zi = Ziel(jetzt.P.F); } if (!s.Spielt || s.vorlauf > 0 || frisch) { an = false; s.Anfang = zi * Takt; s.Grenzen(); } else if (rein && bald == null) InSong(jetzt.Von * Takt + T % (jetzt.Takte * Takt), true); else { ziel = zi; bald = null; an = false; endet = true; } } s.Version++; return; }
            if (endet) { lock (s.schloss) if (endet) { endet = false; an = true; } if (an) return; } if (s.aufnahme != null || s.dazu != null) s.Halt(); if (!s.teileEigen && s.Gesamt > 8) s.TeileVorschlagen(); fertig.Clear(); Ansehen();
            var teile = s.Abschnitte(s.kanal); while (true) { bool sp; double wo; lock (s.schloss) { sp = s.spielt; wo = sp ? s.lauf.Pos : s.Anfang; } var f = s.TeilBei(wo); var b = Baue(Spalte(f, null)); lock (s.schloss) { if (sp != s.spielt || sp && s.TeilBei(s.lauf.Pos) != f) continue; her = s.IstIdee(f) ? s.songteile[s.schlussNr - 1] : f; var l = s.lauf.Spuren; foreach (var x in a) x.Spuren = l; Teilen(teile); jetzt = b; bald = null; zaehler++; an = true; s.BereichVon = s.BereichBis = -1; if (sp) Hinein(); else { T = 0; takt = 0; } break; } } s.Version++; } }
        public bool Endet { get { return endet; } } // schon auf „Song“ gestellt, die Runde läuft noch zu Ende
        public void Raus() { lock (s.schloss) { an = endet = ausklang = false; aufWartet = false; bald = null; } }
        public void Spiele() { s.Los(); s.ProbeAus(); s.LoopsAbwarten(); lock (s.schloss) { s.vorlauf = 0; s.Anfang = jetzt.Von * Takt; s.will = true; } }

        Bild B { get { return jetzt; } } double Hoer { get { return !s.spielt || frisch ? 0 : Math.Max(0, T + Math.Min(0, s.Seitdem)); } } double Gehoert { get { return ausklang ? Math.Min(Hoer, schlag - .001) : Hoer; } } // Der Browser rechnet voraus, zu sehen ist, was klingt
        SongTeil Klar(Bild b, int spur) { return b == null || spur < 0 || spur >= MaxSpuren || b.K[spur] == null || b.K[spur].Leer ? null : b.P.W[spur]; }
        public SongTeil Fuehrt { get { lock (s.schloss) return jetzt == null || !Laeuft ? s.TeilBei(s.spielt ? s.lauf.Pos : s.Anfang) : jetzt.P.F; } } public SongTeil FuehrtBald { get { lock (s.schloss) return bald != null && bald.Neustart ? bald.P.F : null; } } // bestellte Spalte
        public double RundeStand { get { lock (s.schloss) return jetzt == null ? 0 : Gehoert % (jetzt.Takte * Takt) / (jetzt.Takte * Takt); } } // 0 bis 1 im führenden Teil
        public bool HatWas(int spur, SongTeil t) { return s.HatWas(spur, t); }
        public SongTeil Spielt(int spur) { lock (s.schloss) return Klar(jetzt, spur); } // null = still. Steht die Musik, dann das, womit es weitergeht
        public bool Wartet(int spur) { lock (s.schloss) return bald != null && Klar(bald, spur) != Klar(jetzt, spur); } public SongTeil Soll(int spur) { lock (s.schloss) return Klar(bald ?? jetzt, spur); } // Soll gilt nur, wenn Wartet: null = wird still
        public double Wann(int spur) { lock (s.schloss) return bald == null ? 0 : Math.Max(0, (takt + 1) * Takt - Hoer); } // in so vielen Schlägen
        public double Fuellt(int spur) { lock (s.schloss) return bald == null ? 0 : Math.Max(0, Math.Min(1, (Hoer - bestellt) / Math.Max(.01, (takt + 1) * Takt - bestellt))); } // 0 bis 1, für den Rand, der sich füllt
        public double Stand(int spur) { lock (s.schloss) { var n = jetzt == null || spur < 0 || spur >= MaxSpuren ? null : jetzt.K[spur]; if (n == null) return 0; double g = Gehoert; int t = (int)(g / Takt), r, o; Ort(n.Takte, jetzt.Takte, t, out r, out o); return (o * Takt + g - t * Takt) / (n.Takte * Takt); } } // 0 bis 1 in der Kachel

        // Neuer Wunsch. Rechnen dauert, darum ohne Schloss. War inzwischen ein Wechsel, noch einmal von vorn
        void Bestelle(Func<Plan, Plan, Plan> was) {
            if (!Laeuft || endet) return; while (true) { Plan p, w; int z; bool lief; lock (s.schloss) { lief = s.Spielt; if (!lief && bald != null) { jetzt = bald; bald = null; } p = jetzt.P; w = (bald ?? jetzt).P; z = zaehler; } var neu = was(p, w.Kopie()); var b = neu.Gleich(p) ? null : Baue(neu); if (b != null) b.Neustart = neu.F != p.F;
                lock (s.schloss) { if (z != zaehler || lief != s.Spielt) continue; if (bald == null) bestellt = T; if (!lief) { if (b != null) { jetzt = b; zaehler++; s.Anfang = b.Von * Takt; } } else bald = b; return; } } } // Am Song hat sich nichts geändert, darum zählt Version nicht weiter: Sonst malte das Fenster jedes Mal alles neu
        // false = leere Kachel, dann anbieten statt starten. Noch einmal nimmt den Wunsch zurück, auf der laufenden geht sie aus. Steht die Musik, fängt sie mit dieser Kachel allein an, und ihr Teil führt; das Abspielen startet die Oberfläche
        public bool Tippe(int spur, SongTeil t) {
            if (!s.songteile.Contains(t) || spur < 0 || spur >= s.Spuren.Count || !s.HatWas(spur, t)) return false; if (!s.Spielt) { Bestelle((p, w) => { w = new Plan { F = t, Zahl = s.Spuren.Count }; w.W[spur] = t; return w; }); return true; }
            Bestelle((p, w) => { var ist = p.W[spur]; var soll = w.W[spur]; w.W[spur] = soll != ist ? t == soll || t == ist ? ist : t : t == ist ? null : t; return w; }); return true; }
        // Ohne Umschalten: spielt ab dem nächsten Takt diese Kachel, auch wenn sie gerade erst gefüllt wurde
        public void Setze(int spur, SongTeil t) { if (s.songteile.Contains(t) && spur >= 0 && spur < s.Spuren.Count) Bestelle((p, w) => { w.W[spur] = t; return w; }); }
        // Ganze Spalte, ihr Teil führt danach. Auf dem führenden Teil selbst: alle Spuren zurück auf ihn, ohne neu zu zählen
        public void Starte(SongTeil t) { if (!s.songteile.Contains(t)) return; Bestelle((p, w) => { if (w.F != p.F && (t == w.F || t == p.F)) return p.Kopie(); var n = Spalte(t, w); return t == p.F && !w.Gleich(p) && n.Gleich(w) ? p.Kopie() : n; }); }
        public void Lass(int spur) { Bestelle((p, w) => { w.W[spur] = p.W[spur]; return w; }); } public void LassSpalte() { Bestelle((p, w) => p.Kopie()); } // Wunsch zurücknehmen, für eine Spur oder alles
        public void Still(int spur) { Bestelle((p, w) => { w.W[spur] = null; return w; }); } // geht auf dem nächsten Takt aus
        bool Merkmal(HashSet<string> l, int spur, SongTeil t) { int i = s.songteile.IndexOf(t); return i >= 0 && l.Contains(Platzname(spur, i)); } void SetzeMerkmal(HashSet<string> l, int spur, SongTeil t, bool da) { int i = s.songteile.IndexOf(t); if (i < 0 || l.Contains(Platzname(spur, i)) == da) return; s.Merke(); if (da) l.Add(Platzname(spur, i)); else l.Remove(Platzname(spur, i)); s.Neu(); }
        public bool LaeuftWeiter(int spur, SongTeil t) { return Merkmal(s.weiter, spur, t); } public void SetzeWeiter(int spur, SongTeil t, bool ja) { SetzeMerkmal(s.weiter, spur, t, ja); } // Für leere Kacheln: Startet diese Spalte, spielt die Spur einfach weiter
        public bool Gezogen(int spur, SongTeil t) { return !Merkmal(s.fest, spur, t); } public void SetzeGezogen(int spur, SongTeil t, bool ja) { SetzeMerkmal(s.fest, spur, t, !ja); } // Festes auf den Akkord des führenden Teils ziehen, je Kachel, von selbst an

        // ---------- Partitur von dem, was klingt ----------
        // Takt n der Mischung, gezählt ab dem Start des führenden Teils
        Zeile Reihe(Bild b, int n, Func<int, Stoff> stoff, bool auchStumm = false) { var z = new Zeile { Akkord = b.H[n % b.Takte] }; for (int i = 0; i < MaxSpuren; i++) { var x = b.K[i]; if (x == null || x.Leer || !auchStumm && Schweigt(a[i].Spuren, i)) continue; int r, o; Ort(x.Takte, b.Takte, n, out r, out o); z.Q[i] = new Quelle { S = stoff(i), Takt = o, Zieht = x.Zieht }; } return z; }
        // Die Mischung, wie sie gerade klingt, als neue Idee. null: ging nicht, siehe Studio.TeilGrund
        public SongTeil SoBehalten() {
            s.TeilGrund = null; Bild b; lock (s.schloss) b = jetzt; if (!an) return null; int lang = b.Takte; bool da = false; for (int i = 0; i < s.Spuren.Count; i++) { var x = b.K[i]; if (x == null || x.Leer || Schweigt(s.Spuren, i)) continue; da = true; if (x.Takte % b.Takte == 0) lang = Math.Max(lang, x.Takte); } if (!da) { s.Nein(Spr.T("Gerade klingt nichts, was man behalten könnte.")); return null; } if (!s.Passt(lang)) return null;
            s.Merke(); s.Einteilen(); var st = Enumerable.Range(0, MaxSpuren).Select(i => b.K[i] == null || b.K[i].Leer ? null : s.Schnitt(i, b.K[i].Von, b.K[i].Takte)).ToArray(); s.Haenge(Enumerable.Range(0, lang).Select(n => Reihe(b, n, i => st[i])).ToList()); var t = new SongTeil { Name = s.TeilNameFrei(Spr.T("Idee")), Farbe = s.FarbeFrei(), Eigen = lang }; s.songteile.Add(t); s.Neu(); return t; }

        // ---------- Mitschreiben: Zu jedem Takt steht da, wer was spielt. Daraus wird ein Song aus echten Bausteinen ----------
        class Naht { public int Takt, Lang, Farbe; public string Name; } bool schreibt; readonly List<Zeile> schrift = new List<Zeile>(); readonly List<Naht> naehte = new List<Naht>(); readonly Dictionary<string, Stoff> stoffe = new Dictionary<string, Stoff>();
        public bool Schreibt { get { return schreibt; } } public int Geschrieben { get { lock (s.schloss) return schrift.Count; } } public int RestTakte { get { return MaxTakte - Geschrieben; } } public bool Voll { get { return schreibt && RestTakte <= 0; } }
        public void SchreibMit() { if (schreibt || !an) return; lock (s.schloss) { schrift.Clear(); naehte.Clear(); MehrLeer(); fuss = s.pedal; } stoffe.Clear(); schreibt = true; s.Neu(); } // ab dem nächsten ganzen Takt
        void Notiere(bool spalte) {
            if (!schreibt || schrift.Count >= MaxTakte) return; bool alle = true; for (int i = 0; i < MaxSpuren; i++) if (jetzt.K[i] != null && !jetzt.K[i].Leer && jetzt.K[i].S == null) alle = false; if (!alle) return; // das Bild ist noch von vor dem Einschalten
            var l = naehte.Count == 0 ? null : naehte[naehte.Count - 1]; int stueck = Math.Max(jetzt.Takte, 16 / jetzt.Takte * jetzt.Takte); if (l == null || spalte || schrift.Count - l.Takt >= l.Lang) naehte.Add(new Naht { Takt = schrift.Count, Lang = stueck, Name = jetzt.P.F.Name, Farbe = jetzt.P.F.Farbe });
            schriftAb = (schrift.Count - takt) * Takt; schrift.Add(Reihe(jetzt, takt, i => jetzt.K[i].S, true)); }
        // Der neue Song als Text für Studio.Lies, null = nichts zu hören gewesen. Der alte bleibt, wie er ist
        public string SchreibFertig() { return Abschrift(true); }
        // Dasselbe für zwischendurch: Es schreibt danach weiter
        public string SchreibBisher() { return Abschrift(false); }
        public bool TastenFehlen { get; private set; } // nach SchreibFertig: Für manche Tasten war keine Spur mehr frei
        string Abschrift(bool ende) {
            List<Zeile> z; List<Naht> n; Mehr m; lock (s.schloss) { z = schrift.ToList(); n = naehte.ToList(); m = MehrJetzt(); if (z.Count > 1 && s.spielt && T - takt * Takt < 1 && z.Count < MaxTakte && !m.G.Any(g => g.T > (z.Count - 1) * Takt - .05)) z.RemoveAt(z.Count - 1); if (ende) { schreibt = false; schrift.Clear(); naehte.Clear(); MehrLeer(); } } if (ende) stoffe.Clear(); if (z.Count == 0) return null;
            var q = new Studio(s) { Such = s.Such, Herkunft = s.Herkunft }; double alles = z.Count * Takt; q.Bausteine.Clear(); q.Bausteine.AddRange(q.Setze(z)); Ausschneiden(q, m.P);
            for (int i = 0; i < q.Spuren.Count; i++) { var x = q.Spuren[i]; x.Stumm = x.Solo = false; x.Fahrt = null; x.Kurve = KurveAus(q.KurveVon(z, i, 0)); Stelle(x, m.S[i], q.Bausteine.Where(b => b.Spur == i).ToList(), alles, true); }
            bool weg = !Tastenspuren(q, m.G, m.S, alles); if (ende) TastenFehlen = weg; if (q.Bausteine.Count == 0) return null; z = z.Take((int)(q.Ende / Takt)).ToList(); for (int i = 0; i < MaxTakte; i++) q.Harmonie[i] = i < z.Count ? z[i].Akkord : i < 4 ? z[i % z.Count].Akkord : q.Harmonie[i - 4];
            q.songteile.Clear(); q.weiter.Clear(); q.fest.Clear(); n = n.Where(x => x.Takt < z.Count).ToList(); for (int i = 0; i < n.Count; i++) q.songteile.Add(new SongTeil { Name = q.TeilNameFrei(n[i].Name), Farbe = n[i].Farbe, Eigen = (i + 1 < n.Count ? n[i + 1].Takt : z.Count) - n[i].Takt }); q.schlussNr = n.Count; q.teileEigen = true; q.SchrittRuhe = false; q.TeileRichten(); q.Name = s.Name == "" ? Spr.T("Live gespielt") : Spr.F("{0} (live)", s.Name); return q.Text(); }

        // ---------- Einspielen: eine Runde in die Kachel des führenden Teils. Die Musik läuft weiter ----------
        bool aufWartet; double aufAb; public int AufSpur { get; private set; } public SongTeil AufTeil { get; private set; } public bool AufWartet { get { return aufWartet; } } // gelten noch, wenn Studio.Aufgenommen kommt. Dort: FuelleKachel(AufSpur, AufTeil, m)
        // Steht die Musik, zählt es vier Schläge vor. Läuft sie, geht es mit der nächsten Runde los
        public bool NimmAuf(Instrument i, int spur) {
            s.TeilGrund = null; if (!an) return false; if (s.aufnahme != null) return s.Nein(Spr.T("Es wird schon aufgenommen.")); s.Los(); s.ProbeAus(); if (!s.bereit[Klickkanal]) s.Hinten(() => { s.k.WaehleAuf(Klickkanal, StudioKasten.Sets[0], .7); s.bereit[Klickkanal] = true; }); bool los;
            lock (s.schloss) { aufWartet = true; AufSpur = Math.Max(0, Math.Min(s.Spuren.Count - 1, spur)); AufTeil = (bald ?? jetzt).P.F; s.aufStart = (bald ?? jetzt).Von * Takt; s.aufnahme = new Muster { Id = Muster.NeueId(), Name = i.Name, Mit = i, Lang = (bald ?? jetzt).Takte * Takt }; s.offen.Clear(); s.gehalten.Clear(); los = !s.spielt; if (los) { s.will = true; s.vorlauf = Takt; } } if (los) s.LoopsAbwarten(); s.Version++; return true; }
        void AufBeginn() { if (!aufWartet || s.aufnahme == null || takt % jetzt.Takte != 0) return; aufWartet = false; aufAb = T; AufTeil = jetzt.P.F; s.aufStart = jetzt.Von * Takt; s.aufnahme.Lang = jetzt.Takte * Takt; }
        public double AufPos { get { double g = T + Math.Min(.5, s.Zeit - s.letzteZeit) * s.bpm / 60; if (s.will) return -9; if (s.vorlauf > 0) return -s.vorlauf + Math.Min(0, s.Seitdem); return !aufWartet ? g - aufAb : bald != null && bald.Neustart ? g - (takt + 1) * Takt : g - (takt / jetzt.Takte + 1) * jetzt.Takte * Takt; } }
        void AufEnde() { double bis = T - aufAb; foreach (var t in s.offen.Keys.ToList()) s.Los(t); var m = s.aufnahme; if (bis < m.Lang - .5) m.Lang = Math.Max(Takt, Math.Ceiling((bis - .5) / Takt) * Takt); m.Noten.RemoveAll(n => n.T >= m.Lang); foreach (var n in m.Noten) n.D = Math.Min(n.D, m.Lang - n.T); s.aufnahme = null; s.Version++; var f = s.Aufgenommen; if (f != null) f(m, s.aufStart); }
        public void AufSchluss() { if (!aufWartet) { AufEnde(); return; } aufWartet = false; s.aufnahme = null; s.Version++; if (s.vorlauf > 0 || s.will) { s.vorlauf = 0; s.will = s.spielt = false; frisch = false; } }
    }
}
}
