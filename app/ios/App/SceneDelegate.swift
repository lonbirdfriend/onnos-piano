import UIKit

final class SceneDelegate: UIResponder, UIWindowSceneDelegate {
    var window: UIWindow?
    private var ansicht: Ansicht? { window?.rootViewController as? Ansicht }

    func scene(_ scene: UIScene, willConnectTo sitzung: UISceneSession, options: UIScene.ConnectionOptions) {
        guard let s = scene as? UIWindowScene else { return }
        s.sizeRestrictions?.minimumSize = CGSize(width: 480, height: 320)
        let w = UIWindow(windowScene: s), a = Ansicht()
        w.backgroundColor = Farbe.nacht
        w.rootViewController = a
        w.makeKeyAndVisible()
        window = w
        if let k = options.shortcutItem { a.geh(k.type) }
        a.oeffne(options.urlContexts.map(\.url))
    }
    func scene(_ scene: UIScene, openURLContexts adressen: Set<UIOpenURLContext>) { ansicht?.oeffne(adressen.map(\.url)) }
    func windowScene(_ scene: UIWindowScene, performActionFor kurz: UIApplicationShortcutItem, completionHandler fertig: @escaping (Bool) -> Void) {
        ansicht?.geh(kurz.type)
        fertig(ansicht != nil)
    }
    func sceneDidEnterBackground(_ scene: UIScene) { ansicht?.ruhe() }
    // Kommt auch nach einem Anruf, nach Siri und nach dem Kontrollzentrum. Genau dann muss der Ton wieder angehen
    func sceneDidBecomeActive(_ scene: UIScene) { ansicht?.weiter() }
}
