import AVFAudio
import UIKit

@main
final class AppDelegate: UIResponder, UIApplicationDelegate {
    func application(_ app: UIApplication, didFinishLaunchingWithOptions angaben: [UIApplication.LaunchOptionsKey: Any]? = nil) -> Bool {
        // Nur die Art festlegen, nicht einschalten: Den Ton spielt WebKit in einem eigenen Prozess, zwei eingeschaltete Sitzungen würden sich gegenseitig unterbrechen
        try? AVAudioSession.sharedInstance().setCategory(.playback)
        Ablage.raeumeAuf()
        return true
    }
}
