import WidgetKit
import SwiftUI

// Pocket Pet's home screen widget. The game saves a few numbers into the shared
// App Group when it goes to the background; the widget shows the pet's face, its
// mood, and gentle bars that slowly drift down while the app is closed.

private let group = "group.com.meridianugc.pocketpet"

struct PetEntry: TimelineEntry {
    let date: Date
    let name: String
    let level: Int
    let hunger: Double
    let fun: Double
    let energy: Double
    let kid: String
    let fur: Color
    let sky: Color
    let known: Bool

    static let sample = PetEntry(date: Date(), name: "Mochi", level: 3, hunger: 0.7, fun: 0.55, energy: 0.8, kid: "",
                                 fur: Color(hex: "F2B57A"), sky: Color(hex: "BFE3F5"), known: true)

    var asleep: Bool {
        let hour = Calendar.current.component(.hour, from: date)
        return hour >= 22 || hour < 7
    }

    var mood: String {
        if !known { return "Open Pocket Pet to say hi!" }
        if asleep { return "\(name) is fast asleep" }
        if hunger < 0.3 { return "\(name) is getting hungry" }
        if fun < 0.3 { return "\(name) wants to play!" }
        if energy < 0.25 { return "\(name) is sleepy" }
        if !kid.isEmpty { return "\(name) and \(kid) are hanging out" }
        let hour = Calendar.current.component(.hour, from: date)
        if hour < 11 { return "Good morning from \(name)!" }
        if hour < 17 { return "\(name) is having a great day" }
        return "\(name) is cozy at home"
    }
}

struct Provider: TimelineProvider {
    func placeholder(in context: Context) -> PetEntry { .sample }

    func getSnapshot(in context: Context, completion: @escaping (PetEntry) -> Void) {
        completion(context.isPreview ? .sample : load(at: Date()))
    }

    func getTimeline(in context: Context, completion: @escaping (Timeline<PetEntry>) -> Void) {
        let now = Date()
        var entries: [PetEntry] = []
        for step in 0..<8 {
            let date = Calendar.current.date(byAdding: .minute, value: step * 30, to: now) ?? now
            entries.append(load(at: date))
        }
        completion(Timeline(entries: entries, policy: .atEnd))
    }

    private func load(at date: Date) -> PetEntry {
        guard let d = UserDefaults(suiteName: group), let name = d.string(forKey: "name"), !name.isEmpty else {
            return PetEntry(date: date, name: "Your pet", level: 1, hunger: 0.8, fun: 0.8, energy: 0.8, kid: "",
                            fur: Color(hex: "F2B57A"), sky: Color(hex: "BFE3F5"), known: false)
        }
        let saved = d.double(forKey: "savedAt")
        let hours = max(0, (date.timeIntervalSince1970 - saved) / 3600)
        func drift(_ key: String, _ perHour: Double) -> Double { max(0.05, min(1, d.double(forKey: key) - hours * perHour)) }
        return PetEntry(date: date, name: name, level: max(1, d.integer(forKey: "level")),
                        hunger: drift("hunger", 0.05), fun: drift("fun", 0.06), energy: drift("energy", 0.03),
                        kid: d.string(forKey: "kid") ?? "",
                        fur: Color(hex: d.string(forKey: "fur") ?? "F2B57A"),
                        sky: Color(hex: d.string(forKey: "sky") ?? "BFE3F5"), known: true)
    }
}

struct PetFace: View {
    let fur: Color
    let asleep: Bool

    var body: some View {
        GeometryReader { geo in
            let s = min(geo.size.width, geo.size.height)
            ZStack {
                Ellipse().fill(fur).frame(width: s * 0.3, height: s * 0.42).offset(x: -s * 0.27, y: -s * 0.27).rotationEffect(.degrees(-18))
                Ellipse().fill(fur).frame(width: s * 0.3, height: s * 0.42).offset(x: s * 0.27, y: -s * 0.27).rotationEffect(.degrees(18))
                Circle().fill(fur).frame(width: s * 0.86, height: s * 0.86)
                Ellipse().fill(Color(hex: "FFE9D2")).frame(width: s * 0.46, height: s * 0.32).offset(y: s * 0.16)
                if asleep {
                    Capsule().fill(Color(hex: "3A2A3E")).frame(width: s * 0.14, height: s * 0.035).offset(x: -s * 0.17, y: -s * 0.02)
                    Capsule().fill(Color(hex: "3A2A3E")).frame(width: s * 0.14, height: s * 0.035).offset(x: s * 0.17, y: -s * 0.02)
                } else {
                    Circle().fill(Color(hex: "3A2A3E")).frame(width: s * 0.13).offset(x: -s * 0.17, y: -s * 0.02)
                    Circle().fill(Color(hex: "3A2A3E")).frame(width: s * 0.13).offset(x: s * 0.17, y: -s * 0.02)
                    Circle().fill(.white).frame(width: s * 0.045).offset(x: -s * 0.15, y: -s * 0.05)
                    Circle().fill(.white).frame(width: s * 0.045).offset(x: s * 0.19, y: -s * 0.05)
                }
                Ellipse().fill(Color(hex: "3A2A3E")).frame(width: s * 0.09, height: s * 0.06).offset(y: s * 0.1)
                Ellipse().fill(Color(hex: "FF9DB5").opacity(0.7)).frame(width: s * 0.13, height: s * 0.07).offset(x: -s * 0.27, y: s * 0.11)
                Ellipse().fill(Color(hex: "FF9DB5").opacity(0.7)).frame(width: s * 0.13, height: s * 0.07).offset(x: s * 0.27, y: s * 0.11)
            }
            .frame(width: geo.size.width, height: geo.size.height)
        }
    }
}

struct Bar: View {
    let label: String
    let value: Double
    let color: Color

    var body: some View {
        VStack(alignment: .leading, spacing: 2) {
            Text(label).font(.system(size: 10, weight: .semibold, design: .rounded)).foregroundStyle(Color(hex: "6E6384"))
            GeometryReader { geo in
                ZStack(alignment: .leading) {
                    Capsule().fill(Color.white.opacity(0.7))
                    Capsule().fill(color).frame(width: max(6, geo.size.width * value))
                }
            }
            .frame(height: 7)
        }
    }
}

struct PocketPetWidgetView: View {
    @Environment(\.widgetFamily) var family
    let entry: PetEntry

    var body: some View {
        Group {
            if family == .systemSmall {
                VStack(spacing: 4) {
                    PetFace(fur: entry.fur, asleep: entry.asleep).frame(height: 80)
                    Text(entry.name).font(.system(size: 15, weight: .bold, design: .rounded)).foregroundStyle(Color(hex: "2E2440"))
                    Text(entry.known ? "Level \(entry.level)" : "Tap to visit").font(.system(size: 11, weight: .medium, design: .rounded)).foregroundStyle(Color(hex: "6E6384"))
                }
            } else {
                HStack(spacing: 14) {
                    PetFace(fur: entry.fur, asleep: entry.asleep).frame(width: 110, height: 110)
                    VStack(alignment: .leading, spacing: 6) {
                        Text(entry.mood).font(.system(size: 14, weight: .bold, design: .rounded)).foregroundStyle(Color(hex: "2E2440")).lineLimit(2)
                        Bar(label: "Hunger", value: entry.hunger, color: Color(hex: "FF9F5A"))
                        Bar(label: "Fun", value: entry.fun, color: Color(hex: "7C5CFF"))
                        Bar(label: "Energy", value: entry.energy, color: Color(hex: "5FAE5A"))
                    }
                }
            }
        }
        .containerBackground(for: .widget) {
            LinearGradient(colors: [entry.sky, Color(hex: "FFF8EF")], startPoint: .top, endPoint: .bottom)
        }
    }
}

@main
struct PocketPetWidget: Widget {
    var body: some WidgetConfiguration {
        StaticConfiguration(kind: "PocketPetWidget", provider: Provider()) { entry in
            PocketPetWidgetView(entry: entry)
        }
        .configurationDisplayName("Pocket Pet")
        .description("See how your pet is doing.")
        .supportedFamilies([.systemSmall, .systemMedium])
    }
}

extension Color {
    init(hex: String) {
        let clean = hex.trimmingCharacters(in: CharacterSet(charactersIn: "#"))
        var value: UInt64 = 0
        Scanner(string: clean).scanHexInt64(&value)
        self.init(red: Double((value >> 16) & 0xFF) / 255, green: Double((value >> 8) & 0xFF) / 255, blue: Double(value & 0xFF) / 255)
    }
}
