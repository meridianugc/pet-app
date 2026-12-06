import SwiftUI
import UIKit

/// UIKit chrome (navigation bars, page dots) dressed to match the SwiftUI theme.
enum PocketAppearance {
    static func apply() {
        let ink = UIColor(PocketTheme.ink)
        let nav = UINavigationBarAppearance()
        nav.configureWithTransparentBackground()
        nav.titleTextAttributes = [
            .foregroundColor: ink,
            .font: rounded(size: 18, weight: .heavy)
        ]
        nav.largeTitleTextAttributes = [
            .foregroundColor: ink,
            .font: rounded(size: 34, weight: .heavy)
        ]
        UINavigationBar.appearance().standardAppearance = nav
        UINavigationBar.appearance().compactAppearance = nav
        UINavigationBar.appearance().scrollEdgeAppearance = nav
        UINavigationBar.appearance().tintColor = UIColor(PocketTheme.grape)

        UIPageControl.appearance().currentPageIndicatorTintColor = UIColor(PocketTheme.grape)
        UIPageControl.appearance().pageIndicatorTintColor = UIColor(PocketTheme.grape).withAlphaComponent(0.25)
    }

    private static func rounded(size: CGFloat, weight: UIFont.Weight) -> UIFont {
        let base = UIFont.systemFont(ofSize: size, weight: weight)
        guard let descriptor = base.fontDescriptor.withDesign(.rounded) else { return base }
        return UIFont(descriptor: descriptor, size: size)
    }
}
