import SwiftUI
import UIKit

#if canImport(UnityFramework)
import UnityFramework
#endif

/// Hosts the Unity world (the 3D nursery) inside the SwiftUI app.
/// The Unity side is only built into TestFlight builds; elsewhere this shows nothing.
enum UnityNursery {
    /// Set once the app has opened into the nursery, so closing it lands on the home screen.
    static var openedThisLaunch = false

    static var isAvailable: Bool {
#if canImport(UnityFramework)
        return true
#else
        return false
#endif
    }
}

#if canImport(UnityFramework)
/// Starts Unity once and keeps it alive; showing the nursery again just reattaches its view.
final class UnityHost: NSObject, UnityFrameworkListener {
    static let shared = UnityHost()

    private var framework: UnityFramework?
    var onEvent: ((String, String) -> Void)?

    var rootView: UIView? { framework?.appController()?.rootView }

    func start() {
        if framework != nil {
            framework?.pause(false)
            send("resume")
            return
        }
        guard let unity = UnityFramework.getInstance() else { return }
        unity.setDataBundleId("com.unity3d.framework")
        unity.register(self)
        PocketPetBridge.setHandler { [weak self] topic, json in
            self?.onEvent?(topic, json)
        }
        let hostWindow = UIApplication.shared.connectedScenes
            .compactMap { ($0 as? UIWindowScene)?.keyWindow }
            .first
        unity.runEmbedded(withArgc: CommandLine.argc, argv: CommandLine.unsafeArgv, appLaunchOpts: nil)
        // Unity makes its own window; we borrow its view instead, so keep ours in front.
        unity.appController()?.window?.isHidden = true
        hostWindow?.makeKeyAndVisible()
        framework = unity
    }

    func pause() {
        send("pause")
        framework?.pause(true)
    }

    func send(_ topic: String, _ json: String = "{}") {
        framework?.sendMessageToGO(withName: "PocketPetWorld", functionName: "Receive", message: "\(topic)|\(json)")
    }

    func unityDidUnload(_ notification: Notification!) {
        framework = nil
    }
}

/// A container that adopts Unity's render view.
struct UnityViewContainer: UIViewRepresentable {
    func makeUIView(context: Context) -> UIView {
        let container = UIView()
        container.backgroundColor = UIColor(red: 0.97, green: 0.85, blue: 0.89, alpha: 1)
        UnityHost.shared.start()
        attach(to: container)
        return container
    }

    func updateUIView(_ view: UIView, context: Context) {
        attach(to: view)
    }

    private func attach(to container: UIView) {
        guard let unityView = UnityHost.shared.rootView, unityView.superview !== container else { return }
        unityView.removeFromSuperview()
        unityView.frame = container.bounds
        unityView.autoresizingMask = [.flexibleWidth, .flexibleHeight]
        container.addSubview(unityView)
    }
}
#endif

/// The full-screen nursery with a close button.
struct NurseryScreen: View {
    @Environment(\.dismiss) private var dismiss

    var body: some View {
        ZStack(alignment: .topLeading) {
#if canImport(UnityFramework)
            UnityViewContainer()
                .ignoresSafeArea()
#else
            Color(red: 0.97, green: 0.85, blue: 0.89)
                .ignoresSafeArea()
            Text("The nursery is in the TestFlight build.")
                .font(.headline)
                .frame(maxWidth: .infinity, maxHeight: .infinity)
#endif
            Button {
#if canImport(UnityFramework)
                UnityHost.shared.pause()
#endif
                dismiss()
            } label: {
                Image(systemName: "xmark")
                    .font(.system(size: 15, weight: .heavy))
                    .foregroundStyle(Color(red: 0.29, green: 0.2, blue: 0.4))
                    .frame(width: 40, height: 40)
                    .background(Circle().fill(.white.opacity(0.9)))
                    .shadow(color: .black.opacity(0.12), radius: 6, y: 3)
            }
            .accessibilityLabel("Close the nursery")
            .padding(.leading, 18)
            .padding(.top, 8)
        }
        .statusBarHidden()
    }
}
