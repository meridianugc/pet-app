import AVFoundation
import Combine
import Foundation
import MultipeerConnectivity
import PetCore
import UIKit
import WidgetKit

struct MeterPop: Equatable, Identifiable {
    var id = UUID()
    var stat: CareStat
    var amount: Int
}

struct PlayReward: Equatable {
    var title: String
    var score: Int
    var gems: Int
    var xp: Int
    var isBest: Bool
    var gamesPlayed: Int
}

enum CareAsk: Equatable {
    case feed
    case item(String)
}

enum ReminderAccess: Equatable {
    case unknown
    case notAsked
    case allowed
    case denied
}

/// Owns the saved pet, catches it up to the clock, and talks to reminders and the widget.
@MainActor
final class PetSession: ObservableObject {
    @Published private(set) var record: PetRecord?
    @Published private(set) var loadError: String?
    @Published private(set) var saveError: String?
    @Published var note: String?
    @Published var speech: String = ""
    @Published private(set) var reminderAccess: ReminderAccess = .unknown
    @Published var playReward: PlayReward?
    @Published var meterPops: [MeterPop] = []
    @Published var careAsk: CareAsk?
    @Published var awayReport: AwayReport?
    @Published var openShopAfterGame = false

    let usesAppGroup: Bool

    private let store: PetFileStore
    private let engine: PetEngine
    private let scheduler: PetNotificationScheduler

    init(
        store: PetFileStore,
        usesAppGroup: Bool,
        scheduler: PetNotificationScheduler? = nil
    ) {
        self.store = store
        self.usesAppGroup = usesAppGroup
        // Default arguments are nonisolated, so the main-actor scheduler is created here.
        self.scheduler = scheduler ?? PetNotificationScheduler()
        self.engine = PetEngine()
        loadFromDisk()
        Task { @MainActor in
            await refreshReminderAccess()
        }
    }

    var currentDate: Date {
        Date().addingTimeInterval(record?.debugTimeOffset ?? 0)
    }

    func sceneBecameActive() {
        refresh(includeAlreadyLow: false)
    }

    func sceneEnteredBackground() {
        refresh(includeAlreadyLow: true)
    }

    func refresh(includeAlreadyLow: Bool) {
        Task { @MainActor in
            await refreshReminderAccess()
        }
        guard let record else { return }
        persist(record, includeAlreadyLow: includeAlreadyLow)
    }

    /// Screenshot helper: a hatched baby so Home opens in the bedroom.
    func previewBaby(named name: String) {
        let now = Date()
        let pet = Pet(
            id: UUID(),
            name: name,
            stage: .baby,
            stageStartedAt: now,
            createdAt: now,
            bornAt: now,
            hunger: 72,
            happiness: 84,
            energy: 78,
            isSleeping: false,
            sleepStartedAt: nil,
            passedOut: false,
            criticalSince: nil,
            wentHomeAt: nil,
            homeReason: nil,
            lastSimulatedAt: now
        )
        persist(PetRecord(pet: pet), includeAlreadyLow: false)
    }

    func createPet(named name: String) {
        quarantineUnreadableFile()
        loadError = nil
        note = nil
        let pet = Pet.freshEgg(name: name, at: Date())
        persist(PetRecord(pet: pet), includeAlreadyLow: false)
    }

    func hatchNewEgg(named name: String) {
        let offset = record?.debugTimeOffset ?? 0
        let dismissed = record?.notificationPromptDismissed ?? false
        let pet = Pet.freshEgg(name: name, at: Date().addingTimeInterval(offset))
        note = nil
        persist(
            PetRecord(pet: pet, debugTimeOffset: offset, notificationPromptDismissed: dismissed),
            includeAlreadyLow: false
        )
    }

    var isTraveling: Bool {
        record?.world.traveling(at: currentDate) ?? false
    }

    func feed() {
        if isTraveling {
            note = "They're off on a trip."
            return
        }
        if record?.pet.isSleeping == true {
            careAsk = .feed
            return
        }
        perform(.feed)
    }

    func confirmCare() {
        let ask = careAsk
        careAsk = nil
        perform(.wake)
        switch ask {
        case .feed:
            perform(.feed)
        case let .item(id):
            useItem(id)
        case nil:
            break
        }
    }

    func dismissCare() {
        careAsk = nil
    }

    var level: Int { LevelTable.level(for: record?.progress.xp ?? 0) }

    /// How far the player is from this level to the next, 0...1.
    var levelProgress: Double {
        let xp = record?.progress.xp ?? 0
        let floor = LevelTable.xpToReach(level)
        let ceiling = LevelTable.xpToReach(level + 1)
        guard ceiling > floor else { return 1 }
        return min(1, max(0, Double(xp - floor) / Double(ceiling - floor)))
    }

    func powerCount(_ kind: PowerUpKind) -> Int {
        guard let record else { return 0 }
        return record.progress.powers.count(kind, now: currentDate)
    }

    func spendPower(_ kind: PowerUpKind) -> Bool {
        guard var record else { return false }
        guard let pouch = record.progress.powers.spending(kind, now: currentDate) else { return false }
        record.progress.powers = pouch
        persist(record, includeAlreadyLow: false)
        return true
    }

    func buyPower(_ kind: PowerUpKind) {
        guard var record else { return }
        guard let (pouch, coins) = record.progress.powers.buying(kind, coins: record.progress.coins, now: currentDate) else {
            note = "Not enough star gems, or that tool is full."
            return
        }
        record.progress.powers = pouch
        record.progress.coins = coins
        note = nil
        persist(record, includeAlreadyLow: false)
    }

    func recordStars(id: String, stars: Int) {
        guard var record, stars > 0 else { return }
        _ = record.progress.noteBest(gameID: id, score: stars)
        persist(record, includeAlreadyLow: false)
    }

    func dismissReward() {
        playReward = nil
    }

    func finishGame(points: Int, gameID: String? = nil, title: String = "Game", showPopup: Bool = true) {
        guard var record else { return }
        let now = currentDate
        var pet = engine.advance(record.pet, to: now)
        let solo = pet.isSleeping
        guard !record.world.traveling(at: now) else {
            note = "They're off on a trip."
            record.pet = pet
            persist(record, includeAlreadyLow: false)
            return
        }
        guard pet.stage != .egg, !pet.hasGoneHome, solo || pet.energy >= engine.rules.minimumEnergyToPlay else {
            note = pet.energy < engine.rules.minimumEnergyToPlay ? "Too tired to play." : "Not a good moment to play."
            record.pet = pet
            persist(record, includeAlreadyLow: false)
            return
        }
        let reward = GameRewards.reward(points: points, solo: solo)
        let gems = record.progress.gemPayout(base: reward.coins, now: now)
        if !solo {
            pet.happiness = min(engine.rules.statMax, pet.happiness + reward.happiness)
            pet.energy = max(engine.rules.statMin, pet.energy - reward.energyCost)
            if pet.stage == .baby { pet.care.plays += 1 }
        }
        pet.lastSimulatedAt = now
        record.pet = pet
        record.progress.coins += gems
        record.progress.xp += reward.xp
        record.progress.gamesFinished += 1
        var isBest = false
        if let gameID {
            isBest = record.progress.noteBest(gameID: gameID, score: points)
        }
        let calendar = Calendar.current
        record.progress.daily = DailyBoard.recordGame(record.progress.daily, on: now, calendar: calendar)
        record.progress.streak = Streak.mark(
            record.progress.streak,
            on: DayStamp.capture(now, calendar: calendar),
            calendar: calendar
        )
        note = nil
        speech = PetVoice.boast(game: title, score: points)
        PocketSound.shared.reward()
        if gameID != nil, showPopup {
            playReward = PlayReward(
                title: title,
                score: points,
                gems: gems,
                xp: reward.xp,
                isBest: isBest,
                gamesPlayed: record.progress.daily.gamesPlayed
            )
        }
        persist(record, includeAlreadyLow: false)
    }

    func buyDeal() {
        guard var record else { return }
        let day = DayStamp.capture(currentDate, calendar: .current)
        let stamp = "\(day.year)-\(day.month)-\(day.day)"
        if record.progress.dealStamp != stamp {
            record.progress.dealStamp = stamp
            record.progress.dealBought = false
        }
        guard !record.progress.dealBought, let (goods, price) = DailyDeal.offer(on: day) else {
            note = "That deal has already been taken."
            return
        }
        switch Shop.purchase(id: goods.id, price: price, progress: record.progress, level: level) {
        case let .success(progress):
            record.progress = progress
            record.progress.dealStamp = stamp
            record.progress.dealBought = true
            note = nil
            persist(record, includeAlreadyLow: false)
        case let .failure(error):
            note = shopNote(error)
        }
    }

    func buy(_ id: String) {
        guard var record else { return }
        switch Shop.purchase(id: id, progress: record.progress, level: level) {
        case let .success(progress):
            record.progress = progress
            note = "Tucked into the bag."
            persist(record, includeAlreadyLow: false)
        case let .failure(error):
            note = shopNote(error)
        }
    }

    func plantSeed() {
        guard var record else { return }
        let count = record.progress.stock["garden.seed"] ?? 0
        guard count > 0 else {
            note = "Buy a star seed first."
            return
        }
        guard let world = AwayLife.plant(record.world, at: currentDate) else {
            note = "The garden beds are full."
            return
        }
        record.world = world
        if count == 1 {
            record.progress.stock.removeValue(forKey: "garden.seed")
        } else {
            record.progress.stock["garden.seed"] = count - 1
        }
        note = nil
        persist(record, includeAlreadyLow: false)
    }

    func harvestGarden() {
        guard var record else { return }
        guard let (world, gems) = AwayLife.harvest(record.world, at: currentDate) else {
            note = "Nothing is ready to pick."
            return
        }
        record.world = world
        record.progress.coins += gems
        flash([CareChip(stat: .gems, amount: gems)])
        note = nil
        persist(record, includeAlreadyLow: false)
    }

    func launchTrip(hours: Int) {
        guard var record else { return }
        guard record.pet.stage != .egg, !record.pet.hasGoneHome else {
            note = "The egg stays here."
            return
        }
        guard let world = AwayLife.launch(record.world, hours: hours, at: currentDate) else {
            note = "They're already traveling."
            return
        }
        record.world = world
        note = nil
        persist(record, includeAlreadyLow: false)
    }

    func collectTrip() {
        guard var record else { return }
        guard let (world, card) = AwayLife.collectTrip(record.world, at: currentDate) else {
            note = "They aren't home yet."
            return
        }
        record.world = world
        record.progress.wardrobe.tripsFinished += 1
        let gems = card.souvenir.contains("helmet") ? 20 : 8
        record.progress.coins += gems
        flash([CareChip(stat: .gems, amount: gems)])
        note = nil
        persist(record, includeAlreadyLow: false)
    }

    func collectTree() {
        guard var record else { return }
        let (world, gems) = AwayLife.collectTree(record.world, at: currentDate)
        record.world = world
        guard gems > 0 else {
            note = "The tree is still growing."
            persist(record, includeAlreadyLow: false)
            return
        }
        record.progress.coins += gems
        flash([CareChip(stat: .gems, amount: gems)])
        note = nil
        persist(record, includeAlreadyLow: false)
    }

    func react(to touch: PetTouch) {
        guard var record else { return }
        let reaction = PetVoice.onTouch(touch, sleeping: record.pet.isSleeping)
        speech = reaction.line
        PocketSound.shared.voice()
        UIImpactFeedbackGenerator(style: reaction.pleased ? .soft : .rigid).impactOccurred()
        guard record.pet.stage != .egg, !record.pet.hasGoneHome, !record.pet.isSleeping else { return }
        let bump = reaction.pleased ? 1.0 : -1.0
        record.pet.happiness = min(engine.rules.statMax, max(engine.rules.statMin, record.pet.happiness + bump))
        record.pet.lastSimulatedAt = currentDate
        persist(record, includeAlreadyLow: false)
    }

    func currentRoom() -> PlayRoom {
        guard let record else { return PlayRoom.starter() }
        let saved = record.room ?? PlayRoom.starter(looseToy: record.world.looseToy)
        return saved.adoptingLooseToy(record.world.looseToy)
    }

    func saveRoom(_ room: PlayRoom, reward: Int = 0) {
        guard var record else { return }
        record.room = room
        if reward > 0 {
            record.progress.coins += reward
            if let loose = room.things.first(where: { $0.id == record.world.looseToy }), loose.tucked {
                record.world.looseToy = ""
                if record.world.doodle == "toys" { record.world.doodle = "" }
            }
            flash([CareChip(stat: .gems, amount: reward)])
        }
        persist(record, includeAlreadyLow: false)
    }

    func applyCloset(_ wear: ClosetWear) {
        guard var record else { return }
        record.progress.wardrobe = wear.wardrobe
        record.progress.outfitID = wear.outfitID
        persist(record, includeAlreadyLow: false)
    }

    func putToyAway() {
        guard var record else { return }
        guard let (world, gems) = AwayLife.putAway(record.world) else { return }
        record.world = world
        record.progress.coins += gems
        flash([CareChip(stat: .gems, amount: gems)])
        note = nil
        persist(record, includeAlreadyLow: false)
    }

    func dismissAway() {
        awayReport = nil
    }

    func useItem(_ id: String) {
        if id == "garden.seed" {
            plantSeed()
            return
        }
        guard var record else { return }
        if record.pet.isSleeping, let item = Shop.item(id), item.needsThePetAwake {
            careAsk = .item(id)
            return
        }
        switch Shop.consume(id: id, progress: record.progress) {
        case let .success((progress, effect)):
            record.progress = progress
            var pet = engine.advance(record.pet, to: currentDate)
            guard pet.stage != .egg, !pet.hasGoneHome, !pet.isSleeping else {
                record.progress.stock[id, default: 0] += 1
                note = "They're not ready for that."
                persist(record, includeAlreadyLow: false)
                return
            }
            pet = PetCare.apply(effect, to: pet, rules: engine.rules)
            pet.lastSimulatedAt = currentDate
            record.pet = pet
            if effect.gemBonusHours > 0 {
                record.progress.gemBonusPercent = effect.gemBonusPercent
                record.progress.gemBonusUntil = currentDate.addingTimeInterval(effect.gemBonusHours * 3600)
            }
            flash(effect.chips)
            if effect.hunger > 0 {
                record.progress.mealsFed += 1
            }
            record.progress.xp += effect.countsAsHealthyMeal ? 8 : 3
            if effect.countsAsHealthyMeal {
                praiseCare(&record.progress, at: currentDate)
            }
            note = effect.countsAsTreat ? "A sweet treat." : "Yum."
            if let claimed = AwayLife.claimRequest(record.world, itemID: id) {
                record.world = claimed.0
                record.pet.happiness = min(engine.rules.statMax, record.pet.happiness + Double(claimed.1))
                speech = claimed.0.requestText
                flash([CareChip(stat: .happy, amount: claimed.1)])
            }
            persist(record, includeAlreadyLow: false)
        case let .failure(error):
            note = shopNote(error)
        }
    }

    func claimDex(_ setName: String) {
        guard var record else { return }
        guard let (progress, gems) = StarDex.claim(
            setName: setName,
            progress: record.progress,
            collection: record.collection
        ) else {
            note = "That set isn't complete yet."
            return
        }
        record.progress = progress
        flash([CareChip(stat: .gems, amount: gems)])
        note = nil
        persist(record, includeAlreadyLow: false)
    }

    func buyLook(_ id: String) {
        guard var record else { return }
        switch LookBook.buy(
            id: id,
            wardrobe: record.progress.wardrobe,
            coins: record.progress.coins,
            level: level,
            achievements: record.progress.achievements
        ) {
        case let .success((wardrobe, coins)):
            record.progress.wardrobe = wardrobe
            record.progress.coins = coins
            note = nil
            persist(record, includeAlreadyLow: false)
        case let .failure(error):
            note = lookNote(error)
        }
    }

    func wearLook(_ id: String) {
        guard var record else { return }
        switch LookBook.wear(
            id: id,
            wardrobe: record.progress.wardrobe,
            stage: record.pet.stage,
            form: record.pet.displayForm
        ) {
        case let .success(wardrobe):
            record.progress.wardrobe = wardrobe
            note = nil
            persist(record, includeAlreadyLow: false)
        case let .failure(error):
            note = lookNote(error)
        }
    }

    private func lookNote(_ error: LookError) -> String {
        switch error {
        case .unknown: return "That look isn't here."
        case .lockedLevel(let level): return "Unlocks at level \(level)."
        case .lockedAchievement: return "A little more care unlocks that."
        case .lockedTrips(let count): return count == 1 ? "Finish a space trip first." : "Finish \(count) space trips first."
        case .notEnoughGems: return "Not enough star gems."
        case .alreadyOwned: return "You already have that look."
        case .notOwned: return "Buy it first."
        case .wrongStage: return "That look waits for another stage."
        }
    }

    func equipOutfit(_ id: String?) {
        guard var record else { return }
        switch Shop.equip(id, progress: record.progress) {
        case let .success(progress):
            record.progress = progress
            note = id == nil ? "Back to plain fur." : "Looking sharp."
            persist(record, includeAlreadyLow: false)
        case let .failure(error):
            note = shopNote(error)
        }
    }

    func equipBackground(_ id: String?) {
        guard var record else { return }
        switch Shop.equipBackground(id, progress: record.progress) {
        case let .success(progress):
            record.progress = progress
            note = id == nil ? "The usual sky." : "New sky."
            persist(record, includeAlreadyLow: false)
        case let .failure(error):
            note = shopNote(error)
        }
    }

    func claim(_ task: DailyTask) {
        guard var record else { return }
        let calendar = Calendar.current
        guard let (daily, coins) = DailyBoard.claim(task, state: record.progress.daily, on: currentDate, calendar: calendar) else {
            note = "That task isn't ready."
            return
        }
        record.progress.daily = daily
        record.progress.coins += coins
        record.progress.streak = Streak.mark(
            record.progress.streak,
            on: DayStamp.capture(currentDate, calendar: calendar),
            calendar: calendar
        )
        note = "\(coins) star gems"
        persist(record, includeAlreadyLow: false)
    }

    func toggleSleep() {
        guard let pet = record?.pet else { return }
        perform(pet.isSleeping ? .wake : .beginSleep)
    }

    func dismissFarewell(naming name: String) {
        guard var record, record.farewell != nil else { return }
        let trimmed = name.trimmingCharacters(in: .whitespacesAndNewlines)
        if !trimmed.isEmpty {
            record.pet.name = String(trimmed.prefix(24))
        }
        record.farewell = nil
        note = nil
        persist(record, includeAlreadyLow: false)
    }

    func dismissReminderPrompt() {
        guard var record else { return }
        record.notificationPromptDismissed = true
        persist(record, includeAlreadyLow: false)
    }

    func allowReminders() async {
        _ = await scheduler.requestAuthorization()
        await refreshReminderAccess()
        dismissReminderPrompt()
        if reminderAccess == .allowed {
            refresh(includeAlreadyLow: false)
        }
    }

    func refreshReminderAccess() async {
        switch await scheduler.authorizationStatus() {
        case .notDetermined:
            reminderAccess = .notAsked
        case .denied:
            reminderAccess = .denied
        case .authorized, .provisional, .ephemeral:
            reminderAccess = .allowed
        @unknown default:
            reminderAccess = .unknown
        }
    }

#if DEBUG
    func fastForward(by interval: TimeInterval) {
        guard var record else { return }
        record.debugTimeOffset += interval
        note = "Debug clock moved forward."
        persist(record, includeAlreadyLow: false)
    }

    func useRealClock() {
        guard var record else { return }
        record.debugTimeOffset = 0
        record.pet.lastSimulatedAt = Date()
        note = "Using the real clock. Stats stay where they are."
        persist(record, includeAlreadyLow: false)
    }

    func debugSkipStage() {
        guard let pet = record?.pet else { return }
        guard let left = engine.timeRemainingInStage(pet, at: currentDate) else {
            note = "Already grown up."
            return
        }
        fastForward(by: left + 1)
    }

    func debugFill() {
        debugAdjust(hunger: 80, happiness: 80, energy: 80, clearCrisis: true)
    }

    func debugMakeHungry() {
        debugAdjust(hunger: 18, clearCrisis: true)
    }

    func debugMakeSad() {
        debugAdjust(happiness: 18, clearCrisis: true)
    }

    func debugMakeTired() {
        debugAdjust(energy: 10, clearCrisis: true)
    }

    func debugBringToBrink() {
        let almost = engine.rules.neglectDuration - 120
        debugAdjust(hunger: 0, happiness: 55, energy: 40, crisisAge: almost)
    }

    func sendTestReminder() async {
        let name = record?.pet.name ?? "Your pet"
        note = await scheduler.sendTestReminder(petName: name)
        await refreshReminderAccess()
    }
#endif

    private func perform(_ action: CareAction) {
        guard var record else { return }
        let outcome = engine.perform(action, on: record.pet, at: currentDate)
        record.pet = outcome.pet
        note = outcome.note
        if outcome.applied {
            let calendar = Calendar.current
            switch action {
            case .feed:
                let happy = outcome.wasTreat ? -Int(engine.rules.overfeedHappinessPenalty) : Int(engine.rules.feedHappiness)
                flash([
                    CareChip(stat: .fed, amount: Int(engine.rules.feedHunger)),
                    CareChip(stat: .happy, amount: happy)
                ])
                record.progress.mealsFed += 1
                record.progress.xp += outcome.wasTreat ? 3 : 8
                if !outcome.wasTreat {
                    record.progress.daily = DailyBoard.recordHealthyMeal(record.progress.daily, on: currentDate, calendar: calendar)
                    praiseCare(&record.progress, at: currentDate)
                }
            case .beginSleep:
                record.progress.xp += 5
                record.progress.daily = DailyBoard.recordSleep(record.progress.daily, on: currentDate, calendar: calendar)
                praiseCare(&record.progress, at: currentDate)
            case .play, .wake:
                break
            }
        }
        persist(record, includeAlreadyLow: false)
    }

    private func flash(_ chips: [CareChip]) {
        meterPops = chips.filter { $0.amount != 0 }.map { MeterPop(stat: $0.stat, amount: $0.amount) }
        Task { @MainActor in
            try? await Task.sleep(nanoseconds: 1_200_000_000)
            meterPops = []
        }
    }

    private func praiseCare(_ progress: inout PlayerProgress, at date: Date) {
        let calendar = Calendar.current
        progress.streak = Streak.mark(progress.streak, on: DayStamp.capture(date, calendar: calendar), calendar: calendar)
    }

    private func shopNote(_ error: ShopError) -> String {
        switch error {
        case .unknownItem: return "That isn't in the shop."
        case .notEnoughCoins: return "Not enough star gems."
        case .levelLocked(let required): return "Unlocks at level \(required)."
        case .alreadyOwned: return "You already have that."
        case .noneLeft: return "None left."
        case .notWearable: return "That can't be worn."
        }
    }

    private func loadFromDisk() {
        do {
            guard var loaded = try store.load() else { return }
            let now = Date().addingTimeInterval(loaded.debugTimeOffset)
            settle(&loaded, now: now)
            self.record = loaded
            try? store.save(loaded)
            WidgetCenter.shared.reloadAllTimelines()
        } catch {
            loadError = "The saved pet could not be read."
        }
    }

    private func persist(_ record: PetRecord, includeAlreadyLow: Bool) {
        var record = record
        let now = Date().addingTimeInterval(record.debugTimeOffset)
        settle(&record, now: now)
        do {
            try store.save(record)
            saveError = nil
        } catch {
            saveError = "Couldn't save on this device. Check that there is free space."
        }
        self.record = record
        WidgetCenter.shared.reloadAllTimelines()
        let pet = record.pet
        let world = record.world
        Task { @MainActor in
            await scheduler.reschedule(pet: pet, world: world, now: now, includeAlreadyLow: includeAlreadyLow)
        }
    }

    private func settle(_ record: inout PetRecord, now: Date) {
        let before = record.pet
        let traveling = record.world.traveling(at: now)
        record.pet = engine.advance(
            record.pet,
            to: now,
            decayScale: traveling ? 0.4 : 1,
            playerLevel: LevelTable.level(for: record.progress.xp)
        )
        let caught = AwayLife.catchUp(record.world, at: now)
        record.world = caught.0
        if caught.1.gift > 0 {
            record.progress.coins += caught.1.gift
        }
        if !caught.1.lines.isEmpty {
            awayReport = caught.1
            let minutes = Int(now.timeIntervalSince(before.lastSimulatedAt) / 60)
            speech = PetVoice.greet(minutesAway: minutes)
        }
        if EvolutionBonus.applies(before: before, after: record.pet) {
            record.progress.coins += EvolutionBonus.coins
            record.progress.xp += EvolutionBonus.xp
        }
        if record.pet.hasGoneHome, record.farewell == nil {
            let trip = PetLineage.succeed(record.pet, collection: record.collection)
            record.collection = trip.collection
            record.farewell = trip.letter
            record.pet = engine.advance(trip.next, to: now)
        }
        record.collection = record.collection.noting(record.pet)
        record.progress.daily = DailyBoard.refreshed(record.progress.daily, on: now, calendar: .current)
        record.progress = Achievements.sync(record.progress, collection: record.collection)
    }

    private func quarantineUnreadableFile() {
        guard loadError != nil else { return }
        let broken = store.fileURL.deletingLastPathComponent()
            .appendingPathComponent("pet-record-broken.json")
        try? FileManager.default.removeItem(at: broken)
        try? FileManager.default.moveItem(at: store.fileURL, to: broken)
        loadError = nil
    }

#if DEBUG
    private func debugAdjust(
        hunger: Double? = nil,
        happiness: Double? = nil,
        energy: Double? = nil,
        clearCrisis: Bool = false,
        crisisAge: TimeInterval? = nil
    ) {
        guard var record else { return }
        guard record.pet.stage != .egg, !record.pet.hasGoneHome else {
            note = "That waits until the egg has hatched."
            return
        }
        let now = Date().addingTimeInterval(record.debugTimeOffset)
        record.pet = engine.advance(record.pet, to: now)
        if let hunger { record.pet.hunger = hunger }
        if let happiness { record.pet.happiness = happiness }
        if let energy { record.pet.energy = energy }
        record.pet.isSleeping = false
        record.pet.passedOut = false
        record.pet.sleepStartedAt = nil
        if let crisisAge {
            record.pet.criticalSince = now.addingTimeInterval(-crisisAge)
        } else if clearCrisis, record.pet.hunger > 0, record.pet.happiness > 0 {
            record.pet.criticalSince = nil
        }
        record.pet.lastSimulatedAt = now
        note = "Debug stats updated."
        persist(record, includeAlreadyLow: false)
    }
#endif
}

/// Short tones made in code. Nothing here is a recorded or licensed file.
@MainActor
final class PocketSound {
    static let shared = PocketSound()
    private let engine = AVAudioEngine()
    private let player = AVAudioPlayerNode()
    private let tune = AVAudioPlayerNode()
    private let format = AVAudioFormat(standardFormatWithSampleRate: 22_050, channels: 1)
    private var ready = false
    private var tuneOn = false
    private let speaker = AVSpeechSynthesizer()

    private init() {
        guard let format else { return }
        engine.attach(player)
        engine.attach(tune)
        engine.connect(player, to: engine.mainMixerNode, format: format)
        engine.connect(tune, to: engine.mainMixerNode, format: format)
        // Start audio off the main thread so the UI never waits on the audio session.
        nonisolated(unsafe) let audioEngine = engine
        DispatchQueue.global(qos: .userInitiated).async {
            let started: Bool
            do {
                // Playback so the cute sounds still play when the ringer switch is on silent.
                // The in-app mute button turns them off.
                try AVAudioSession.sharedInstance().setCategory(.playback, options: [.mixWithOthers])
                try AVAudioSession.sharedInstance().setActive(true)
                try audioEngine.start()
                started = true
            } catch {
                started = false
            }
            Task { @MainActor in
                let sound = PocketSound.shared
                sound.ready = started
                // The home screen asks for the tune before audio is ready, so start it here.
                if started { sound.startTune() }
            }
        }
    }

    var muted: Bool {
        get { UserDefaults.standard.bool(forKey: "sound.muted") }
        set { UserDefaults.standard.set(newValue, forKey: "sound.muted") }
    }

    func tap() { tone(frequency: 620, seconds: 0.05) }
    func match() { tone(frequency: 880, seconds: 0.07) }
    func reward() {
        tone(frequency: 523, seconds: 0.08)
        tone(frequency: 784, seconds: 0.1)
    }
    func voice() { tone(frequency: 700, seconds: 0.04) }

    func speak(_ line: String) {
        guard !muted, !line.isEmpty else { return }
        let utterance = AVSpeechUtterance(string: line)
        utterance.pitchMultiplier = 1.7
        utterance.rate = AVSpeechUtteranceDefaultSpeechRate * 1.18
        utterance.volume = 1
        speaker.speak(utterance)
    }

    func startTune() {
        guard ready, !muted, !tuneOn, let format else { return }
        let seconds = 2.4
        let frames = AVAudioFrameCount(22_050 * seconds)
        guard let buffer = AVAudioPCMBuffer(pcmFormat: format, frameCapacity: frames) else { return }
        buffer.frameLength = frames
        let notes = [392.0, 494.0, 587.0, 494.0]
        let samples = buffer.floatChannelData?[0]
        for index in 0..<Int(frames) {
            let note = notes[min(notes.count - 1, index * notes.count / Int(frames))]
            let envelope = 0.5 + 0.5 * sin(Double(index) / Double(frames) * .pi)
            samples?[index] = Float(sin(2 * .pi * note * Double(index) / 22_050) * 0.04 * envelope)
        }
        tune.scheduleBuffer(buffer, at: nil, options: .loops)
        tune.play()
        tuneOn = true
    }

    func stopTune() {
        tune.stop()
        tuneOn = false
    }

    private func tone(frequency: Double, seconds: Double) {
        guard ready, !muted, let format else { return }
        let frames = AVAudioFrameCount(22_050 * seconds)
        guard let buffer = AVAudioPCMBuffer(pcmFormat: format, frameCapacity: frames) else { return }
        buffer.frameLength = frames
        let samples = buffer.floatChannelData?[0]
        for index in 0..<Int(frames) {
            let envelope = sin(Double(index) / Double(frames) * .pi)
            samples?[index] = Float(sin(2 * .pi * frequency * Double(index) / 22_050) * 0.18 * envelope)
        }
        player.scheduleBuffer(buffer, at: nil, options: .interrupts)
        if !player.isPlaying { player.play() }
    }
}

@MainActor
final class ShipLink: NSObject, ObservableObject {
    static let service = "pocketpet"
    @Published var remote = CGSize.zero
    @Published var status = "Practice"
    @Published var remoteName = ""
    @Published var remoteForm = ""
    private let me: MCPeerID
    private var session: MCSession?
    private var advertiser: MCNearbyServiceAdvertiser?
    private var browser: MCNearbyServiceBrowser?

    override init() {
        me = MCPeerID(displayName: UIDevice.current.name)
        super.init()
    }

    func host() {
        stop()
        let session = MCSession(peer: me, securityIdentity: nil, encryptionPreference: .required)
        session.delegate = self
        self.session = session
        let advertiser = MCNearbyServiceAdvertiser(peer: me, discoveryInfo: nil, serviceType: Self.service)
        advertiser.delegate = self
        advertiser.startAdvertisingPeer()
        self.advertiser = advertiser
        status = "Hosting"
    }

    func join() {
        stop()
        let session = MCSession(peer: me, securityIdentity: nil, encryptionPreference: .required)
        session.delegate = self
        self.session = session
        let browser = MCNearbyServiceBrowser(peer: me, serviceType: Self.service)
        browser.delegate = self
        browser.startBrowsingForPeers()
        self.browser = browser
        status = "Looking"
    }

    func stop() {
        advertiser?.stopAdvertisingPeer()
        browser?.stopBrowsingForPeers()
        advertiser = nil
        browser = nil
        session?.disconnect()
        session = nil
        remote = .zero
        status = "Practice"
    }

    func greet(_ card: String) {
        guard let session, !session.connectedPeers.isEmpty else { return }
        let data = Data("card|\(card)".utf8)
        try? session.send(data, toPeers: session.connectedPeers, with: .reliable)
    }

    func send(x: Double, y: Double) {
        guard let session, !session.connectedPeers.isEmpty else { return }
        let data = Data("\(x),\(y)".utf8)
        try? session.send(data, toPeers: session.connectedPeers, with: .unreliable)
    }
}

extension ShipLink: MCSessionDelegate {
    nonisolated func session(_ session: MCSession, peer peerID: MCPeerID, didChange state: MCSessionState) {
        let connected = state == .connected
        Task { @MainActor in
            self.status = connected ? "Together" : "Waiting"
        }
    }

    nonisolated func session(_ session: MCSession, didReceive data: Data, fromPeer peerID: MCPeerID) {
        let text = String(decoding: data, as: UTF8.self)
        if text.hasPrefix("card|"), let parsed = PetCard.parse(String(text.dropFirst(5))) {
            Task { @MainActor in
                self.remoteName = parsed.name
                self.remoteForm = parsed.form
            }
            return
        }
        let parts = text.split(separator: ",")
        guard parts.count == 2, let x = Double(parts[0]), let y = Double(parts[1]) else { return }
        Task { @MainActor in
            self.remote = CGSize(width: x, height: y)
        }
    }

    nonisolated func session(_ session: MCSession, didReceive stream: InputStream, withName streamName: String, fromPeer peerID: MCPeerID) {}

    nonisolated func session(_ session: MCSession, didStartReceivingResourceWithName resourceName: String, fromPeer peerID: MCPeerID, with progress: Progress) {}

    nonisolated func session(_ session: MCSession, didFinishReceivingResourceWithName resourceName: String, fromPeer peerID: MCPeerID, at localURL: URL?, withError error: Error?) {}
}

extension ShipLink: MCNearbyServiceAdvertiserDelegate {
    nonisolated func advertiser(_ advertiser: MCNearbyServiceAdvertiser, didReceiveInvitationFromPeer peerID: MCPeerID, withContext context: Data?, invitationHandler: @escaping (Bool, MCSession?) -> Void) {
        Task { @MainActor in
            invitationHandler(true, self.session)
        }
    }

    nonisolated func advertiser(_ advertiser: MCNearbyServiceAdvertiser, didNotStartAdvertisingPeer error: Error) {
        Task { @MainActor in self.status = "Couldn't host" }
    }
}

extension ShipLink: MCNearbyServiceBrowserDelegate {
    nonisolated func browser(_ browser: MCNearbyServiceBrowser, foundPeer peerID: MCPeerID, withDiscoveryInfo info: [String: String]?) {
        Task { @MainActor in
            guard let session = self.session else { return }
            browser.invitePeer(peerID, to: session, withContext: nil, timeout: 12)
            self.status = "Inviting"
        }
    }

    nonisolated func browser(_ browser: MCNearbyServiceBrowser, lostPeer peerID: MCPeerID) {}

    nonisolated func browser(_ browser: MCNearbyServiceBrowser, didNotStartBrowsingForPeers error: Error) {
        Task { @MainActor in self.status = "Couldn't look" }
    }
}
