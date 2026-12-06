import PetCore
import SwiftUI

/// A compact meter for the home screen: art icon, a chunky bar, and the number.
struct HUDMeter: View {
    var stat: CareStat
    var value: Double
    var tint: Color
    var pop: Int? = nil

    private var fraction: Double { min(1, max(0, value / 100)) }
    private var low: Bool { value < 25 }

    var body: some View {
        VStack(alignment: .leading, spacing: 5) {
            HStack(spacing: 5) {
                CareGlyph(stat: stat, side: 22)
                Text(stat.shortName)
                    .font(.system(size: 12, weight: .heavy, design: .rounded))
                    .foregroundStyle(PocketTheme.inkSoft)
                    .lineLimit(1)
                    .minimumScaleFactor(0.7)
                Spacer(minLength: 0)
                Text("\(Int(value.rounded()))")
                    .font(.system(size: 13, weight: .heavy, design: .rounded))
                    .monospacedDigit()
                    .foregroundStyle(low ? PocketTheme.candy : PocketTheme.ink)
            }
            GeometryReader { geo in
                ZStack(alignment: .leading) {
                    Capsule().fill(tint.opacity(0.18))
                    Capsule()
                        .fill(
                            LinearGradient(colors: [tint.opacity(0.75), tint], startPoint: .leading, endPoint: .trailing)
                        )
                        .overlay(alignment: .top) {
                            Capsule()
                                .fill(Color.white.opacity(0.45))
                                .frame(height: 3)
                                .padding(.horizontal, 4)
                                .padding(.top, 2)
                        }
                        .frame(width: max(10, geo.size.width * fraction))
                        .animation(.spring(duration: 0.45), value: fraction)
                }
            }
            .frame(height: 10)
        }
        .padding(8)
        .background(
            RoundedRectangle(cornerRadius: 14, style: .continuous)
                .fill(low ? PocketTheme.candy.opacity(0.10) : Color.white.opacity(0.65))
        )
        .overlay(alignment: .top) {
            if let pop {
                ChipFace(chip: CareChip(stat: stat, amount: pop), side: 16)
                    .offset(y: -20)
                    .transition(.scale.combined(with: .opacity))
            }
        }
        .accessibilityElement(children: .ignore)
        .accessibilityLabel(stat.spokenName)
        .accessibilityValue("\(Int(value.rounded())) percent")
    }
}

extension CareStat {
    var shortName: String {
        switch self {
        case .fed: return "Fed"
        case .happy: return "Happy"
        case .energy: return "Energy"
        default: return spokenName
        }
    }
}

/// A rounded speech bubble with a little tail, for things the pet says.
struct SpeechBubble: View {
    var text: String

    var body: some View {
        Text(text)
            .font(PocketTheme.title(.title3))
            .foregroundStyle(PocketTheme.ink)
            .multilineTextAlignment(.center)
            .padding(.horizontal, 18)
            .padding(.vertical, 10)
            .background(
                BubbleShape()
                    .fill(PocketTheme.cardStrong)
                    .shadow(color: PocketTheme.shadow, radius: 10, y: 5)
            )
            .padding(.bottom, 10)
            .accessibilityLabel(text)
    }
}

struct BubbleShape: Shape {
    func path(in rect: CGRect) -> Path {
        let body = CGRect(x: rect.minX, y: rect.minY, width: rect.width, height: rect.height - 10)
        var path = Path(roundedRect: body, cornerRadius: min(22, body.height / 2), style: .continuous)
        let mid = rect.midX
        path.move(to: CGPoint(x: mid - 10, y: body.maxY - 1))
        path.addQuadCurve(to: CGPoint(x: mid, y: rect.maxY), control: CGPoint(x: mid - 2, y: body.maxY + 4))
        path.addQuadCurve(to: CGPoint(x: mid + 10, y: body.maxY - 1), control: CGPoint(x: mid + 2, y: body.maxY + 4))
        path.closeSubpath()
        return path
    }
}

/// Icon above title, for the big candy buttons.
struct StackedLabelStyle: LabelStyle {
    func makeBody(configuration: Configuration) -> some View {
        VStack(spacing: 2) {
            configuration.icon
                .font(.system(size: 18, weight: .heavy))
            configuration.title
                .font(.system(size: 14, weight: .heavy, design: .rounded))
        }
    }
}

/// The card behind pop-ups such as rewards, confirmations and how-to pages.
struct PocketModalBackground: View {
    var body: some View {
        RoundedRectangle(cornerRadius: 32, style: .continuous)
            .fill(
                LinearGradient(
                    colors: [Color.white, Color(red: 0.96, green: 0.93, blue: 1)],
                    startPoint: .top,
                    endPoint: .bottom
                )
            )
            .overlay(
                RoundedRectangle(cornerRadius: 32, style: .continuous)
                    .strokeBorder(PocketTheme.grape.opacity(0.18), lineWidth: 2)
            )
            .shadow(color: PocketTheme.night.opacity(0.35), radius: 30, y: 14)
    }
}

/// A pill-shaped tab switcher.
struct PocketSegmented: View {
    var titles: [String]
    @Binding var selection: Int
    @Namespace private var pill

    var body: some View {
        HStack(spacing: 0) {
            ForEach(titles.indices, id: \.self) { index in
                let active = selection == index
                Button {
                    withAnimation(.spring(response: 0.3, dampingFraction: 0.8)) { selection = index }
                } label: {
                    Text(titles[index])
                        .font(PocketTheme.label(.subheadline))
                        .foregroundStyle(active ? Color.white : PocketTheme.inkSoft)
                        .frame(maxWidth: .infinity, minHeight: 36)
                        .background {
                            if active {
                                Capsule()
                                    .fill(PocketTheme.primaryGradient)
                                    .matchedGeometryEffect(id: "pill", in: pill)
                            }
                        }
                        .contentShape(Capsule())
                }
                .buttonStyle(.plain)
                .accessibilityAddTraits(active ? .isSelected : [])
            }
        }
        .padding(4)
        .background(Capsule().fill(PocketTheme.cardStrong))
        .shadow(color: PocketTheme.shadow, radius: 8, y: 4)
    }
}
