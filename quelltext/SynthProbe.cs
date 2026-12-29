// Selbsttest für Synthesizer und eigene Instrumente
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Klavier {
partial class Fenster {
    // Gruppe „synthalt“: Fingerabdruck der Beispielsongs als Musikdatei. Vor und nach einem Umbau am Klangweg laufen lassen, die Zeilen müssen gleich sein
    void ProbeSynthAlt(Action<string, bool> ok) {
        Wechsle("Studio"); StudioPakete.Alle(instrumente); int n = 0; foreach (var b in BeispielDateien()) { if (n++ % 3 != 0) continue; using (var s = new Studio(new Klang(false)) { Such = StudioSuch }) { s.Lies(File.ReadAllText(b.Key, Encoding.UTF8)); var w = s.AlsWav(); using (var h = System.Security.Cryptography.SHA256.Create()) ok(b.Value + " " + w.Length + " " + BitConverter.ToString(h.ComputeHash(w)).Replace("-", "").Substring(0, 16), w.Length > 100000); } } }
}
}
