import PetCore
import SwiftUI

/// The alien waves from a little ship, leaves a letter, and a new star egg is already waiting.
struct FarewellView: View {
    @EnvironmentObject private var session: PetSession
    @State private var name = ""

    private var letter: HomeLetter? { session.record?.farewell }

    var body: some View {
        NavigationStack {
            ScrollView {
                if let letter {
                    VStack(spacing: 20) {
                        DepartureArtwork(form: letter.form)
                            .frame(maxWidth: 280)
                            .frame(maxWidth: .infinity)
                            .accessibilityLabel("\(letter.name) waving from a little spaceship")

                        Text("\(letter.name) is flying home")
                            .font(.largeTitle.weight(.semibold))
                            .multilineTextAlignment(.center)
                            .minimumScaleFactor(0.6)
                            .lineLimit(3)

                        Text(letter.message)
                            .font(.body)
                            .multilineTextAlignment(.leading)
                            .foregroundStyle(.primary)
                            .frame(maxWidth: .infinity, alignment: .leading)
                            .fixedSize(horizontal: false, vertical: true)

                        Text("A new star egg is here. It carries \(letter.trait.tint.phrase) from \(letter.trait.fromName).")
                            .font(.callout)
                            .foregroundStyle(.secondary)
                            .fixedSize(horizontal: false, vertical: true)

                        TextField("Name the new egg", text: $name, prompt: Text("Mochi"))
                            .textFieldStyle(.roundedBorder)
                            .textInputAutocapitalization(.words)
                            .accessibilityLabel("Name for the new egg")
                            .onChange(of: name) { _, newValue in
                                if newValue.count > 24 {
                                    name = String(newValue.prefix(24))
                                }
                            }

                        Button {
                            session.dismissFarewell(naming: name)
                        } label: {
                            Text("Meet the new egg")
                                .frame(maxWidth: .infinity, minHeight: 48)
                        }
                        .buttonStyle(.candy)
                        .accessibilityHint("Closes the letter and shows the new egg.")
                    }
                    .padding(24)
                }
            }
            .scrollDismissesKeyboard(.interactively)
            .background(PocketBackground().ignoresSafeArea())
            .navigationTitle("Pocket Pet")
            .navigationBarTitleDisplayMode(.inline)
        }
    }
}

/// A small ship and a waving alien, drawn with the same shapes as the pet.
struct DepartureArtwork: View {
    var form: AdultForm?
    @Environment(\.accessibilityReduceMotion) private var reduceMotion
    @State private var lift = false

    var body: some View {
        ZStack {
            PetCreatureView(
                stage: form == nil ? .baby : .adult,
                mood: .joyful,
                form: form,
                animates: false,
                accessibilityLabel: "Waving alien"
            )
            .frame(width: 140, height: 140)
            .offset(y: lift ? -36 : 8)
            ship
                .offset(y: lift ? -8 : 70)
        }
        .frame(height: 260)
        .onAppear {
            guard !reduceMotion else { return }
            withAnimation(.easeInOut(duration: 2.4).repeatForever(autoreverses: true)) {
                lift = true
            }
        }
        .accessibilityHidden(true)
    }

    private var ship: some View {
        ZStack {
            Capsule()
                .fill(Color(red: 0.72, green: 0.62, blue: 0.95))
                .frame(width: 120, height: 36)
            Circle()
                .fill(Color(red: 0.85, green: 0.93, blue: 1))
                .frame(width: 22, height: 22)
                .offset(y: -10)
            Ellipse()
                .fill(Color(red: 1, green: 0.78, blue: 0.55))
                .frame(width: 16, height: 22)
                .offset(y: 24)
        }
    }
}

struct DressingRoomView: View {
    @EnvironmentObject private var session: PetSession
    @Environment(\.dismiss) private var dismiss

    var body: some View {
        let pet = session.record?.pet
        let wardrobe = session.record?.progress.wardrobe ?? .plain
        let stage = pet?.stage ?? .egg
        let form = pet?.displayForm
        ScrollView {
            VStack(spacing: 16) {
                PetCreatureView(
                    stage: stage,
                    mood: pet.map { PetMood.resolve($0) } ?? .egging,
                    form: form,
                    tint: pet?.trait?.tint,
                    outfit: session.record?.progress.outfitID,
                    shell: wardrobe.shell,
                    eyes: wardrobe.eyes,
                    antenna: wardrobe.antenna,
                    marking: wardrobe.marking,
                    accessibilityLabel: "Your alien in the dressing room"
                )
                .frame(width: 200, height: 200)
                .padding(10)
                .background(
                    Circle().fill(RadialGradient(colors: [Color.white, Color.white.opacity(0)], center: .center, startRadius: 10, endRadius: 140))
                )
                ForEach(LookSlot.allCases, id: \.self) { slot in
                    VStack(alignment: .leading, spacing: 8) {
                        PocketSectionTitle(slot.spoken)
                        ScrollView(.horizontal, showsIndicators: false) {
                            HStack(spacing: 10) {
                                ForEach(LookBook.options.filter { $0.slot == slot }) { option in
                                    lookCard(option, wardrobe: wardrobe, stage: stage, form: form)
                                }
                            }
                        }
                    }
                    .pocketCard(padding: 14)
                }
            }
            .padding(16)
        }
        .background(PocketBackground().ignoresSafeArea())
        .navigationTitle("Style studio")
        .pocketScreen()
        .navigationBarTitleDisplayMode(.inline)
        .toolbar {
            ToolbarItem(placement: .topBarTrailing) {
                CosmicCloseButton(label: "Close dressing room") { dismiss() }
            }
        }
    }

    private func lookCard(_ option: LookOption, wardrobe: Wardrobe, stage: LifeStage, form: AdultForm?) -> some View {
        let owned = wardrobe.owned.contains(option.id)
        let worn = wardrobe.equipped(in: option.slot) == option.id
        let fits = LookBook.fits(option, stage: stage, form: form)
        return VStack(spacing: 6) {
            Circle()
                .fill(swatch(option.id))
                .frame(width: 46, height: 46)
                .overlay(Circle().strokeBorder(Color.white, lineWidth: 2))
                .overlay(Circle().stroke(worn ? PocketTheme.grape : Color.clear, lineWidth: 3).padding(-4))
                .opacity(owned ? 1 : 0.45)
            Text("Lv \(option.level)")
                .font(.system(size: 10, design: .rounded).weight(.bold))
            if owned {
                Button(worn ? "On" : "Wear") { session.wearLook(option.id) }
                    .buttonStyle(CandyButtonStyle(kind: worn ? .secondary : .mint, corner: 12, height: 28))
                    .disabled(!fits || worn)
            } else {
                Button {
                    session.buyLook(option.id)
                } label: {
                    HStack(spacing: 3) {
                        GemGlyph().frame(width: 12, height: 12)
                        Text("\(option.price)")
                    }
                }
                .buttonStyle(CandyButtonStyle(kind: .gold, corner: 12, height: 28))
            }
        }
        .font(.system(.caption, design: .rounded).weight(.bold))
        .frame(width: 84)
        .padding(8)
        .background(RoundedRectangle(cornerRadius: 16, style: .continuous).fill(PocketTheme.grape.opacity(0.07)))
        .accessibilityLabel(option.id)
    }

    private func swatch(_ id: String) -> Color {
        switch id {
        case "shell.stripes": return Color(red: 0.75, green: 0.65, blue: 0.95)
        case "shell.stars": return Color(red: 0.95, green: 0.85, blue: 0.45)
        case "eyes.star": return Color(red: 1, green: 0.9, blue: 0.5)
        case "eyes.soft": return Color(red: 1, green: 0.7, blue: 0.8)
        case "antenna.star": return Color(red: 0.7, green: 0.6, blue: 1)
        case "antenna.heart": return Color(red: 1, green: 0.55, blue: 0.7)
        case "marking.freckles": return Color(red: 0.85, green: 0.7, blue: 0.6)
        case "marking.belly": return Color(red: 1, green: 0.86, blue: 0.4)
        default: return Color(red: 0.9, green: 0.86, blue: 1)
        }
    }
}

struct ShopView: View {
    @EnvironmentObject private var session: PetSession
    @Environment(\.dismiss) private var dismiss
    @State private var pending: Goods?
    @State private var pendingPrice: Int?
    @State private var buyingDeal = false
    @State private var tab = 0
    @State private var sparkle = false

    private let tabs = ["Snacks", "Toys", "Looks", "Skies"]

    var body: some View {
        let progress = session.record?.progress ?? PlayerProgress()
        let day = DayStamp.capture(session.currentDate, calendar: .current)
        let offer = DailyDeal.offer(on: day)
        let stamp = "\(day.year)-\(day.month)-\(day.day)"
        let dealTaken = progress.dealStamp == stamp && progress.dealBought
        let seconds = Int(DailyDeal.secondsLeft(now: session.currentDate))
        ZStack {
            PocketBackground(theme: "bg_shop").ignoresSafeArea()
            ScrollView {
                VStack(spacing: 16) {
                    Color.clear.frame(height: 78)
                    shelfDecor
                    HStack(spacing: 12) {
                        PetCreatureView(
                            stage: .adult,
                            mood: .joyful,
                            form: .star,
                            animates: true,
                            accessibilityLabel: "Shopkeeper"
                        )
                        .frame(width: 84, height: 84)
                        VStack(alignment: .leading, spacing: 6) {
                            Text("Station Shop")
                                .font(PocketTheme.title(.title2))
                            Text("Snacks, toys, looks and skies")
                                .font(PocketTheme.body(.caption))
                                .foregroundStyle(PocketTheme.inkSoft)
                            GemPill(count: progress.coins)
                        }
                        Spacer()
                    }
                    .pocketCard(padding: 12)
                    if let offer {
                        Button {
                            pending = offer.0
                            pendingPrice = offer.1
                            buyingDeal = true
                        } label: {
                            VStack(alignment: .leading, spacing: 6) {
                                Label("DAILY DEAL", systemImage: "sparkles")
                                    .font(.system(.caption, design: .rounded).weight(.heavy))
                                    .foregroundStyle(PocketTheme.candy)
                                Text(offer.0.name)
                                    .font(.system(.title3, design: .rounded).weight(.bold))
                                ChipStrip(chips: offer.0.chips)
                                HStack {
                                    CareGlyph(stat: .gems, side: 16)
                                    Text("\(offer.1)")
                                    Spacer()
                                    Text(dealTaken ? "Taken" : String(format: "%d:%02d", seconds / 3600, (seconds % 3600) / 60))
                                }
                                .font(.system(.subheadline, design: .rounded).weight(.bold))
                            }
                            .frame(maxWidth: .infinity, alignment: .leading)
                            .pocketCard(fill: PocketTheme.cardStrong, padding: 14)
                            .overlay(
                                RoundedRectangle(cornerRadius: PocketTheme.corner, style: .continuous)
                                    .strokeBorder(PocketTheme.goldGradient, lineWidth: 3)
                            )
                        }
                        .buttonStyle(.plain)
                        .disabled(dealTaken)
                    }
                    PocketSegmented(titles: tabs, selection: $tab)
                    VStack(spacing: 10) {
                        ForEach(shelf) { item in
                            shelfCard(item, progress: progress, bob: 0)
                        }
                    }
                    .animation(.spring(duration: 0.3), value: tab)
                    if progress.outfitID != nil {
                        Button("Take the outfit off") { session.equipOutfit(nil) }
                    }
                    if progress.backgroundID != nil {
                        Button("Use the usual sky") { session.equipBackground(nil) }
                    }
                }
                .padding(16)
            }
            if sparkle {
                ForEach(0..<6, id: \.self) { index in
                    CareGlyph(stat: .gems, side: 16)
                        .offset(x: CGFloat(index - 3) * 18, y: sparkle ? -160 : 40)
                        .opacity(sparkle ? 0 : 1)
                }
                .allowsHitTesting(false)
            }
        }
        .onChange(of: sparkle) { _, flying in
            guard flying else { return }
            Task { @MainActor in
                try? await Task.sleep(nanoseconds: 800_000_000)
                sparkle = false
            }
        }
        .navigationTitle("Shop")
        .navigationBarTitleDisplayMode(.inline)
        .toolbar {
            ToolbarItem(placement: .topBarTrailing) {
                CosmicCloseButton(label: "Close shop") { dismiss() }
            }
        }
        .overlay {
            if let pending {
                BuyConfirm(item: pending, price: pendingPrice) {
                    if buyingDeal {
                        session.buyDeal()
                    } else {
                        session.buy(pending.id)
                    }
                    withAnimation(.easeOut(duration: 0.8)) { sparkle = true }
                    self.pending = nil
                    buyingDeal = false
                } onClose: {
                    self.pending = nil
                    buyingDeal = false
                }
            }
        }
    }

    private var shelfDecor: some View {
        TimelineView(.animation(minimumInterval: 1.0 / 12.0)) { timeline in
            let time = timeline.date.timeIntervalSinceReferenceDate
            HStack(spacing: 14) {
                ForEach(Array([GameArt.gemStar, GameArt.gemMoon, GameArt.gemHeart, GameArt.gemDonut, GameArt.planet(4)].enumerated()), id: \.offset) { index, name in
                    CatalogImage(name: name) { Color.clear.frame(width: 48, height: 48) }
                        .frame(width: 52, height: 52)
                        .offset(y: sin(time * 1.5 + Double(index)) * 5)
                        .shadow(color: .white.opacity(0.35), radius: 6)
                }
            }
            .frame(maxWidth: .infinity)
        }
        .accessibilityHidden(true)
    }

    private var shelf: [Goods] {
        Shop.catalog.filter { item in
            switch tab {
            case 1: if case .toy = item.kind { return true } else { return false }
            case 2: if case .outfit = item.kind { return true } else { return false }
            case 3: if case .background = item.kind { return true } else { return false }
            default: return !item.isDurable && { if case .toy = item.kind { return false } else { return true } }()
            }
        }
    }

    private func shelfCard(_ item: Goods, progress: PlayerProgress, bob: Double) -> some View {
        let locked = session.level < item.unlockLevel
        let owned = item.isDurable && progress.ownedIDs.contains(item.id)
        let wearing = progress.outfitID == item.id || progress.backgroundID == item.id
        return HStack(spacing: 12) {
            ZStack {
                RoundedRectangle(cornerRadius: 14, style: .continuous)
                    .fill(goodsTint(item).opacity(0.18))
                Image(systemName: goodsSymbol(item))
                    .font(.system(size: 22, weight: .bold))
                    .foregroundStyle(goodsTint(item))
            }
            .frame(width: 52, height: 52)
            VStack(alignment: .leading, spacing: 4) {
                Text(item.name)
                    .font(PocketTheme.label(.headline))
                ChipStrip(chips: item.chips)
                if locked {
                    Label("Level \(item.unlockLevel)", systemImage: "lock.fill")
                        .font(PocketTheme.label(.caption))
                        .foregroundStyle(PocketTheme.inkSoft)
                }
            }
            Spacer(minLength: 6)
            VStack(alignment: .trailing, spacing: 6) {
                if owned {
                    Button {
                        if case .outfit = item.kind { session.equipOutfit(item.id) }
                        else { session.equipBackground(item.id) }
                    } label: {
                        Text(wearing ? "On" : "Use")
                    }
                    .buttonStyle(CandyButtonStyle(kind: wearing ? .secondary : .mint, corner: 14, height: 34))
                    .frame(width: 84)
                    .disabled(wearing)
                } else {
                    Button {
                        pending = item
                        pendingPrice = item.price
                        buyingDeal = false
                    } label: {
                        HStack(spacing: 4) {
                            GemGlyph().frame(width: 14, height: 14)
                            Text("\(item.price)")
                        }
                    }
                    .buttonStyle(CandyButtonStyle(kind: .gold, corner: 14, height: 34))
                    .frame(width: 84)
                    .disabled(locked)
                }
                if !item.isDurable, (progress.stock[item.id] ?? 0) > 0 {
                    Button {
                        session.useItem(item.id)
                    } label: {
                        Text("Use ×\(progress.stock[item.id] ?? 0)")
                    }
                    .buttonStyle(CandyButtonStyle(kind: .mint, corner: 14, height: 34))
                    .frame(width: 84)
                }
            }
            .font(PocketTheme.label(.subheadline))
        }
        .pocketCard(corner: 20, padding: 12)
        .opacity(locked ? 0.6 : 1)
        .accessibilityElement(children: .combine)
    }

    private func goodsSymbol(_ item: Goods) -> String {
        switch item.kind {
        case .food(_, _, let treat, _): return treat ? "birthday.cake.fill" : "fork.knife"
        case .toy: return "teddybear.fill"
        case .tonic: return "drop.fill"
        case .charm: return "sparkles"
        case .outfit: return "tshirt.fill"
        case .background: return "moon.stars.fill"
        default: return "gift.fill"
        }
    }

    private func goodsTint(_ item: Goods) -> Color {
        switch item.kind {
        case .food: return StatTint.fed
        case .toy: return StatTint.happy
        case .tonic: return PocketTheme.mint
        case .charm: return PocketTheme.gold
        case .outfit: return PocketTheme.candy
        case .background: return PocketTheme.grape
        default: return PocketTheme.grape
        }
    }
}

struct ChipStrip: View {
    var chips: [CareChip]

    var body: some View {
        HStack(spacing: 6) {
            ForEach(Array(chips.enumerated()), id: \.offset) { _, chip in
                ChipFace(chip: chip)
            }
        }
    }
}

struct BuyConfirm: View {
    var item: Goods
    var price: Int?
    var onBuy: () -> Void
    var onClose: () -> Void

    var body: some View {
        ZStack {
            Color.black.opacity(0.35).ignoresSafeArea()
            VStack(spacing: 14) {
                Text(item.name)
                    .font(.system(.title2, design: .rounded).weight(.bold))
                ChipStrip(chips: item.chips)
                HStack(spacing: 6) {
                    CareGlyph(stat: .gems, side: 22)
                    Text("\(price ?? item.price)")
                        .font(.system(.title3, design: .rounded).weight(.bold))
                }
                HStack(spacing: 12) {
                    Button("Not now", action: onClose)
                    Button("Buy", action: onBuy)
                }
                .font(.system(.headline, design: .rounded).weight(.bold))
                .buttonStyle(.candy)
            }
            .padding(24)
            .background(PocketModalBackground())
            .padding(28)
        }
        .accessibilityAddTraits(.isModal)
    }
}

struct TodayView: View {
    @EnvironmentObject private var session: PetSession
    @Environment(\.dismiss) private var dismiss

    var body: some View {
        let progress = session.record?.progress ?? PlayerProgress()
        let level = session.level
        let into = progress.xp - LevelTable.xpToReach(level)
        let span = max(1, LevelTable.xpToReach(level + 1) - LevelTable.xpToReach(level))
        ScrollView {
            VStack(alignment: .leading, spacing: 14) {
                panel {
                    HStack(spacing: 12) {
                        LevelBadge(level: level, progress: Double(into) / Double(span))
                            .scaleEffect(1.3)
                            .frame(width: 46, height: 46)
                        VStack(alignment: .leading, spacing: 2) {
                            Text("Level \(level)")
                                .font(PocketTheme.title(.title2))
                            Label(progress.streak.count == 1 ? "1 day streak" : "\(progress.streak.count) day streak", systemImage: "flame.fill")
                                .font(PocketTheme.label(.subheadline))
                                .foregroundStyle(PocketTheme.candy)
                        }
                    }
                    GoalMeter(title: "\(into) / \(span) XP to level \(level + 1)", fraction: Double(into) / Double(span), ink: PocketTheme.ink)
                }
                panel {
                    PocketSectionTitle("Daily tasks", systemImage: "checklist")
                    ForEach(DailyTask.allCases, id: \.self) { task in
                        HStack(spacing: 12) {
                            Image(systemName: progress.daily.isComplete(task) ? "checkmark.circle.fill" : "circle")
                                .font(.system(size: 24, weight: .bold))
                                .foregroundStyle(progress.daily.isComplete(task) ? PocketTheme.mint : PocketTheme.inkSoft.opacity(0.4))
                            VStack(alignment: .leading, spacing: 2) {
                                Text(task.title)
                                    .font(PocketTheme.label(.headline))
                                Text(taskLine(task, progress: progress))
                                    .font(PocketTheme.body(.caption))
                                    .foregroundStyle(PocketTheme.inkSoft)
                            }
                            Spacer(minLength: 6)
                            if progress.daily.isComplete(task), !progress.daily.claimed.contains(task) {
                                Button {
                                    session.claim(task)
                                } label: {
                                    HStack(spacing: 4) {
                                        GemGlyph().frame(width: 14, height: 14)
                                        Text("+\(task.reward)")
                                    }
                                }
                                .buttonStyle(CandyButtonStyle(kind: .gold, corner: 14, height: 34))
                                .frame(width: 84)
                            }
                        }
                        .padding(12)
                        .frame(maxWidth: .infinity, alignment: .leading)
                        .background(RoundedRectangle(cornerRadius: 16, style: .continuous).fill(PocketTheme.grape.opacity(0.07)))
                        .accessibilityElement(children: .combine)
                    }
                }
                panel {
                    PocketSectionTitle("Achievements", systemImage: "trophy.fill")
                    if progress.achievements.isEmpty {
                        Text("Look after your alien and these will fill in.")
                            .font(.system(.body, design: .rounded))
                            .foregroundStyle(.secondary)
                    } else {
                        ForEach(progress.achievements, id: \.self) { item in
                            Label(item.title, systemImage: "medal.fill")
                                .font(PocketTheme.label(.subheadline))
                                .padding(10)
                                .frame(maxWidth: .infinity, alignment: .leading)
                                .background(Capsule().fill(PocketTheme.gold.opacity(0.18)))
                        }
                    }
                }
            }
            .padding(16)
        }
        .background(PocketBackground().ignoresSafeArea())
        .pocketScreen()
        .navigationTitle("Today")
        .navigationBarTitleDisplayMode(.inline)
        .toolbar {
            ToolbarItem(placement: .topBarTrailing) {
                CosmicCloseButton(label: "Close today") { dismiss() }
            }
        }
    }

    private func panel<Content: View>(@ViewBuilder content: () -> Content) -> some View {
        VStack(alignment: .leading, spacing: 10, content: content)
            .frame(maxWidth: .infinity, alignment: .leading)
            .pocketCard()
    }

    private func taskLine(_ task: DailyTask, progress: PlayerProgress) -> String {
        if progress.daily.claimed.contains(task) { return "Collected" }
        switch task {
        case .playGames: return "\(min(progress.daily.gamesPlayed, 2)) / 2"
        case .healthyMeal: return progress.daily.healthyMeals > 0 ? "Done" : "Not yet"
        case .tuckIn: return progress.daily.tuckedIn ? "Done" : "Not yet"
        }
    }
}

struct AwaySummaryCard: View {
    var report: AwayReport
    var onOpen: () -> Void
    var onClose: () -> Void

    var body: some View {
        ZStack {
            Color.black.opacity(0.35).ignoresSafeArea()
            VStack(alignment: .leading, spacing: 10) {
                Text("While you were away")
                    .font(.system(.title2, design: .rounded).weight(.bold))
                ForEach(report.lines, id: \.self) { line in
                    Text(line)
                        .font(.system(.body, design: .rounded))
                }
                if report.gift > 0 {
                    ChipFace(chip: CareChip(stat: .gems, amount: report.gift))
                }
                HStack {
                    Button("Look", action: onOpen)
                    Button("Yay!", action: onClose)
                }
                .font(.system(.headline, design: .rounded).weight(.bold))
                .buttonStyle(.candy)
            }
            .padding(24)
            .background(PocketModalBackground())
            .padding(28)
        }
        .accessibilityAddTraits(.isModal)
    }
}

struct AwayView: View {
    @EnvironmentObject private var session: PetSession
    @Environment(\.dismiss) private var dismiss

    var body: some View {
        let world = session.record?.world ?? AwayWorld.fresh(at: session.currentDate)
        let now = session.currentDate
        ScrollView {
            VStack(alignment: .leading, spacing: 14) {
                Text(world.doodle.isEmpty ? "The room is tidy." : roomLine(world.doodle))
                    .font(.system(.body, design: .rounded))
                if !world.diary.isEmpty {
                    Text(world.diary[0])
                        .font(.system(.callout, design: .rounded))
                }
                if !world.requestText.isEmpty {
                    Text(world.requestText)
                        .font(.system(.callout, design: .rounded).weight(.bold))
                }
                VStack(alignment: .leading, spacing: 8) {
                    PocketSectionTitle("Star garden", systemImage: "leaf.fill")
                    if world.seeds.isEmpty {
                        Text("Plant a star seed from the shop.")
                            .font(.system(.body, design: .rounded))
                    }
                    ForEach(world.seeds) { seed in
                        Text(stageName(seed.stage(at: now)))
                            .font(.system(.headline, design: .rounded))
                    }
                    HStack(spacing: 10) {
                        Button("Plant") { session.plantSeed() }
                            .buttonStyle(CandyButtonStyle(kind: .mint, height: 40))
                        Button("Harvest") { session.harvestGarden() }
                            .buttonStyle(CandyButtonStyle(kind: .gold, height: 40))
                    }
                }
                .frame(maxWidth: .infinity, alignment: .leading)
                .pocketCard(padding: 14)
                VStack(alignment: .leading, spacing: 8) {
                    PocketSectionTitle("Gem tree", systemImage: "tree.fill")
                    ChipFace(chip: CareChip(stat: .gems, amount: max(AwayLife.pendingGems(world, at: now), 0)))
                    Button("Collect") { session.collectTree() }
                        .buttonStyle(CandyButtonStyle(kind: .gold, height: 40))
                }
                .frame(maxWidth: .infinity, alignment: .leading)
                .pocketCard(padding: 14)
                VStack(alignment: .leading, spacing: 8) {
                    PocketSectionTitle("Space trip", systemImage: "airplane")
                    if let trip = world.trip, !trip.isBack(at: now) {
                        Text("Traveling")
                            .font(.system(.body, design: .rounded))
                    } else if world.trip != nil {
                        Button("Welcome home") { session.collectTrip() }
                            .buttonStyle(CandyButtonStyle(kind: .primary, height: 40))
                    } else {
                        HStack(spacing: 10) {
                            Button("1 hour") { session.launchTrip(hours: 1) }
                            Button("4 hours") { session.launchTrip(hours: 4) }
                            Button("8 hours") { session.launchTrip(hours: 8) }
                        }
                        .buttonStyle(CandyButtonStyle(kind: .secondary, height: 40))
                    }
                    ForEach(world.postcards) { card in
                        VStack(alignment: .leading, spacing: 4) {
                            Text(card.title)
                                .font(.system(.headline, design: .rounded))
                            Text(card.message)
                                .font(.system(.body, design: .rounded))
                        }
                    }
                }
                .frame(maxWidth: .infinity, alignment: .leading)
                .pocketCard(padding: 14)
            }
            .padding(16)
        }
        .background(PocketBackground().ignoresSafeArea())
        .navigationTitle("Away")
        .pocketScreen()
        .navigationBarTitleDisplayMode(.inline)
        .toolbar {
            ToolbarItem(placement: .topBarTrailing) {
                CosmicCloseButton(label: "Close away") { dismiss() }
            }
        }
    }

    private func stageName(_ stage: Int) -> String {
        switch stage {
        case 1: return "Sprout"
        case 2: return "Bud"
        case 3: return "Ready"
        default: return "Seed"
        }
    }

    private func roomLine(_ doodle: String) -> String {
        switch doodle {
        case "doodle": return "There are new doodles on the wall."
        case "toys": return "A toy is out of place."
        case "nap": return "The bed is rumpled from an extra nap."
        default: return "The room is tidy."
        }
    }
}
