// Im Browser gibt es nur einen Faden. Was unter Windows nebenher läuft, kommt hier der Reihe nach dran, wenn gerade nichts zu malen ist.
// Task und Thread heißen wie im System, damit das Programm sie ohne Änderung benutzt; gewartet wird nie
using System;
using System.Collections.Generic;
using System.Windows.Threading;

namespace Klavier {
[Flags] enum TaskCreationOptions { None, PreferFairness, LongRunning }
class TaskScheduler { static readonly TaskScheduler eins = new TaskScheduler(); public static TaskScheduler FromCurrentSynchronizationContext() { return eins; } }
class TaskFactory {
    public Task StartNew(Action a) { return new Task(a).Los(); } public Task StartNew(Action a, TaskCreationOptions o) { return StartNew(a); }
    public Task<T> StartNew<T>(Func<T> f) { var t = new Task<T>(f); t.Los(); return t; } public Task<T> StartNew<T>(Func<T> f, TaskCreationOptions o) { return StartNew(f); }
}
class Task {
    public static readonly TaskFactory Factory = new TaskFactory(); protected Action was; List<Action> danach = new List<Action>(); public bool IsCompleted { get; private set; } public Exception Exception { get; private set; } public bool IsFaulted { get { return Exception != null; } }
    protected Task() { } public Task(Action a) { was = a; }
    internal Task Los() { Netz.Nebenher(Lauf); return this; }
    protected void Lauf() { if (IsCompleted) return; try { was(); } catch (Exception e) { Exception = new AggregateException(e); } was = null; IsCompleted = true; var l = danach; danach = null; foreach (var a in l) a(); }
    protected void Dann(Action a) { if (IsCompleted) a(); else danach.Add(a); }
    public Task ContinueWith(Action<Task> a) { var t = new Task(() => a(this)); Dann(() => t.Los()); return t; } public Task ContinueWith(Action<Task> a, TaskScheduler s) { return ContinueWith(a); }
    public static void WaitAll(params Task[] t) { foreach (var x in t) if (x != null) x.Wait(); } public bool Wait(int ms) { Wait(); return true; }
    public void Wait() { Lauf(); if (Exception != null) throw Exception; } // noch nicht dran gewesen? Dann eben jetzt gleich
}
class Task<T> : Task { T erg; public Task(Func<T> f) { was = () => erg = f(); } public T Result { get { Wait(); return erg; } } public Task ContinueWith(Action<Task<T>> a) { var t = new Task(() => a(this)); Dann(() => t.Los()); return t; } public Task ContinueWith(Action<Task<T>> a, TaskScheduler s) { return ContinueWith(a); } }
enum ApartmentState { STA, MTA, Unknown }
// Ein Faden mit eigener Schleife gibt zwischendurch ab: yield return heißt „in so vielen Millisekunden weiter“
sealed class Thread {
    readonly Action einmal; readonly Func<IEnumerable<double>> schleife; bool fertig; public bool IsBackground { get; set; } public System.Threading.ThreadPriority Priority { get; set; } public string Name { get; set; } public static readonly Thread CurrentThread = new Thread(() => { });
    public System.Globalization.CultureInfo CurrentCulture { get { return System.Globalization.CultureInfo.CurrentCulture; } set { System.Globalization.CultureInfo.CurrentCulture = value; } } public System.Globalization.CultureInfo CurrentUICulture { get { return System.Globalization.CultureInfo.CurrentUICulture; } set { System.Globalization.CultureInfo.CurrentUICulture = value; } } public int ManagedThreadId { get { return 1; } }
    public Thread(Action a) { einmal = a; } public Thread(Func<IEnumerable<double>> f) { schleife = f; } public void SetApartmentState(ApartmentState s) { } public bool IsAlive { get { return !fertig; } }
    public void Start() { if (einmal != null) { Netz.Nebenher(() => { try { einmal(); } finally { fertig = true; } }); return; } var e = schleife().GetEnumerator(); DispatcherTimer u = null; bool mitten = false; /* wartet die Schleife selbst auf die Oberfläche, käme sie hier noch einmal herein und wäre damit zu Ende */ Action weiter = () => { if (mitten) return; mitten = true; bool mehr; try { mehr = e.MoveNext(); } finally { mitten = false; } if (!mehr) { u.Stop(); fertig = true; e.Dispose(); return; } u.Interval = TimeSpan.FromMilliseconds(Math.Max(1, e.Current)); }; u = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(1) }; u.Tick += (s, x) => weiter(); u.Start(); }
    public void Join() { } public bool Join(int ms) { return true; } public static void SpinWait(int n) { } internal static Action<int> Schlaf; public static void Sleep(int ms) { if (Schlaf != null) Schlaf(ms); } // warten hilft hier nichts: Es rechnet ja sonst niemand
}
}
