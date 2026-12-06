import SwiftUI

/// One place for the colors, type and shapes every Pocket Pet screen uses.
enum PocketTheme {
    // Ink
    static let ink = Color(red: 0.23, green: 0.13, blue: 0.40)
    static let inkSoft = Color(red: 0.45, green: 0.36, blue: 0.60)
    static let night = Color(red: 0.13, green: 0.09, blue: 0.27)

    // Accents
    static let candy = Color(red: 1.00, green: 0.45, blue: 0.64)
    static let grape = Color(red: 0.58, green: 0.40, blue: 0.98)
    static let mint = Color(red: 0.36, green: 0.84, blue: 0.70)
    static let gold = Color(red: 1.00, green: 0.78, blue: 0.27)
    static let sky = Color(red: 0.40, green: 0.66, blue: 1.00)

    // Surfaces
    static let card = Color.white.opacity(0.86)
    static let cardStrong = Color.white.opacity(0.95)
    static let cardStroke = Color.white
    static let shadow = Color(red: 0.25, green: 0.12, blue: 0.45).opacity(0.18)

    static let primaryGradient = LinearGradient(
        colors: [candy, grape],
        startPoint: .topLeading,
        endPoint: .bottomTrailing
    )
    static let goldGradient = LinearGradient(
        colors: [Color(red: 1, green: 0.88, blue: 0.45), Color(red: 1, green: 0.66, blue: 0.20)],
        startPoint: .top,
        endPoint: .bottom
    )
    static let mintGradient = LinearGradient(
        colors: [Color(red: 0.50, green: 0.92, blue: 0.78), Color(red: 0.20, green: 0.70, blue: 0.62)],
        startPoint: .top,
        endPoint: .bottom
    )

    static let corner: CGFloat = 24
    static let smallCorner: CGFloat = 16

    static func display(_ size: CGFloat) -> Font {
        .system(size: size, weight: .heavy, design: .rounded)
    }

    static func title(_ style: Font.TextStyle = .title2) -> Font {
        .system(style, design: .rounded).weight(.heavy)
    }

    static func label(_ style: Font.TextStyle = .headline) -> Font {
        .system(style, design: .rounded).weight(.bold)
    }

    static func body(_ style: Font.TextStyle = .body) -> Font {
        .system(style, design: .rounded).weight(.medium)
    }
}

// MARK: - Cards

struct PocketCardModifier: ViewModifier {
    var corner: CGFloat = PocketTheme.corner
    var fill: Color = PocketTheme.card
    var padding: CGFloat = 16

    func body(content: Content) -> some View {
        content
            .padding(padding)
            .background(
                RoundedRectangle(cornerRadius: corner, style: .continuous)
                    .fill(fill)
                    .overlay(
                        RoundedRectangle(cornerRadius: corner, style: .continuous)
                            .strokeBorder(PocketTheme.cardStroke.opacity(0.9), lineWidth: 1.5)
                    )
                    .shadow(color: PocketTheme.shadow, radius: 14, x: 0, y: 8)
            )
    }
}

extension View {
    /// A soft white card with a bright rim and a plum shadow.
    func pocketCard(corner: CGFloat = PocketTheme.corner, fill: Color = PocketTheme.card, padding: CGFloat = 16) -> some View {
        modifier(PocketCardModifier(corner: corner, fill: fill, padding: padding))
    }

    /// Rounded type and plum ink for a whole screen.
    func pocketScreen() -> some View {
        self
            .fontDesign(.rounded)
            .foregroundStyle(PocketTheme.ink)
            .tint(PocketTheme.grape)
    }
}

// MARK: - Buttons

enum CandyKind {
    case primary
    case secondary
    case gold
    case mint
}

/// A raised, squishy button that sinks onto its base when pressed.
struct CandyButtonStyle: ButtonStyle {
    var kind: CandyKind = .primary
    var corner: CGFloat = 18
    var height: CGFloat = 52
    @Environment(\.isEnabled) private var isEnabled

    func makeBody(configuration: Configuration) -> some View {
        let pressed = configuration.isPressed
        let depth: CGFloat = 5
        return configuration.label
            .font(PocketTheme.label())
            .foregroundStyle(foreground)
            .frame(maxWidth: .infinity, minHeight: height)
            .padding(.horizontal, 14)
            .background(
                ZStack {
                    RoundedRectangle(cornerRadius: corner, style: .continuous)
                        .fill(base)
                        .offset(y: depth)
                    RoundedRectangle(cornerRadius: corner, style: .continuous)
                        .fill(face)
                        .overlay(
                            RoundedRectangle(cornerRadius: corner, style: .continuous)
                                .fill(
                                    LinearGradient(
                                        colors: [Color.white.opacity(0.45), Color.white.opacity(0)],
                                        startPoint: .top,
                                        endPoint: .center
                                    )
                                )
                                .padding(2)
                        )
                        .offset(y: pressed ? depth - 1 : 0)
                }
            )
            .offset(y: pressed ? depth - 1 : 0)
            .padding(.bottom, depth)
            .opacity(isEnabled ? 1 : 0.5)
            .saturation(isEnabled ? 1 : 0.3)
            .animation(.spring(response: 0.18, dampingFraction: 0.6), value: pressed)
    }

    private var foreground: Color {
        switch kind {
        case .secondary: return PocketTheme.ink
        case .gold: return Color(red: 0.42, green: 0.22, blue: 0.02)
        default: return .white
        }
    }

    private var face: AnyShapeStyle {
        switch kind {
        case .primary: return AnyShapeStyle(PocketTheme.primaryGradient)
        case .secondary: return AnyShapeStyle(Color.white)
        case .gold: return AnyShapeStyle(PocketTheme.goldGradient)
        case .mint: return AnyShapeStyle(PocketTheme.mintGradient)
        }
    }

    private var base: Color {
        switch kind {
        case .primary: return Color(red: 0.42, green: 0.24, blue: 0.78)
        case .secondary: return Color(red: 0.80, green: 0.74, blue: 0.93)
        case .gold: return Color(red: 0.80, green: 0.48, blue: 0.08)
        case .mint: return Color(red: 0.12, green: 0.52, blue: 0.46)
        }
    }
}

extension ButtonStyle where Self == CandyButtonStyle {
    static var candy: CandyButtonStyle { CandyButtonStyle() }
    static func candy(_ kind: CandyKind, height: CGFloat = 52) -> CandyButtonStyle {
        CandyButtonStyle(kind: kind, height: height)
    }
}

// MARK: - Small parts

/// A pill with a gold gem and a number, for the player's star gems.
struct GemPill: View {
    var count: Int

    var body: some View {
        HStack(spacing: 6) {
            GemGlyph()
                .frame(width: 20, height: 20)
            Text("\(count)")
                .font(PocketTheme.label(.subheadline))
                .monospacedDigit()
                .contentTransition(.numericText())
                .animation(.spring(duration: 0.35), value: count)
        }
        .foregroundStyle(PocketTheme.ink)
        .padding(.leading, 6)
        .padding(.trailing, 12)
        .padding(.vertical, 5)
        .background(Capsule().fill(PocketTheme.cardStrong))
        .overlay(Capsule().strokeBorder(PocketTheme.gold.opacity(0.7), lineWidth: 1.5))
        .accessibilityElement(children: .ignore)
        .accessibilityLabel("\(count) star gems")
    }
}

struct GemGlyph: View {
    var body: some View {
        ZStack {
            Image(systemName: "star.fill")
                .resizable()
                .scaledToFit()
                .foregroundStyle(PocketTheme.goldGradient)
            Image(systemName: "star.fill")
                .resizable()
                .scaledToFit()
                .scaleEffect(0.35)
                .offset(x: -2, y: -2)
                .foregroundStyle(Color.white.opacity(0.7))
        }
        .accessibilityHidden(true)
    }
}

/// A level badge with a thin ring that fills as XP grows.
struct LevelBadge: View {
    var level: Int
    var progress: Double = 0

    var body: some View {
        ZStack {
            Circle().fill(PocketTheme.primaryGradient)
            Circle()
                .trim(from: 0, to: max(0.02, min(1, progress)))
                .stroke(PocketTheme.gold, style: StrokeStyle(lineWidth: 3, lineCap: .round))
                .rotationEffect(.degrees(-90))
                .padding(1.5)
            Text("\(level)")
                .font(.system(size: 15, weight: .heavy, design: .rounded))
                .foregroundStyle(.white)
                .minimumScaleFactor(0.6)
        }
        .frame(width: 34, height: 34)
        .accessibilityElement(children: .ignore)
        .accessibilityLabel("Level \(level)")
    }
}

/// A big title row for sheets, with an optional close button.
struct PocketSheetHeader: View {
    var title: String
    var subtitle: String? = nil
    var onDark: Bool = false
    var onClose: (() -> Void)? = nil

    var body: some View {
        HStack(alignment: .center, spacing: 12) {
            VStack(alignment: .leading, spacing: 2) {
                Text(title)
                    .font(PocketTheme.display(30))
                    .foregroundStyle(onDark ? Color.white : PocketTheme.ink)
                    .shadow(color: onDark ? PocketTheme.night.opacity(0.5) : .clear, radius: 6, y: 3)
                    .accessibilityAddTraits(.isHeader)
                if let subtitle {
                    Text(subtitle)
                        .font(PocketTheme.body(.subheadline))
                        .foregroundStyle(onDark ? Color.white.opacity(0.9) : PocketTheme.inkSoft)
                }
            }
            Spacer(minLength: 8)
            if let onClose {
                Button(action: onClose) {
                    Image(systemName: "xmark")
                        .font(.system(size: 15, weight: .heavy))
                        .foregroundStyle(PocketTheme.ink)
                        .frame(width: 38, height: 38)
                        .background(Circle().fill(PocketTheme.cardStrong))
                        .shadow(color: PocketTheme.shadow, radius: 6, y: 3)
                }
                .accessibilityLabel("Close")
            }
        }
    }
}

/// A small section label used above groups of cards.
struct PocketSectionTitle: View {
    var text: String
    var systemImage: String? = nil
    var onDark: Bool = false

    init(_ text: String, systemImage: String? = nil, onDark: Bool = false) {
        self.text = text
        self.systemImage = systemImage
        self.onDark = onDark
    }

    var body: some View {
        HStack(spacing: 6) {
            if let systemImage {
                Image(systemName: systemImage)
                    .foregroundStyle(PocketTheme.candy)
            }
            Text(text.uppercased())
                .tracking(1.2)
        }
        .font(.system(.caption, design: .rounded).weight(.heavy))
        .foregroundStyle(onDark ? Color.white : PocketTheme.inkSoft)
        .shadow(color: onDark ? PocketTheme.night.opacity(0.5) : .clear, radius: 4, y: 2)
        .frame(maxWidth: .infinity, alignment: .leading)
        .accessibilityAddTraits(.isHeader)
    }
}
