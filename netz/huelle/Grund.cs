// Fundament der Browser-Hülle: dieselben Namen wie WPF, aber nur das, was das Programm benutzt. Gezeichnet wird später in JavaScript auf eine Leinwand
using System;
using System.Collections;
using System.Collections.Generic;
using System.Windows.Media.Animation;

namespace System.Windows {
public class DependencyProperty {
    public string Name; public object Anfang; internal Func<DependencyObject, object> Hole; internal Action<DependencyObject, object> Setze, Bewege; internal Action<DependencyObject> Ruhe; // Bewege/Ruhe: Wert einer laufenden Bewegung, liegt über dem gesetzten Wert
    internal static DependencyProperty Neu(string name, Func<DependencyObject, object> hole, Action<DependencyObject, object> setze, Action<DependencyObject, object> bewege = null, Action<DependencyObject> ruhe = null) { return new DependencyProperty { Name = name, Hole = hole, Setze = setze, Bewege = bewege, Ruhe = ruhe }; } }
// Ein Wert, über dem eine Bewegung liegen kann. Solange sie liegt (auch nach ihrem Ende), sieht man den gesetzten Wert nicht, genau wie in WPF
struct Wert { public double Fest, Bewegt; public bool Liegt; public double Jetzt { get { return Liegt ? Bewegt : Fest; } } public Wert(double v) { Fest = v; Bewegt = 0; Liegt = false; } }
public class DependencyObject : System.Windows.Threading.DispatcherObject {
    public object GetValue(DependencyProperty p) { return p.Hole(this); }
    public void SetValue(DependencyProperty p, object v) { p.Setze(this, v); } }
interface IHorcher { void Veraltet(); }
// Pinsel, Formen, Verschiebungen: Wer sie gezeichnet hat, erfährt von Änderungen. Eingefrorenes ändert sich nie
public abstract class Freezable : DependencyObject {
    bool fest; List<WeakReference<IHorcher>> horcher; internal int Nr; static int zaehler; // Nr: unter dieser Nummer kennt die Leinwand das Ding, 0 = noch nicht
    internal static int NeueNr() { return ++zaehler; }
    public bool CanFreeze { get { return true; } } public bool IsFrozen { get { return fest; } }
    public void Freeze() { if (fest) return; Teile(x => x.Freeze()); fest = true; horcher = null; }
    internal virtual void Teile(Action<Freezable> f) { } // alles, woraus es besteht
    internal void Horche(IHorcher h) { if (fest) return; if (horcher == null) horcher = new List<WeakReference<IHorcher>>(); else { IHorcher x; for (int i = horcher.Count - 1; i >= 0; i--) { if (!horcher[i].TryGetTarget(out x)) horcher.RemoveAt(i); else if (x == h) return; } } horcher.Add(new WeakReference<IHorcher>(h)); Teile(t => t.Horche(h)); }
    internal void Neu() { if (fest) throw new InvalidOperationException("Eingefrorenes lässt sich nicht ändern: " + GetType().Name); Nr = 0; Vergiss(); if (horcher == null) return; foreach (var w in horcher.ToArray()) { IHorcher x; if (w.TryGetTarget(out x)) x.Veraltet(); } }
    internal virtual void Vergiss() { } // Zwischenergebnisse wegwerfen
}
// Listen, deren Änderungen der Besitzer mitbekommt
public class FreezableListe<T> : IList<T>, IList { readonly List<T> l = new List<T>(); internal Action Anders; void A() { if (Anders != null) Anders(); }
    public FreezableListe() { } public FreezableListe(IEnumerable<T> x) { l.AddRange(x); }
    public T this[int i] { get { return l[i]; } set { l[i] = value; A(); } } public int Count { get { return l.Count; } } public bool IsReadOnly { get { return false; } }
    public void Add(T x) { l.Add(x); A(); } public void Insert(int i, T x) { l.Insert(i, x); A(); } public bool Remove(T x) { bool b = l.Remove(x); A(); return b; } public void RemoveAt(int i) { l.RemoveAt(i); A(); } public void Clear() { l.Clear(); A(); } public bool Contains(T x) { return l.Contains(x); } public int IndexOf(T x) { return l.IndexOf(x); } public void CopyTo(T[] a, int i) { l.CopyTo(a, i); }
    public IEnumerator<T> GetEnumerator() { return l.GetEnumerator(); } IEnumerator IEnumerable.GetEnumerator() { return l.GetEnumerator(); }
    object IList.this[int i] { get { return l[i]; } set { this[i] = (T)value; } } int IList.Add(object x) { Add((T)x); return Count - 1; } bool IList.Contains(object x) { return x is T && Contains((T)x); } int IList.IndexOf(object x) { return x is T ? IndexOf((T)x) : -1; } void IList.Insert(int i, object x) { Insert(i, (T)x); } void IList.Remove(object x) { Remove((T)x); } bool IList.IsFixedSize { get { return false; } } void ICollection.CopyTo(Array a, int i) { ((ICollection)l).CopyTo(a, i); } bool ICollection.IsSynchronized { get { return false; } } object ICollection.SyncRoot { get { return l; } } }
}
namespace System.Windows.Media.Animation {
public abstract class Animatable : Freezable { internal int Laeuft; public bool HasAnimatedProperties { get { return Laeuft > 0; } } public void BeginAnimation(DependencyProperty p, AnimationTimeline t) { Bewegung.Beginne(this, p, t); } }
}
