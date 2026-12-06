import PetCore
import SceneKit
import SwiftUI
import UIKit

/// Third-person bedroom. The pet walks on the floor; the camera follows from behind.
struct BedroomView: View {
    @EnvironmentObject private var session: PetSession
    var onExit: () -> Void
    var onVisit: () -> Void
    var visitor: String

    @StateObject private var world = BedroomWorld()
    @State private var hint = !UserDefaults.standard.bool(forKey: "hint.room3d") && !ProcessInfo.processInfo.arguments.contains("-roomShot") && !ProcessInfo.processInfo.arguments.contains("-roomWalk")
    @State private var lookDrag = CGSize.zero
    @State private var closet = false

    var body: some View {
        ZStack {
                BedroomCanvas(world: world) { kind in
                    greet(kind)
                }
                    .ignoresSafeArea()
                HStack(spacing: 0) {
                    Color.clear
                        .allowsHitTesting(false)
                    Color.clear
                        .contentShape(Rectangle())
                        .gesture(lookGesture())
                }
                VStack {
                    HStack {
                        CuteRoomButton(title: "Exit", system: "door.left.hand.open", action: onExit)
                        Spacer()
                        CuteRoomButton(title: "Visit", system: "person.crop.circle", action: onVisit)
                    }
                    Spacer()
                    HStack(alignment: .bottom) {
                        joystick
                        Spacer()
                        if !world.actionTitle.isEmpty {
                            CuteRoomButton(title: world.actionTitle, system: world.actionIcon, action: perform)
                        }
                    }
                }
                .padding(16)
                .safeAreaPadding(.top, 6)
                .safeAreaPadding(.bottom, 6)
                if closet {
                    hangerBar
                }
                if !world.hello.isEmpty || !session.speech.isEmpty {
                    Text(world.hello.isEmpty ? session.speech : world.hello)
                        .font(.system(.title3, design: .rounded).weight(.bold))
                        .foregroundStyle(PocketTheme.ink)
                        .padding(.horizontal, 16)
                        .padding(.vertical, 10)
                        .background(Capsule().fill(Color.white.opacity(0.92)))
                        .padding(.top, 88)
                        .frame(maxHeight: .infinity, alignment: .top)
                        .allowsHitTesting(false)
                }
                if hint {
                    RoomHintCard {
                        UserDefaults.standard.set(true, forKey: "hint.room3d")
                        hint = false
                    }
                }
            }
        .onAppear(perform: boot)
        .onReceive(Timer.publish(every: 1.0 / 60.0, on: .main, in: .common).autoconnect()) { _ in
            world.tick(dt: 1.0 / 60.0, closet: closet)
        }
        .background(Color(red: 0.16, green: 0.12, blue: 0.28))
        .persistentSystemOverlays(.hidden)
    }

    private var joystick: some View {
        ZStack {
            Circle()
                .fill(.ultraThinMaterial)
                .frame(width: 108, height: 108)
                .overlay(Circle().stroke(Color.white.opacity(0.7), lineWidth: 2))
            Circle()
                .fill(
                    LinearGradient(
                        colors: [Color.white, Color(red: 0.86, green: 0.78, blue: 1)],
                        startPoint: .top,
                        endPoint: .bottom
                    )
                )
                .frame(width: 48, height: 48)
                .shadow(color: .black.opacity(0.18), radius: 6, y: 3)
                .offset(x: world.knob.width, y: world.knob.height)
        }
        .frame(width: 140, height: 140)
        .contentShape(Rectangle())
        .gesture(
            DragGesture(minimumDistance: 0)
                .onChanged { value in
                    let limited = CGSize(
                        width: min(36, max(-36, value.translation.width)),
                        height: min(36, max(-36, value.translation.height))
                    )
                    world.stickX = Double(limited.width / 36)
                    world.stickY = Double(-limited.height / 36)
                    world.knob = limited
                }
                .onEnded { _ in
                    world.stickX = 0
                    world.stickY = 0
                    world.knob = .zero
                }
        )
        .accessibilityLabel("Move")
    }

    private var hangerBar: some View {
        VStack {
            Spacer()
            ScrollView(.horizontal, showsIndicators: false) {
                HStack(spacing: 10) {
                    ForEach(pegs) { peg in
                        Button {
                            wear(peg)
                        } label: {
                            VStack(spacing: 4) {
                                HangerMark()
                                    .stroke(Color(red: 0.35, green: 0.22, blue: 0.5), lineWidth: 3)
                                    .frame(width: 36, height: 28)
                                Text(peg.worn ? "On" : peg.title)
                                    .font(.system(.caption2, design: .rounded).weight(.bold))
                                    .lineLimit(1)
                            }
                            .foregroundStyle(Color(red: 0.28, green: 0.16, blue: 0.4))
                            .padding(8)
                            .frame(width: 84)
                            .background(
                                RoundedRectangle(cornerRadius: 16, style: .continuous)
                                    .fill(peg.worn ? Color(red: 0.75, green: 0.95, blue: 0.8) : Color.white.opacity(0.92))
                                    .shadow(color: .black.opacity(0.12), radius: 5, y: 3)
                            )
                        }
                        .buttonStyle(CosmicPressStyle())
                    }
                }
                .padding(.horizontal, 16)
                .padding(.vertical, 10)
            }
            .background(.ultraThinMaterial, in: RoundedRectangle(cornerRadius: 22, style: .continuous))
            .padding(.horizontal, 12)
            .padding(.bottom, 150)
        }
    }

    private var pegs: [ClosetPeg] {
        guard let record = session.record else { return [] }
        return RoomCloset.pegs(
            wardrobe: record.progress.wardrobe,
            outfitID: record.progress.outfitID,
            ownedIDs: record.progress.ownedIDs
        )
    }

    private func greet(_ kind: String) {
        let name = session.record?.pet.name ?? "friend"
        world.notice(kind, name: name)
        PocketSound.shared.speak(world.hello)
        switch kind {
        case "giggle":
            session.react(to: .tickle)
        case "purr":
            session.react(to: .pet)
        default:
            session.react(to: .poke)
        }
        world.nudge()
    }

    private func lookGesture() -> some Gesture {
        DragGesture(minimumDistance: 0)
            .onChanged { value in
                guard !closet else { return }
                let dx = value.translation.width - lookDrag.width
                let dy = value.translation.height - lookDrag.height
                lookDrag = value.translation
                let next = world.orbit - Double(dx) * 0.003
                world.orbit = min(0.44, max(-0.44, next))
                _ = dy
            }
            .onEnded { _ in lookDrag = .zero }
    }

    private func boot() {
        guard let pet = session.record?.pet else { return }
        let guest = PetCard.parse(visitor)
        world.boot(
            room: session.currentRoom(),
            stage: pet.stage,
            form: pet.displayForm,
            outfit: session.record?.progress.outfitID,
            guestName: guest?.name ?? "",
            guestForm: guest?.form ?? ""
        )
        world.onSave = { room, reward in
            session.saveRoom(room, reward: reward)
            if reward > 0 {
                PocketSound.shared.reward()
                UIImpactFeedbackGenerator(style: .medium).impactOccurred()
            }
        }
    }

    private func perform() {
        let floor = RoomSpace.floor(from: world.room.pet)
        if closet {
            closet = false
            world.closetOpen = false
            PocketSound.shared.tap()
            return
        }
        if RoomSpace.carried(in: world.room) != nil {
            guard let result = RoomSpace.putDown(in: world.room, at: floor) else { return }
            world.room = result.0
            world.refreshItems()
            world.onSave?(result.0, result.reward)
            if result.reward == 0 { PocketSound.shared.tap() }
            return
        }
        if let item = RoomSpace.nearestLoose(in: world.room, at: floor), let next = RoomSpace.pickUp(item.id, in: world.room) {
            world.room = next
            world.refreshItems()
            world.onSave?(next, 0)
            PocketSound.shared.tap()
            UIImpactFeedbackGenerator(style: .soft).impactOccurred()
            return
        }
        if RoomSpace.nearCloset(floor) {
            closet = true
            world.closetOpen = true
            PocketSound.shared.tap()
            UIImpactFeedbackGenerator(style: .light).impactOccurred()
        }
    }

    private func wear(_ peg: ClosetPeg) {
        guard let record = session.record else { return }
        let pet = record.pet
        let owned = record.progress.ownedIDs
        let wear: ClosetWear?
        if peg.worn {
            wear = RoomCloset.returnToPeg(
                id: peg.id,
                at: peg.spot,
                wardrobe: record.progress.wardrobe,
                outfitID: record.progress.outfitID,
                ownedIDs: owned,
                stage: pet.stage,
                form: pet.displayForm
            )
        } else {
            wear = RoomCloset.dropOnPet(
                id: peg.id,
                at: RoomCloset.petSpot,
                wardrobe: record.progress.wardrobe,
                outfitID: record.progress.outfitID,
                ownedIDs: owned,
                stage: pet.stage,
                form: pet.displayForm
            )
        }
        guard let wear else { return }
        session.applyCloset(wear)
        world.dress(outfit: wear.outfitID, form: pet.displayForm, stage: pet.stage)
        PocketSound.shared.tap()
        UIImpactFeedbackGenerator(style: .light).impactOccurred()
    }
}

struct CuteRoomButton: View {
    var title: String
    var system: String
    var action: () -> Void

    var body: some View {
        Button(action: action) {
            HStack(spacing: 8) {
                Image(systemName: system)
                Text(title)
            }
            .font(.system(.headline, design: .rounded).weight(.bold))
            .foregroundStyle(PocketTheme.ink)
            .padding(.horizontal, 16)
            .padding(.vertical, 12)
            .background(
                Capsule()
                    .fill(
                        LinearGradient(
                            colors: [Color.white, Color(red: 1, green: 0.86, blue: 0.94)],
                            startPoint: .top,
                            endPoint: .bottom
                        )
                    )
                    .shadow(color: Color(red: 0.35, green: 0.2, blue: 0.5).opacity(0.28), radius: 8, y: 4)
            )
        }
        .buttonStyle(CosmicPressStyle())
    }
}

struct HangerMark: Shape {
    func path(in rect: CGRect) -> Path {
        var path = Path()
        path.move(to: CGPoint(x: rect.midX, y: rect.minY))
        path.addLine(to: CGPoint(x: rect.midX, y: rect.minY + 8))
        path.addQuadCurve(
            to: CGPoint(x: rect.minX + 4, y: rect.maxY),
            control: CGPoint(x: rect.minX, y: rect.midY)
        )
        path.move(to: CGPoint(x: rect.midX, y: rect.minY + 8))
        path.addQuadCurve(
            to: CGPoint(x: rect.maxX - 4, y: rect.maxY),
            control: CGPoint(x: rect.maxX, y: rect.midY)
        )
        return path
    }
}

struct RoomHintCard: View {
    var onDone: () -> Void

    var body: some View {
        ZStack {
            Color.black.opacity(0.28).ignoresSafeArea()
            VStack(spacing: 10) {
                Text("Your bedroom")
                    .font(.system(.title2, design: .rounded).weight(.bold))
                Text("Left stick walks. Right side looks around.")
                Text("Pick up a toy, carry it to the bin, and drop it in.")
                Text("Walk to the closet and open the doors to get dressed.")
                CuteRoomButton(title: "Let's go", system: "sparkles", action: onDone)
            }
            .font(.system(.body, design: .rounded))
            .multilineTextAlignment(.center)
            .foregroundStyle(PocketTheme.ink)
            .padding(22)
            .background(.ultraThinMaterial, in: RoundedRectangle(cornerRadius: 28, style: .continuous))
            .padding(28)
        }
    }
}

enum HomeFrame {
    static var current: String {
        let args = ProcessInfo.processInfo.arguments
        guard let index = args.firstIndex(of: "-homeFrame"), args.indices.contains(index + 1), !args[index + 1].hasPrefix("-") else { return "" }
        return args[index + 1]
    }
}

struct BedroomCanvas: UIViewRepresentable {
    var world: BedroomWorld
    var onPet: ((String) -> Void)? = nil

    func makeUIView(context: Context) -> RoomTouchView {
        let view = RoomTouchView()
        view.scene = world.scene
        view.pointOfView = world.camera
        view.rendersContinuously = true
        view.antialiasingMode = .multisampling4X
        view.preferredFramesPerSecond = 60
        view.backgroundColor = UIColor(red: 0.20, green: 0.13, blue: 0.40, alpha: 1)
        view.autoenablesDefaultLighting = false
        view.world = world
        view.onPet = onPet
        return view
    }

    func updateUIView(_ uiView: RoomTouchView, context: Context) {
        uiView.world = world
        uiView.onPet = onPet
        if uiView.scene !== world.scene {
            uiView.scene = world.scene
            uiView.pointOfView = world.camera
        }
    }
}

final class RoomTouchView: SCNView {
    var world: BedroomWorld?
    var onPet: ((String) -> Void)?
    private var taps = 0
    private var dragged = false
    private var spokeDrag = false
    private var start = CGPoint.zero

    override func touchesBegan(_ touches: Set<UITouch>, with event: UIEvent?) {
        dragged = false
        spokeDrag = false
        guard let touch = touches.first, hitPet(touch) else { return }
        start = touch.location(in: self)
        taps += 1
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.28) { [weak self] in
            guard let self, self.taps > 0, self.dragged == false else { return }
            let kind = self.taps >= 2 ? "giggle" : "hi"
            self.taps = 0
            self.onPet?(kind)
        }
    }

    override func touchesMoved(_ touches: Set<UITouch>, with event: UIEvent?) {
        guard let touch = touches.first else { return }
        let now = touch.location(in: self)
        if hypot(now.x - start.x, now.y - start.y) > 28 { dragged = true }
        if dragged, spokeDrag == false, hitPet(touch) {
            spokeDrag = true
            taps = 0
            onPet?("purr")
        }
    }

    private func hitPet(_ touch: UITouch) -> Bool {
        let hits = hitTest(touch.location(in: self), options: nil)
        return hits.contains { node in
            var current: SCNNode? = node.node
            while let step = current {
                if step.name == "petRoot" || step.name == "body" { return true }
                current = step.parent
            }
            return false
        }
    }
}

final class BedroomWorld: ObservableObject {
    let scene = SCNScene()
    let camera = SCNNode()
    var room = PlayRoom.starter()
    @Published var actionTitle = ""
    @Published var actionIcon = "hand.tap"
    @Published var knob = CGSize.zero
    var stickX = 0.0
    var stickY = 0.0
    var yaw = 0.0
    var pitch = 0.42
    /// Extra yaw for the diorama camera, clamped to about ±25 degrees.
    var orbit = 0.0
    var autonomous = false
    @Published var hello = ""
    private var helloUntil = 0.0
    private var wanderTarget: FloorPoint?
    private var wanderSpeed = 0.0
    private var glide = 0.0
    private var nextBeat = 0.0
    private var pose = "walk"
    private var puffWait = 0.0
    @Published var wing = "bedroom"
    /// Yaw that points the eyes (local +Z) at the diorama camera.
    private var towardLens: Double { 0.65 + orbit }
    private var roomWing: RoomWing { wing == "kitchen" ? .kitchen : .bedroom }
    var closetOpen = false
    var onSave: ((PlayRoom, Int) -> Void)?
    private var touchUntil = 0.0

    func nudge() {
        touchUntil = CACurrentMediaTime() + 0.45
    }

    private let pet = SCNNode()
    private let carry = SCNNode()
    private var doors: [SCNNode] = []
    private var booted = false
    private var saveWait = 0.0
    private var moved = false
    private var cam = SCNVector3(0, 1.6, 2.4)
    private var outfitID: String?
    private var form: AdultForm?
    private var stage: LifeStage = .baby

    func boot(room: PlayRoom, stage: LifeStage, form: AdultForm?, outfit: String?, guestName: String, guestForm: String) {
        guard !booted else { return }
        booted = true
        var room = room
        var floor = RoomSpace.floor(from: room.pet)
        if RoomSpace.blocked(floor, wing: roomWing) {
            floor = FloorPoint(x: 0.35, z: 0.45)
            room.pet = RoomSpace.spot(from: floor)
        }
        self.room = room
        self.yaw = room.yaw
        self.stage = stage
        self.form = form
        self.outfitID = outfit
        buildRoom()
        buildPet()
        if !guestName.isEmpty {
            addGuest(name: guestName, form: guestForm)
        }
        refreshItems()
        placePet(at: floor, yaw: yaw, moving: false, time: 0)
        followCamera(pet: floor, dt: 1)
    }

    func tick(dt: Double, closet: Bool) {
        guard booted else { return }
        closetOpen = closet
        let time = CACurrentMediaTime()
        var floor = RoomSpace.floor(from: room.pet)
        if closet {
            setDoors(open: true)
            setAction("Close", "xmark.circle")
        } else {
            setDoors(open: false)
        }
        let frame = HomeFrame.current
        if !frame.isEmpty {
            holdFrame(frame, time: time, dt: dt)
            return
        }
        let walkingShot = ProcessInfo.processInfo.arguments.contains("-roomWalk")
        let showing = ProcessInfo.processInfo.arguments.contains("-roomShot") || walkingShot
        var moving = false
        if time < helloUntil {
            yaw = towardLens
            moving = false
            pose = "wave"
        } else if autonomous {
            let wandered = wander(from: floor, time: time, dt: dt)
            floor = wandered.0
            yaw = wandered.yaw
            moving = wandered.moving
            room.pet = RoomSpace.spot(from: floor)
            room.yaw = yaw
        } else if !walkingShot {
            let mag = min(1, hypot(stickX, stickY))
            glide += (mag - glide) * min(1, dt * 5)
            let scale = mag > 0.05 ? glide / mag : 0
            let walked = RoomSpace.walk(from: floor, yaw: yaw, stickX: stickX * scale, stickY: stickY * scale, dt: dt, wing: roomWing)
            floor = walked.0
            yaw = walked.yaw
            moving = walked.moving
            room.pet = RoomSpace.spot(from: floor)
            room.yaw = yaw
            if floor.x > 1.72, abs(floor.z) < 0.5, wing == "bedroom" {
                showKitchen()
            } else if floor.x < -1.72, abs(floor.z) < 0.5, wing == "kitchen" {
                showBedroom()
            }
        } else {
            floor = FloorPoint(x: -0.35, z: -1.35)
            moving = true
        }
        if showing { yaw = towardLens }
        if moving { puff(at: floor, time: time, hop: pose == "hop") }
        placePet(at: floor, yaw: yaw, moving: moving || walkingShot, time: time)
        followCamera(pet: floor, dt: dt)
        if moving {
            moved = true
            saveWait += dt
            if saveWait > 0.7 {
                saveWait = 0
                moved = false
                onSave?(room, 0)
            }
        }
        refreshPrompt(at: floor)
    }

    func notice(_ kind: String, name: String) {
        let line: String
        switch kind {
        case "giggle":
            line = "hehe!"
        case "purr":
            line = Bool.random() ? "mmm" : "that tickles!"
        default:
            let choices = ["Hi!", "Hey you!", "Hiii!", name]
            line = choices.randomElement() ?? "Hi!"
        }
        hello = line
        helloUntil = CACurrentMediaTime() + 2.8
        pose = "wave"
        wanderSpeed = 0
    }

    func showBedroom() {
        wing = "bedroom"
        clearHouse()
        buildRoom()
    }

    func showKitchen() {
        wing = "kitchen"
        clearHouse()
        buildKitchen()
        let door = FloorPoint(x: -1.2, z: 0)
        if RoomSpace.blocked(door, wing: roomWing) == false {
            room.pet = RoomSpace.spot(from: door)
        }
    }

    private func holdFrame(_ frame: String, time: Double, dt: Double) {
        var floor = FloorPoint(x: 0.2, z: 0.2)
        var moving = false
        pose = "look"
        hello = ""
        switch frame {
        case "wander2":
            floor = FloorPoint(x: 0.75, z: -0.85)
            moving = true
            pose = "hop"
        case "hi":
            floor = FloorPoint(x: 0.05, z: -0.35)
            hello = "Hi!"
            pose = "wave"
        case "kitchen":
            if wing != "kitchen" { showKitchen() }
            floor = FloorPoint(x: 0.05, z: -0.25)
            pose = "look"
        case "floor":
            floor = FloorPoint(x: -1.15, z: -1.45)
            pose = "sit"
        default:
            floor = FloorPoint(x: -0.45, z: -0.5)
            pose = "look"
        }
        yaw = towardLens
        placePet(at: floor, yaw: yaw, moving: moving, time: time)
        followCamera(pet: floor, dt: max(dt, 1))
    }

    private func wander(from floor: FloorPoint, time: Double, dt: Double) -> (FloorPoint, yaw: Double, moving: Bool) {
        if time < nextBeat, pose != "walk", pose != "hop", pose != "skip" {
            var facing = yaw
            if pose == "look" || pose == "sit" || pose == "stretch" { facing = towardLens }
            return (floor, facing, false)
        }
        if wanderTarget == nil || floor.distance(to: wanderTarget!) < 0.12 {
            if Double.random(in: 0...1) < 0.45 {
                pose = ["look", "sit", "stretch", "dance"].randomElement() ?? "look"
                nextBeat = time + Double.random(in: 1.1...2.2)
                wanderTarget = nil
                wanderSpeed = 0
                let resting = pose == "look" || pose == "sit" || pose == "stretch"
                return (floor, resting ? towardLens : yaw, false)
            }
            pose = ["walk", "walk", "skip", "hop"].randomElement() ?? "walk"
            for _ in 0..<16 {
                let guess = FloorPoint(x: Double.random(in: -1.5...1.5), z: Double.random(in: -1.5...1.5))
                if !RoomSpace.blocked(guess, wing: roomWing) {
                    wanderTarget = guess
                    break
                }
            }
        }
        guard let target = wanderTarget else { return (floor, yaw, false) }
        let dx = target.x - floor.x
        let dz = target.z - floor.z
        let dist = max(0.001, hypot(dx, dz))
        let cap = pose == "skip" ? 1.7 : 1.15
        let desired = min(cap, dist * 2.4)
        wanderSpeed += (desired - wanderSpeed) * min(1, dt * 3.5)
        let step = wanderSpeed * dt
        let moved = RoomSpace.slide(floor, dx: dx / dist * step, dz: dz / dist * step, wing: roomWing)
        let facing = atan2(dx, -dz)
        let turned = turnYaw(yaw, toward: facing, dt: dt)
        return (moved, turned, wanderSpeed > 0.08)
    }

    private func turnYaw(_ yaw: Double, toward target: Double, dt: Double) -> Double {
        var gap = target - yaw
        while gap > .pi { gap -= .pi * 2 }
        while gap < -.pi { gap += .pi * 2 }
        let step = min(abs(gap), 6 * dt)
        return yaw + (gap >= 0 ? step : -step)
    }

    private func puff(at floor: FloorPoint, time: Double, hop: Bool) {
        guard time > puffWait else { return }
        puffWait = time + (hop ? 0.12 : 0.22)
        let puff = sphere(hop ? 0.09 : 0.06, color(0.96, 0.93, 0.88))
        puff.position = SCNVector3(Float(floor.x) + Float.random(in: -0.08...0.08), 0.04, Float(floor.z))
        puff.opacity = 0.75
        scene.rootNode.addChildNode(puff)
        puff.runAction(.sequence([
            .group([
                .moveBy(x: 0, y: 0.18, z: 0, duration: 0.32),
                .fadeOut(duration: 0.32),
                .scale(to: 1.7, duration: 0.32)
            ]),
            .removeFromParentNode()
        ]))
    }

    func refreshItems() {
        scene.rootNode.childNode(withName: "items", recursively: false)?.removeFromParentNode()
        let pile = SCNNode()
        pile.name = "items"
        for thing in room.things where !thing.tucked && !thing.carried {
            let node = toyNode(thing)
            let spot = RoomSpace.floor(from: thing.spot)
            node.position = SCNVector3(Float(spot.x), 0.16, Float(spot.z))
            pile.addChildNode(node)
        }
        scene.rootNode.addChildNode(pile)
        carry.childNodes.forEach { $0.removeFromParentNode() }
        if let held = RoomSpace.carried(in: room) {
            let node = toyNode(held)
            node.position = SCNVector3(0, 0.15, 0)
            carry.addChildNode(node)
        }
    }

    func dress(outfit: String?, form: AdultForm?, stage: LifeStage) {
        outfitID = outfit
        self.form = form
        self.stage = stage
        pet.childNode(withName: "outfit", recursively: false)?.removeFromParentNode()
        let worn = outfitNode(outfit)
        worn.name = "outfit"
        pet.addChildNode(worn)
    }

    private func refreshPrompt(at floor: FloorPoint) {
        let title: String
        let icon: String
        if RoomSpace.carried(in: room) != nil {
            if floor.distance(to: RoomSpace.bin) <= RoomSpace.reach
                || floor.distance(to: RoomSpace.shelf) <= RoomSpace.reach
                || floor.distance(to: RoomSpace.bed) <= RoomSpace.reach {
                title = "Drop"
                icon = "arrow.down.circle"
            } else {
                title = ""
                icon = "hand.tap"
            }
        } else if RoomSpace.nearestLoose(in: room, at: floor) != nil {
            title = "Pick up"
            icon = "hand.raised"
        } else if RoomSpace.nearCloset(floor) {
            title = "Open"
            icon = "door.left.hand.open"
        } else {
            title = ""
            icon = "hand.tap"
        }
        if title != actionTitle {
            actionTitle = title
            actionIcon = icon
        }
    }

    private func setAction(_ title: String, _ icon: String) {
        if actionTitle != title {
            actionTitle = title
            actionIcon = icon
        }
    }

    private func placePet(at floor: FloorPoint, yaw: Double, moving: Bool, time: Double) {
        pet.position = SCNVector3(Float(floor.x), 0, Float(floor.z))
        pet.eulerAngles.y = Float(yaw)
        let touched = time < touchUntil
        let swing = moving ? Float(sin(time * 10)) : (touched ? Float(sin(time * 18)) : Float(sin(time * 2) * 0.2))
        let hop = pose == "hop" ? abs(sin(time * 8)) * 0.16 : 0
        let bob = moving ? abs(sin(time * 10)) * 0.06 : sin(time * 2) * 0.012
        let squash: Float = pose == "sit" ? 0.78 : (touched ? 0.82 : (moving ? Float(1 - sin(time * 10) * 0.06) : Float(1 + sin(time * 2) * 0.02)))
        if let body = pet.childNode(withName: "body", recursively: false) {
            body.position.y = (pose == "sit" ? 0.36 : 0.50) + Float(bob) + Float(hop)
            body.scale = SCNVector3(touched ? 1.12 : 1, squash, touched ? 1.12 : 1)
            body.eulerAngles.z = pose == "dance" ? Float(sin(time * 8) * 0.25) : (moving ? Float(sin(time * 10) * 0.08) : (touched ? swing * 0.2 : 0))
        }
        let arm = pose == "wave" ? Float(-1.15) : -swing
        pet.childNode(withName: "footL", recursively: false)?.eulerAngles.x = swing * 0.9
        pet.childNode(withName: "footR", recursively: false)?.eulerAngles.x = -swing * 0.9
        pet.childNode(withName: "handL", recursively: false)?.eulerAngles.x = arm
        if let hand = pet.childNode(withName: "handR", recursively: false) {
            hand.eulerAngles.x = pose == "wave" ? Float(-0.4) : swing
            hand.position = pose == "wave" ? SCNVector3(0.34, 1.05, 0.42) : SCNVector3(0.38, 0.42, 0.12)
        }
        if let antenna = pet.childNode(withName: "antenna", recursively: true) {
            antenna.eulerAngles.z = swing * 0.25
        }
    }

    private func followCamera(pet floor: FloorPoint, dt: Double) {
        let focus = SCNVector3(
            min(0.7, max(-0.7, Float(floor.x) * 0.25)),
            0.4,
            min(0.7, max(-0.7, Float(floor.z) * 0.25))
        )
        let pitch = Float(53 * Double.pi / 180)
        let dist: Float = 10.6
        let flat = dist * cos(pitch)
        let spin = Float(0.65 + orbit)
        let desired = SCNVector3(
            focus.x + sin(spin) * flat,
            dist * sin(pitch),
            focus.z + cos(spin) * flat
        )
        let t: Float = min(1, Float(dt) * 2.4)
        cam = SCNVector3(cam.x + (desired.x - cam.x) * t, cam.y + (desired.y - cam.y) * t, cam.z + (desired.z - cam.z) * t)
        camera.position = cam
        camera.look(at: focus, up: SCNVector3(0, 1, 0), localFront: SCNVector3(0, 0, -1))
    }

    private func setDoors(open: Bool) {
        let angle: Float = open ? 1.15 : 0
        for (index, door) in doors.enumerated() {
            let target = index == 0 ? angle : -angle
            door.eulerAngles.y += (target - door.eulerAngles.y) * 0.12
        }
    }

    private func buildRoom() {
        scene.background.contents = skyImage()
        let floor = box(6.4, 0.12, 6.4, 0.01, color(0.76, 0.58, 0.38))
        floor.position = SCNVector3(0, -0.06, 0)
        if let material = floor.geometry?.firstMaterial {
            material.lightingModel = .lambert
            material.diffuse.contents = woodImage()
            material.diffuse.wrapS = .repeat
            material.diffuse.wrapT = .repeat
            material.diffuse.contentsTransform = SCNMatrix4MakeScale(8, 8, 1)
        }
        scene.rootNode.addChildNode(floor)
        addWalls()
        if let rug = furniture("rugRectangle") {
            rug.position = SCNVector3(0.15, 0.01, 0.35)
            rug.scale = SCNVector3(1.6, 1, 1.6)
            scene.rootNode.addChildNode(rug)
        }
        seat(makeBed(), shadow: 0.85)
        seat(makeCloset(), shadow: 0.7)
        seat(makeShelf(), shadow: 0.55)
        if let desk = furniture("desk") {
            desk.position = SCNVector3(-2.15, 0, 1.2)
            desk.eulerAngles.y = .pi / 2
            desk.scale = SCNVector3(1.15, 1.15, 1.15)
            dressDesk(desk)
            seat(desk, shadow: 0.7)
        }
        if let chair = furniture("chair") {
            chair.position = SCNVector3(-1.4, 0, 1.2)
            chair.eulerAngles.y = .pi / 2
            chair.scale = SCNVector3(1.15, 1.15, 1.15)
            seat(chair, shadow: 0.4)
        }
        if let lamp = furniture("lampRoundFloor") {
            lamp.position = SCNVector3(-2.25, 0, -1.45)
            lamp.scale = SCNVector3(1.15, 1.15, 1.15)
            seat(lamp, shadow: 0.28)
        }
        if let plant = furniture("plantSmall1") {
            plant.position = SCNVector3(-1.85, 0, 0.35)
            plant.scale = SCNVector3(4.2, 4.2, 4.2)
            seat(plant, shadow: 0.28)
        }
        if let plant = furniture("plantSmall2") {
            plant.position = SCNVector3(1.25, 0, 0.55)
            plant.scale = SCNVector3(4.0, 4.0, 4.0)
            seat(plant, shadow: 0.28)
        }
        seat(makeBin(), shadow: 0.28)
        scene.rootNode.addChildNode(makeWindow())
        dressBedroom()
        addLights(glowAt: SCNVector3(-0.2, 1.5, -2.4))
        let lens = SCNCamera()
        lens.fieldOfView = 46
        lens.zNear = 0.08
        lens.zFar = 80
        lens.wantsHDR = true
        lens.wantsExposureAdaptation = false
        lens.exposureOffset = 0.35
        lens.bloomIntensity = 0.08
        lens.bloomThreshold = 1.15
        lens.bloomBlurRadius = 4
        camera.camera = lens
        if camera.parent == nil {
            scene.rootNode.addChildNode(camera)
        }
        tagHouse()
    }

    private func tagHouse() {
        for child in scene.rootNode.childNodes where child !== camera && child !== pet {
            if child.name != "items" { child.name = "house" }
        }
    }

    private func clearHouse() {
        scene.rootNode.childNodes.filter { $0.name == "house" }.forEach { $0.removeFromParentNode() }
    }

    private func buildKitchen() {
        scene.background.contents = skyImage()
        let floor = box(6.4, 0.12, 6.4, 0.01, color(0.93, 0.74, 0.46))
        floor.position = SCNVector3(0, -0.06, 0)
        if let material = floor.geometry?.firstMaterial {
            material.lightingModel = .lambert
            material.diffuse.contents = woodImage()
            material.diffuse.wrapS = .repeat
            material.diffuse.wrapT = .repeat
            material.diffuse.contentsTransform = SCNMatrix4MakeScale(8, 8, 1)
        }
        scene.rootNode.addChildNode(floor)
        addWalls()
        dressKitchen()
        scene.rootNode.addChildNode(makeDoor(side: -2.85))
        addLights(glowAt: SCNVector3(-1.55, 1.45, -2.55))
        tagHouse()
    }

    private struct PropFit {
        var w: Float
        var d: Float
    }

    @discardableResult
    private func placeProp(
        _ name: String,
        at spot: SCNVector3,
        yaw: Float = 0,
        scale: Float = 1,
        fit: PropFit,
        tint: UIColor? = nil,
        shadow: CGFloat = 0
    ) -> SCNNode? {
        guard let model = furniture(name) else { return nil }
        if let tint {
            model.enumerateChildNodes { node, _ in
                node.geometry?.materials.forEach { material in
                    material.diffuse.contents = tint
                    material.lightingModel = .lambert
                }
            }
        }
        model.scale = SCNVector3(scale, scale, scale)
        model.position = SCNVector3(-fit.w * scale * 0.5, 0, -fit.d * scale * 0.5)
        let holder = SCNNode()
        holder.position = spot
        holder.eulerAngles.y = yaw
        holder.addChildNode(model)
        if shadow > 0 { holder.addChildNode(contactShadow(shadow)) }
        scene.rootNode.addChildNode(holder)
        return holder
    }

    private func dressDesk(_ desk: SCNNode) {
        let top: Float = 0.38
        if let lamp = furniture("lampRoundTable") {
            lamp.position = SCNVector3(0.12, top, 0.06)
            desk.addChildNode(lamp)
        }
        if let laptop = furniture("laptop") {
            laptop.scale = SCNVector3(0.32, 0.32, 0.32)
            laptop.position = SCNVector3(0.32, top, 0.04)
            desk.addChildNode(laptop)
        }
        if let plant = furniture("plantSmall3") {
            plant.scale = SCNVector3(0.7, 0.7, 0.7)
            plant.position = SCNVector3(0.52, top, 0.18)
            desk.addChildNode(plant)
        }
        let cup = cylinder(0.035, 0.08, color(0.95, 0.55, 0.5))
        cup.position = SCNVector3(0.16, top + 0.04, 0.26)
        desk.addChildNode(cup)
        for (index, hue) in [color(0.95, 0.75, 0.3), color(0.45, 0.7, 0.95), color(0.55, 0.8, 0.5)].enumerated() {
            let pencil = cylinder(0.006, 0.11, hue)
            pencil.position = SCNVector3(0.15 + Float(index) * 0.012, top + 0.09, 0.26)
            desk.addChildNode(pencil)
        }
    }

    private func dressBedroom() {
        if let stand = placeProp("sideTableDrawers", at: SCNVector3(-0.55, 0, -1.55), scale: 1.15, fit: PropFit(w: 0.52, d: 0.21), shadow: 0.4) {
            let alarm = makeClock(radius: 0.06)
            alarm.position = SCNVector3(0, 0.38 * 1.15 + 0.02, 0)
            stand.addChildNode(alarm)
        }

        scene.rootNode.addChildNode(makeFrame(at: SCNVector3(-1.05, 1.72, -2.9), wide: 0.4, tall: 0.28, fill: color(0.98, 0.82, 0.55)))
        scene.rootNode.addChildNode(makeFrame(at: SCNVector3(0.95, 1.82, -2.9), wide: 0.28, tall: 0.36, fill: color(0.62, 0.82, 0.72)))
        scene.rootNode.addChildNode(makeFrame(at: SCNVector3(-2.9, 1.62, 1.05), wide: 0.34, tall: 0.26, fill: color(0.95, 0.68, 0.74), facing: .pi / 2))
        let wallClock = makeClock(radius: 0.13)
        wallClock.position = SCNVector3(1.4, 1.88, -2.88)
        scene.rootNode.addChildNode(wallClock)

        let ledge = box(0.5, 0.05, 0.16, 0.01, color(0.93, 0.78, 0.55))
        ledge.position = SCNVector3(1.5, 1.32, -2.86)
        scene.rootNode.addChildNode(ledge)
        placeProp("plantSmall3", at: SCNVector3(1.5, 1.36, -2.84), scale: 1.5, fit: PropFit(w: 0.16, d: 0.2))
        placeProp("cardboardBoxClosed", at: SCNVector3(0.85, 1.98, -2.45), yaw: 0.2, scale: 0.9, fit: PropFit(w: 0.21, d: 0.21))
        stringLights()
    }

    private func dressKitchen() {
        let cabinetScale: Float = 1.45
        let counterTop = 0.45 * cabinetScale
        let runZ: Float = -2.28
        if let counter = placeProp("kitchenCabinet", at: SCNVector3(-0.15, 0, runZ), scale: cabinetScale, fit: PropFit(w: 0.43, d: 0.45), shadow: 0.45) {
            if let toaster = furniture("toaster") {
                toaster.scale = SCNVector3(1.1, 1.1, 1.1)
                toaster.position = SCNVector3(-0.1, counterTop, 0)
                counter.addChildNode(toaster)
            }
            let mug = cylinder(0.04, 0.06, color(0.95, 0.7, 0.75))
            mug.position = SCNVector3(0.12, counterTop + 0.03, 0.05)
            counter.addChildNode(mug)
        }
        placeProp("kitchenSink", at: SCNVector3(0.55, 0, runZ), scale: cabinetScale, fit: PropFit(w: 0.43, d: 0.45), shadow: 0.45)
        if let stove = placeProp("kitchenStove", at: SCNVector3(1.25, 0, runZ), scale: cabinetScale, fit: PropFit(w: 0.43, d: 0.45), shadow: 0.45) {
            let pot = cylinder(0.09, 0.08, color(0.78, 0.8, 0.84))
            pot.position = SCNVector3(0, counterTop + 0.04, 0)
            stove.addChildNode(pot)
            let lid = cylinder(0.08, 0.015, color(0.92, 0.92, 0.94))
            lid.position = SCNVector3(0, counterTop + 0.09, 0)
            stove.addChildNode(lid)
        }
        placeProp("kitchenCabinetUpper", at: SCNVector3(-0.15, 1.05, -2.48), scale: cabinetScale, fit: PropFit(w: 0.43, d: 0.21))
        placeProp("kitchenCabinetUpper", at: SCNVector3(0.55, 1.05, -2.48), scale: cabinetScale, fit: PropFit(w: 0.43, d: 0.21))
        scene.rootNode.addChildNode(makeFridge(at: SCNVector3(-2.42, 0, -1.15)))

        let window = makeWindow()
        window.position = SCNVector3(-1.15, 1.45, -2.94)
        window.scale = SCNVector3(0.75, 0.75, 0.75)
        scene.rootNode.addChildNode(window)
        let sill = box(0.7, 0.05, 0.16, 0.01, color(0.98, 0.94, 0.9))
        sill.position = SCNVector3(-1.15, 0.95, -2.78)
        scene.rootNode.addChildNode(sill)
        placeProp("plantSmall3", at: SCNVector3(-1.28, 0.98, -2.74), scale: 1.2, fit: PropFit(w: 0.16, d: 0.2))
        placeProp("plantSmall3", at: SCNVector3(-1.02, 0.98, -2.74), scale: 1.05, fit: PropFit(w: 0.16, d: 0.2))
        let clock = makeClock(radius: 0.13)
        clock.position = SCNVector3(-1.15, 2.15, -2.88)
        scene.rootNode.addChildNode(clock)

        let dining = SCNVector3(0.75, 0.02, 0.95)
        placeProp("rugRound", at: dining, scale: 1.65, fit: PropFit(w: 0.92, d: 0.92))
        let tableScale: Float = 1.15
        if let table = placeProp("table", at: SCNVector3(dining.x, 0, dining.z), scale: tableScale, fit: PropFit(w: 0.84, d: 0.45), shadow: 0.7) {
            let top = 0.33 * tableScale + 0.015
            table.addChildNode(fruitBowl(at: SCNVector3(0, top, 0.02)))
            let plate = cylinder(0.1, 0.012, color(0.98, 0.96, 0.93))
            plate.position = SCNVector3(-0.22, top, -0.06)
            table.addChildNode(plate)
            let plate2 = plate.clone()
            plate2.position = SCNVector3(0.22, top, -0.04)
            table.addChildNode(plate2)
            let mug = cylinder(0.035, 0.055, color(0.7, 0.85, 0.95))
            mug.position = SCNVector3(0.18, top + 0.03, 0.1)
            table.addChildNode(mug)
        }
        let chairScale: Float = 1.2
        placeProp("chair", at: SCNVector3(0.75, 0, 1.38), yaw: 0, scale: chairScale, fit: PropFit(w: 0.2, d: 0.2), shadow: 0.28)
        placeProp("chair", at: SCNVector3(1.38, 0, 0.95), yaw: .pi / 2, scale: chairScale, fit: PropFit(w: 0.2, d: 0.2), shadow: 0.28)
        placeProp("chair", at: SCNVector3(0.12, 0, 0.95), yaw: -.pi / 2, scale: chairScale, fit: PropFit(w: 0.2, d: 0.2), shadow: 0.28)

        if let plant = furniture("plantSmall1") {
            plant.position = SCNVector3(1.55, 0, 1.55)
            plant.scale = SCNVector3(3.2, 3.2, 3.2)
            seat(plant, shadow: 0.28)
        }
        scene.rootNode.addChildNode(makeStool(at: SCNVector3(1.15, 0, 1.55)))
        scene.rootNode.addChildNode(foodBowl(at: SCNVector3(1.75, 0, 1.35)))
    }

    private func makeFridge(at spot: SCNVector3) -> SCNNode {
        let fridge = SCNNode()
        fridge.position = spot
        fridge.eulerAngles.y = .pi / 2
        let body = box(0.58, 1.58, 0.52, 0.03, color(0.94, 0.96, 0.98))
        body.position.y = 0.79
        for material in body.geometry?.materials ?? [] {
            material.lightingModel = .lambert
        }
        fridge.addChildNode(body)
        let seam = box(0.46, 0.012, 0.02, 0, color(0.72, 0.76, 0.8))
        seam.position = SCNVector3(0, 1.12, 0.27)
        fridge.addChildNode(seam)
        let handle = box(0.025, 0.32, 0.03, 0.01, color(0.62, 0.66, 0.7))
        handle.position = SCNVector3(0.16, 0.72, 0.28)
        fridge.addChildNode(handle)
        fridge.addChildNode(contactShadow(0.5))
        return fridge
    }

    private func makeStool(at spot: SCNVector3) -> SCNNode {
        let stool = SCNNode()
        stool.position = spot
        let seat = cylinder(0.16, 0.06, color(0.93, 0.75, 0.52))
        seat.position.y = 0.32
        stool.addChildNode(seat)
        for (x, z) in [(Float(-0.1), Float(-0.1)), (0.1, -0.1), (-0.1, 0.1), (0.1, 0.1)] {
            let leg = cylinder(0.02, 0.3, color(0.62, 0.46, 0.32))
            leg.position = SCNVector3(x, 0.15, z)
            stool.addChildNode(leg)
        }
        stool.addChildNode(contactShadow(0.32))
        return stool
    }

    private func foodBowl(at spot: SCNVector3) -> SCNNode {
        let bowl = sphere(0.09, color(0.95, 0.58, 0.38))
        bowl.scale = SCNVector3(1.15, 0.38, 1.15)
        bowl.position = SCNVector3(spot.x, 0.04, spot.z)
        for crumb in [SCNVector3(0, 0.04, 0), SCNVector3(0.03, 0.035, 0.02)] {
            let bit = sphere(0.018, color(0.55, 0.36, 0.24))
            bit.position = crumb
            bowl.addChildNode(bit)
        }
        bowl.addChildNode(contactShadow(0.22))
        return bowl
    }

    private func fruitBowl(at spot: SCNVector3) -> SCNNode {
        let bowl = SCNNode()
        bowl.position = spot
        let base = sphere(0.11, color(0.98, 0.88, 0.68))
        base.scale = SCNVector3(1.35, 0.42, 1.35)
        bowl.addChildNode(base)
        let apple = sphere(0.045, color(0.92, 0.35, 0.32))
        apple.position = SCNVector3(-0.04, 0.07, 0.02)
        bowl.addChildNode(apple)
        let orange = sphere(0.04, color(0.98, 0.62, 0.25))
        orange.position = SCNVector3(0.045, 0.065, 0)
        bowl.addChildNode(orange)
        let pear = sphere(0.038, color(0.62, 0.8, 0.38))
        pear.position = SCNVector3(0, 0.07, -0.04)
        bowl.addChildNode(pear)
        return bowl
    }

    private func makeFrame(at spot: SCNVector3, wide: CGFloat, tall: CGFloat, fill: UIColor, facing: Float = 0) -> SCNNode {
        let frame = SCNNode()
        frame.position = spot
        frame.eulerAngles.y = facing
        frame.addChildNode(box(wide, tall, 0.04, 0.01, color(0.93, 0.75, 0.52)))
        let art = box(wide * 0.76, tall * 0.72, 0.02, 0.01, fill)
        art.position.z = 0.025
        frame.addChildNode(art)
        return frame
    }

    private func makeClock(radius: CGFloat) -> SCNNode {
        let clock = SCNNode()
        let face = cylinder(radius, 0.03, color(0.99, 0.97, 0.93))
        face.eulerAngles.x = .pi / 2
        clock.addChildNode(face)
        let rim = cylinder(radius * 1.08, 0.02, color(0.55, 0.4, 0.32))
        rim.eulerAngles.x = .pi / 2
        rim.position.z = -0.008
        clock.addChildNode(rim)
        let minute = box(0.012, radius * 0.7, 0.012, 0, color(0.28, 0.2, 0.24))
        minute.position = SCNVector3(0, Float(radius) * 0.22, 0.03)
        clock.addChildNode(minute)
        let hour = box(radius * 0.45, 0.012, 0.012, 0, color(0.28, 0.2, 0.24))
        hour.position = SCNVector3(Float(radius) * 0.14, 0, 0.03)
        clock.addChildNode(hour)
        return clock
    }

    private func hangPlant(at spot: SCNVector3) {
        let hanger = SCNNode()
        hanger.position = spot
        let rope = cylinder(0.008, 0.28, color(0.72, 0.58, 0.4))
        rope.position.y = 0.12
        hanger.addChildNode(rope)
        let pot = cylinder(0.07, 0.08, color(0.95, 0.58, 0.48))
        hanger.addChildNode(pot)
        for index in 0..<5 {
            let leaf = sphere(0.055, color(0.38, 0.74, 0.42))
            let drop = Float(index) * 0.045
            leaf.position = SCNVector3(Float(index - 2) * 0.03, -0.1 - drop, 0.02)
            hanger.addChildNode(leaf)
        }
        scene.rootNode.addChildNode(hanger)
    }

    private func stringLights() {
        let lights = SCNNode()
        let wire = box(3.5, 0.012, 0.012, 0, color(0.22, 0.16, 0.14))
        wire.position = SCNVector3(-0.35, 2.32, -2.9)
        lights.addChildNode(wire)
        for index in 0..<14 {
            let t = Float(index) / 13
            let bulb = sphere(0.045, color(1, 0.95, 0.72))
            bulb.geometry?.firstMaterial?.emission.contents = color(1, 0.84, 0.4)
            bulb.position = SCNVector3(-2.05 + t * 3.4, 2.26, -2.88)
            lights.addChildNode(bulb)
        }
        scene.rootNode.addChildNode(lights)
    }

    private func makeDoor(side: Float) -> SCNNode {
        let door = SCNNode()
        door.position = SCNVector3(side, 0, 0.15)
        let frame = box(0.22, 2.05, 1.15, 0.02, color(0.86, 0.7, 0.5))
        frame.position.y = 1.02
        for material in frame.geometry?.materials ?? [] { material.lightingModel = .lambert }
        door.addChildNode(frame)
        let slab = box(0.12, 1.85, 0.9, 0.02, color(0.76, 0.55, 0.34))
        slab.position.y = 0.95
        for material in slab.geometry?.materials ?? [] { material.lightingModel = .lambert }
        door.addChildNode(slab)
        let knob = SCNSphere(radius: 0.05)
        knob.firstMaterial?.diffuse.contents = color(0.98, 0.9, 0.55)
        let knobNode = SCNNode(geometry: knob)
        knobNode.position = SCNVector3(side > 0 ? -0.12 : 0.12, 0.95, 0.35)
        door.addChildNode(knobNode)
        return door
    }

    private func addWalls() {
        let paper = wallpaperImage()
        let trim = color(0.98, 0.94, 0.9)
        let walls: [(Float, Float, CGFloat, CGFloat)] = [
            (0, -3.02, 6.2, 0.12),
            (-3.02, 0, 0.12, 6.2)
        ]
        for (x, z, w, l) in walls {
            let wall = box(w, 2.6, l, 0.02, color(0.93, 0.89, 1.0))
            if let material = wall.geometry?.firstMaterial {
                material.lightingModel = .lambert
                material.diffuse.contents = paper
                material.diffuse.wrapS = .repeat
                material.diffuse.wrapT = .repeat
                material.diffuse.contentsTransform = SCNMatrix4MakeScale(4, 3, 1)
            }
            wall.position = SCNVector3(x, 1.3, z)
            scene.rootNode.addChildNode(wall)
            let board = box(w > 1 ? w : 0.18, 0.16, l > 1 ? l : 0.18, 0.02, trim)
            board.geometry?.firstMaterial?.lightingModel = .lambert
            board.position = SCNVector3(x, 0.1, z)
            scene.rootNode.addChildNode(board)
        }
    }

    private func seat(_ node: SCNNode, shadow: CGFloat) {
        node.addChildNode(contactShadow(shadow))
        scene.rootNode.addChildNode(node)
    }

    private func contactShadow(_ width: CGFloat) -> SCNNode {
        let plane = SCNPlane(width: width, height: width * 0.62)
        let node = SCNNode(geometry: plane)
        node.eulerAngles.x = -.pi / 2
        node.position = SCNVector3(0, 0.025, 0)
        let material = SCNMaterial()
        material.lightingModel = .constant
        material.diffuse.contents = shadowImage()
        material.blendMode = .alpha
        material.writesToDepthBuffer = false
        material.isDoubleSided = true
        node.geometry?.materials = [material]
        return node
    }

    private func makeBed() -> SCNNode {
        if let bed = furniture("bedSingle") {
            bed.position = SCNVector3(-1.25, 0, -2.05)
            bed.eulerAngles.y = .pi
            bed.scale = SCNVector3(1.35, 1.35, 1.35)
            let blanket = box(0.48, 0.035, 0.32, 0.008, color(0.96, 0.74, 0.7))
            blanket.position = SCNVector3(0.62, 0.36, 0.5)
            bed.addChildNode(blanket)
            let extra = sphere(0.09, color(0.78, 0.88, 0.98))
            extra.scale = SCNVector3(1.35, 0.5, 1)
            extra.position = SCNVector3(0.3, 0.38, 0.95)
            bed.addChildNode(extra)
            if let bear = furniture("bear") {
                bear.scale = SCNVector3(0.5, 0.5, 0.5)
                bear.position = SCNVector3(0.7, 0.34, 0.58)
                bed.addChildNode(bear)
            }
            let slipper = capsule(0.035, 0.11, color(0.98, 0.75, 0.82))
            slipper.eulerAngles.z = .pi / 2
            slipper.position = SCNVector3(0.02, 0.035, 0.18)
            bed.addChildNode(slipper)
            let slipper2 = slipper.clone()
            slipper2.position = SCNVector3(0.02, 0.035, 0.34)
            bed.addChildNode(slipper2)
            return bed
        }
        let bed = SCNNode()
        bed.position = SCNVector3(-1.1, 0, -1.55)
        bed.addChildNode(shifted(box(1.7, 0.28, 1.05, 0.08, color(0.62, 0.72, 0.95)), y: 0.22))
        bed.addChildNode(shifted(box(1.55, 0.18, 0.92, 0.1, color(0.82, 0.9, 1)), y: 0.4))
        bed.addChildNode(shifted(box(1.35, 0.1, 0.7, 0.06, color(0.98, 0.78, 0.88)), x: 0.05, y: 0.5, z: 0.05))
        bed.addChildNode(shifted(cylinder(0.12, 0.7, color(0.95, 0.7, 0.82)), x: 0.15, y: 0.48, z: 0.28))
        bed.addChildNode(shifted(box(1.55, 0.7, 0.12, 0.06, color(0.55, 0.62, 0.9)), y: 0.7, z: -0.48))
        let pillow = sphere(0.2, color(1, 0.96, 0.98))
        pillow.scale = SCNVector3(1.3, 0.55, 0.8)
        pillow.position = SCNVector3(-0.28, 0.58, -0.28)
        bed.addChildNode(pillow)
        let pillow2 = pillow.clone()
        pillow2.position = SCNVector3(0.28, 0.58, -0.22)
        bed.addChildNode(pillow2)
        for (x, z) in [(-0.7, -0.4), (0.7, -0.4), (-0.7, 0.4), (0.7, 0.4)] as [(Float, Float)] {
            bed.addChildNode(shifted(cylinder(0.06, 0.22, color(0.45, 0.4, 0.7)), x: x, y: 0.1, z: z))
        }
        return bed
    }

    private func makeCloset() -> SCNNode {
        let closet = SCNNode()
        closet.position = SCNVector3(0.85, 0, -2.45)
        closet.addChildNode(shifted(box(1.55, 1.9, 0.42, 0.06, color(0.98, 0.82, 0.9)), y: 0.98))
        closet.addChildNode(shifted(box(1.62, 0.1, 0.48, 0.04, color(0.9, 0.7, 0.82)), y: 1.95))
        closet.addChildNode(shifted(box(1.2, 0.06, 0.3, 0.02, color(0.85, 0.7, 0.95)), y: 1.15, z: 0.02))
        let left = hinge(width: 0.7, height: 1.7, x: -0.74, flip: false)
        let right = hinge(width: 0.7, height: 1.7, x: 0.74, flip: true)
        closet.addChildNode(left)
        closet.addChildNode(right)
        doors = [left, right]
        return closet
    }

    private func hinge(width: CGFloat, height: CGFloat, x: Float, flip: Bool) -> SCNNode {
        let hinge = SCNNode()
        hinge.position = SCNVector3(x, 1.0, 0.22)
        let sign: Float = flip ? -1 : 1
        let panel = box(width, height, 0.06, 0.03, color(1, 0.9, 0.94))
        panel.position = SCNVector3(sign * Float(width / 2), 0, 0)
        hinge.addChildNode(panel)
        let handle = sphere(0.045, color(1, 0.82, 0.45))
        handle.position = SCNVector3(sign * (Float(width) - 0.12), 0, 0.06)
        hinge.addChildNode(handle)
        return hinge
    }

    private func makeShelf() -> SCNNode {
        if let shelf = furniture("bookcaseOpen") {
            shelf.position = SCNVector3(-2.35, 0, -0.2)
            shelf.eulerAngles.y = .pi / 2
            shelf.scale = SCNVector3(1.75, 1.75, 1.75)
            let hues = [
                color(0.9, 0.38, 0.42), color(0.38, 0.58, 0.9), color(0.95, 0.75, 0.32),
                color(0.42, 0.74, 0.48), color(0.7, 0.48, 0.82), color(0.95, 0.6, 0.4)
            ]
            for (row, shelfTop) in [Float(0.14), 0.38, 0.62].enumerated() {
                for column in 0..<2 {
                    let book = box(0.12, 0.16, 0.07, 0.004, hues[(row * 2 + column) % hues.count])
                    book.position = SCNVector3(0.08 + Float(column) * 0.14, shelfTop + 0.08, 0.09)
                    shelf.addChildNode(book)
                }
            }
            let figure = sphere(0.045, color(0.95, 0.78, 0.42))
            figure.position = SCNVector3(0.32, 0.45, 0.1)
            shelf.addChildNode(figure)
            return shelf
        }
        let shelf = SCNNode()
        shelf.position = SCNVector3(-1.95, 0, 0.1)
        shelf.addChildNode(shifted(box(0.18, 1.5, 1.4, 0.03, color(0.98, 0.9, 0.7)), y: 0.85))
        for step in [0.45, 0.9, 1.35] as [Float] {
            shelf.addChildNode(shifted(box(0.42, 0.06, 1.25, 0.02, color(0.95, 0.82, 0.6)), x: 0.12, y: step))
        }
        let book = box(0.08, 0.28, 0.22, 0.01, color(0.7, 0.6, 0.95))
        book.position = SCNVector3(0.12, 1.08, -0.3)
        shelf.addChildNode(book)
        let book2 = box(0.08, 0.24, 0.2, 0.01, color(1, 0.7, 0.75))
        book2.position = SCNVector3(0.12, 1.06, -0.05)
        shelf.addChildNode(book2)
        let star = sphere(0.1, color(1, 0.9, 0.45))
        star.position = SCNVector3(0.16, 0.62, 0.35)
        shelf.addChildNode(star)
        return shelf
    }

    private func makeBin() -> SCNNode {
        let bin = SCNNode()
        bin.position = SCNVector3(1.85, 0, 1.7)
        let bowl = sphere(0.1, color(0.62, 0.48, 0.88))
        bowl.scale = SCNVector3(1.2, 0.42, 1.2)
        bowl.position = SCNVector3(0, 0.05, 0)
        bin.addChildNode(bowl)
        let bit = sphere(0.03, color(0.95, 0.55, 0.4))
        bit.position = SCNVector3(0.02, 0.08, 0.01)
        bin.addChildNode(bit)
        return bin
    }

    private func makeWindow() -> SCNNode {
        let window = SCNNode()
        window.position = SCNVector3(-0.2, 1.45, -2.94)
        window.addChildNode(shifted(box(1.35, 1.2, 0.08, 0.03, color(0.98, 0.94, 0.88))))
        let glass = box(1.05, 0.9, 0.02, 0.01, color(0.78, 0.9, 0.98))
        glass.geometry?.firstMaterial?.emission.contents = color(1, 0.97, 0.86)
        glass.geometry?.firstMaterial?.lightingModel = .constant
        glass.position = SCNVector3(0, 0, 0.04)
        window.addChildNode(glass)
        for index in 0..<7 {
            let star = sphere(0.025, color(1, 0.95, 0.7))
            star.geometry?.firstMaterial?.emission.contents = color(1, 0.95, 0.6)
            star.position = SCNVector3(Float(index) * 0.14 - 0.42, Float(index % 3) * 0.16 - 0.16, 0.06)
            window.addChildNode(star)
        }
        let curtain = capsule(0.08, 0.9, color(0.95, 0.75, 0.9))
        curtain.position = SCNVector3(-0.72, -0.05, 0.08)
        window.addChildNode(curtain)
        let curtain2 = curtain.clone()
        curtain2.position = SCNVector3(0.72, -0.05, 0.08)
        window.addChildNode(curtain2)
        let valance = box(1.55, 0.16, 0.1, 0.02, color(0.96, 0.72, 0.78))
        valance.position = SCNVector3(0, 0.62, 0.1)
        window.addChildNode(valance)
        return window
    }

    private func addLights(glowAt glow: SCNVector3) {
        let ambient = SCNNode()
        ambient.light = SCNLight()
        ambient.light?.type = .ambient
        ambient.light?.intensity = 260
        ambient.light?.color = color(1, 0.96, 0.9)
        scene.rootNode.addChildNode(ambient)
        let sun = SCNNode()
        sun.light = SCNLight()
        sun.light?.type = .directional
        sun.light?.intensity = 560
        sun.light?.color = color(1, 0.93, 0.82)
        sun.light?.castsShadow = true
        sun.light?.shadowMode = .deferred
        sun.light?.shadowSampleCount = 16
        sun.light?.shadowRadius = 10
        sun.light?.shadowMapSize = CGSize(width: 1024, height: 1024)
        sun.light?.shadowColor = UIColor(white: 0, alpha: 0.32)
        sun.eulerAngles = SCNVector3(-1.05, 0.55, 0)
        scene.rootNode.addChildNode(sun)
        let windowGlow = SCNNode()
        windowGlow.light = SCNLight()
        windowGlow.light?.type = .omni
        windowGlow.light?.intensity = 140
        windowGlow.light?.color = color(1, 0.93, 0.72)
        windowGlow.light?.attenuationStartDistance = 0.4
        windowGlow.light?.attenuationEndDistance = 5.5
        windowGlow.position = glow
        scene.rootNode.addChildNode(windowGlow)
    }

    private func buildPet() {
        pet.name = "petRoot"
        pet.childNodes.forEach { $0.removeFromParentNode() }
        let colors = petColors(form)
        let scale: Float = stage == .egg ? 0.72 : (stage == .baby ? 0.9 : 1)
        let radius = 0.40 * CGFloat(scale)
        let ball = SCNSphere(radius: radius)
        ball.segmentCount = 36
        let body = SCNNode(geometry: ball)
        body.name = "body"
        body.geometry?.materials = [toon(brighten(colors.body))]
        body.position = SCNVector3(0, 0.52, 0)
        let shellBall = SCNSphere(radius: radius * 1.05)
        shellBall.segmentCount = 24
        let shell = SCNNode(geometry: shellBall)
        let shellMaterial = SCNMaterial()
        shellMaterial.diffuse.contents = UIColor(red: 0.22, green: 0.14, blue: 0.32, alpha: 1)
        shellMaterial.lightingModel = .constant
        shellMaterial.cullMode = .front
        shell.geometry?.materials = [shellMaterial]
        body.addChildNode(shell)
        if form?.root == .spiky {
            for index in 0..<5 {
                let spike = SCNCone(topRadius: 0, bottomRadius: 0.05, height: 0.16)
                let node = SCNNode(geometry: spike)
                node.geometry?.materials = [paint(colors.antenna)]
                let angle = Float(index) / 5 * .pi * 2
                node.position = SCNVector3(sin(angle) * 0.28, 0.22, cos(angle) * 0.28)
                node.eulerAngles.x = 0.6
                body.addChildNode(node)
            }
        }
        let eye = sphere(0.12, color(1, 1, 1))
        eye.position = SCNVector3(-0.16, 0.1, 0.36)
        body.addChildNode(eye)
        let eye2 = eye.clone()
        eye2.position = SCNVector3(0.16, 0.1, 0.36)
        body.addChildNode(eye2)
        let pupil = sphere(0.055, color(0.18, 0.12, 0.28))
        pupil.position = SCNVector3(-0.16, 0.1, 0.46)
        body.addChildNode(pupil)
        let pupil2 = pupil.clone()
        pupil2.position = SCNVector3(0.16, 0.1, 0.46)
        body.addChildNode(pupil2)
        let antenna = SCNNode()
        antenna.name = "antenna"
        for side: Float in [-1, 1] {
            let stalk = capsule(0.03, 0.22, colors.antenna)
            stalk.position = SCNVector3(side * 0.12, 0.38, 0)
            antenna.addChildNode(stalk)
            let tip = sphere(0.06, colors.antenna)
            tip.position = SCNVector3(side * 0.12, 0.52, 0)
            antenna.addChildNode(tip)
        }
        body.addChildNode(antenna)
        pet.addChildNode(body)
        pet.addChildNode(contactShadow(0.7))
        for (name, x) in [("handL", Float(-0.38)), ("handR", Float(0.38))] {
            let hand = sphere(0.055, brighten(colors.body))
            hand.name = name
            hand.position = SCNVector3(x, 0.42, 0.12)
            pet.addChildNode(hand)
        }
        let foot = sphere(0.09, brighten(colors.body))
        foot.name = "footL"
        foot.position = SCNVector3(-0.12, 0.08, 0.04)
        pet.addChildNode(foot)
        let footR = foot.clone()
        footR.name = "footR"
        footR.position = SCNVector3(0.12, 0.08, 0.04)
        pet.addChildNode(footR)
        carry.position = SCNVector3(0, 1.05, 0)
        pet.addChildNode(carry)
        let worn = outfitNode(outfitID)
        worn.name = "outfit"
        pet.addChildNode(worn)
        scene.rootNode.addChildNode(pet)
    }

    private func addGuest(name: String, form raw: String) {
        let guest = SCNNode()
        let body = sphere(0.22, color(0.75, 0.85, 1))
        body.position = SCNVector3(1.3, 0.4, 1.9)
        guest.addChildNode(body)
        let label = SCNNode()
        label.position = SCNVector3(1.3, 0.75, 1.9)
        guest.addChildNode(label)
        _ = name
        _ = raw
        scene.rootNode.addChildNode(guest)
    }

    private func outfitNode(_ id: String?) -> SCNNode {
        let node = SCNNode()
        guard let id else { return node }
        if id == "outfit.scarf" {
            let scarf = SCNTorus(ringRadius: 0.16, pipeRadius: 0.04)
            let wrap = SCNNode(geometry: scarf)
            wrap.geometry?.materials = [paint(color(1, 0.55, 0.7))]
            wrap.position = SCNVector3(0, 0.38, 0)
            wrap.eulerAngles.x = .pi / 2
            node.addChildNode(wrap)
        } else if id == "outfit.bow" {
            let puff = sphere(0.08, color(1, 0.45, 0.65))
            puff.position = SCNVector3(-0.08, 0.55, 0.1)
            node.addChildNode(puff)
            let puff2 = puff.clone()
            puff2.position = SCNVector3(0.08, 0.55, 0.1)
            node.addChildNode(puff2)
        } else if id == "outfit.helmet" {
            let helm = sphere(0.4, color(0.75, 0.8, 0.9))
            helm.position = SCNVector3(0, 0.55, 0)
            helm.geometry?.firstMaterial?.transparency = 0.45
            node.addChildNode(helm)
        }
        return node
    }

    private func toyNode(_ thing: RoomThing) -> SCNNode {
        switch thing.id {
        case "toy_moon":
            let moon = sphere(0.12, color(0.95, 0.95, 1))
            let bite = sphere(0.09, color(0.93, 0.86, 0.98))
            bite.position = SCNVector3(0.06, 0.02, 0)
            moon.addChildNode(bite)
            return moon
        case "snack_cookie":
            let cookie = cylinder(0.12, 0.05, color(0.95, 0.75, 0.45))
            let chip = sphere(0.03, color(0.45, 0.28, 0.2))
            chip.position = SCNVector3(0.04, 0.03, 0.02)
            cookie.addChildNode(chip)
            return cookie
        case "decor_star":
            let star = SCNNode()
            for index in 0..<5 {
                let arm = box(0.04, 0.16, 0.04, 0.01, color(1, 0.88, 0.4))
                arm.eulerAngles.z = Float(index) / 5 * .pi * 2
                arm.position = SCNVector3(0, 0.08, 0)
                star.addChildNode(arm)
            }
            return star
        default:
            let comet = sphere(0.12, color(1, 0.72, 0.45))
            let tail = SCNCone(topRadius: 0.02, bottomRadius: 0.08, height: 0.22)
            let flame = SCNNode(geometry: tail)
            flame.geometry?.materials = [paint(color(1, 0.9, 0.55))]
            flame.eulerAngles.x = .pi / 2
            flame.position = SCNVector3(0, 0, -0.16)
            comet.addChildNode(flame)
            return comet
        }
    }

    private func petColors(_ form: AdultForm?) -> (body: UIColor, belly: UIColor, antenna: UIColor) {
        switch form?.root {
        case .cloud:
            return (color(0.9, 0.94, 1), color(1, 1, 1), color(0.75, 0.85, 1))
        case .spiky:
            return (color(0.95, 0.7, 0.75), color(1, 0.9, 0.88), color(0.85, 0.45, 0.55))
        default:
            return (color(0.75, 0.66, 0.98), color(0.95, 0.9, 1), color(0.55, 0.45, 0.9))
        }
    }

    private func box(_ w: CGFloat, _ h: CGFloat, _ l: CGFloat, _ chamfer: CGFloat, _ ui: UIColor) -> SCNNode {
        let geo = SCNBox(width: w, height: h, length: l, chamferRadius: chamfer)
        geo.materials = [paint(ui)]
        return SCNNode(geometry: geo)
    }

    private func sphere(_ radius: CGFloat, _ ui: UIColor) -> SCNNode {
        let geo = SCNSphere(radius: radius)
        geo.segmentCount = 24
        geo.materials = [paint(ui)]
        return SCNNode(geometry: geo)
    }

    private func cylinder(_ radius: CGFloat, _ height: CGFloat, _ ui: UIColor) -> SCNNode {
        let geo = SCNCylinder(radius: radius, height: height)
        geo.radialSegmentCount = 24
        geo.materials = [paint(ui)]
        return SCNNode(geometry: geo)
    }

    private func capsule(_ radius: CGFloat, _ height: CGFloat, _ ui: UIColor) -> SCNNode {
        let geo = SCNCapsule(capRadius: radius, height: height)
        geo.materials = [paint(ui)]
        return SCNNode(geometry: geo)
    }

    private func furniture(_ name: String) -> SCNNode? {
        let candidates = [
            Bundle.main.url(forResource: name, withExtension: "dae", subdirectory: "Furniture"),
            Bundle.main.url(forResource: name, withExtension: "dae")
        ]
        for url in candidates.compactMap({ $0 }) {
            guard let loaded = try? SCNScene(url: url, options: nil) else { continue }
            let root = SCNNode()
            for child in loaded.rootNode.childNodes {
                root.addChildNode(child.clone())
            }
            root.enumerateChildNodes { node, _ in
                guard let materials = node.geometry?.materials else { return }
                for material in materials {
                    let title = (material.name ?? "").lowercased()
                    material.lightingModel = .lambert
                    if title.contains("carpetwhite") || title.contains("white") {
                        material.diffuse.contents = color(1, 0.99, 0.97)
                    } else if title.contains("carpet") || title.contains("fabric") {
                        material.diffuse.contents = color(0.98, 0.73, 0.8)
                    } else if title.contains("wood") {
                        material.diffuse.contents = color(0.93, 0.75, 0.52)
                    } else if title.contains("metal") {
                        material.diffuse.contents = color(0.86, 0.88, 0.9)
                    } else if title.contains("plant") || title.contains("leaf") {
                        material.diffuse.contents = color(0.42, 0.78, 0.4)
                    } else if title.contains("lamp") {
                        material.diffuse.contents = color(1, 0.96, 0.72)
                        material.emission.contents = color(1, 0.92, 0.6)
                    } else if let existing = material.diffuse.contents as? UIColor {
                        material.diffuse.contents = brighten(existing)
                    }
                    material.roughness.contents = NSNumber(value: 0.62)
                }
            }
            return root
        }
        return nil
    }

    private func skyImage() -> UIImage {
        let side = CGSize(width: 8, height: 64)
        return UIGraphicsImageRenderer(size: side).image { ctx in
            let colors = [
                UIColor(red: 0.20, green: 0.13, blue: 0.40, alpha: 1).cgColor,
                UIColor(red: 0.55, green: 0.38, blue: 0.80, alpha: 1).cgColor
            ] as CFArray
            let space = CGColorSpaceCreateDeviceRGB()
            let gradient = CGGradient(colorsSpace: space, colors: colors, locations: [0, 1])!
            ctx.cgContext.drawLinearGradient(gradient, start: .zero, end: CGPoint(x: 0, y: 64), options: [])
        }
    }

    private func toon(_ ui: UIColor) -> SCNMaterial {
        let material = SCNMaterial()
        material.lightingModel = .lambert
        material.diffuse.contents = ui
        material.shaderModifiers = [
            .surface: """
            float rim = 1.0 - saturate(dot(_surface.normal, normalize(_surface.view)));
            _output.color.rgb += float3(1.0, 0.96, 0.9) * pow(rim, 3.0) * 0.28;
            """
        ]
        return material
    }

    private func brighten(_ ui: UIColor) -> UIColor {
        var red: CGFloat = 0
        var green: CGFloat = 0
        var blue: CGFloat = 0
        var alpha: CGFloat = 0
        guard ui.getRed(&red, green: &green, blue: &blue, alpha: &alpha) else { return ui }
        return UIColor(
            red: min(1, red * 0.45 + 0.55),
            green: min(1, green * 0.45 + 0.55),
            blue: min(1, blue * 0.45 + 0.55),
            alpha: alpha
        )
    }

    private func shadowImage() -> UIImage {
        let side = CGSize(width: 64, height: 40)
        return UIGraphicsImageRenderer(size: side).image { ctx in
            ctx.cgContext.clear(CGRect(origin: .zero, size: side))
            ctx.cgContext.setFillColor(UIColor(white: 0, alpha: 0.2).cgColor)
            ctx.cgContext.fillEllipse(in: CGRect(x: 4, y: 6, width: 56, height: 28))
        }
    }

    private func woodImage() -> UIImage {
        let side = CGSize(width: 128, height: 256)
        return UIGraphicsImageRenderer(size: side).image { ctx in
            UIColor(red: 0.95, green: 0.72, blue: 0.40, alpha: 1).setFill()
            ctx.fill(CGRect(origin: .zero, size: side))
            for row in 0..<4 {
                let y = CGFloat(row) * 64
                UIColor(red: 0.91, green: 0.66, blue: 0.34, alpha: 0.7).setFill()
                ctx.fill(CGRect(x: 0, y: y, width: 128, height: 60))
                UIColor(red: 0.78, green: 0.52, blue: 0.28, alpha: 0.35).setFill()
                ctx.fill(CGRect(x: 0, y: y + 60, width: 128, height: 4))
            }
        }
    }

    private func wallpaperImage() -> UIImage {
        let side = CGSize(width: 128, height: 128)
        return UIGraphicsImageRenderer(size: side).image { ctx in
            UIColor(red: 0.93, green: 0.89, blue: 1.0, alpha: 1).setFill()
            ctx.fill(CGRect(origin: .zero, size: side))
            // Soft vertical stripes.
            UIColor(red: 0.89, green: 0.84, blue: 0.99, alpha: 1).setFill()
            for column in 0..<4 {
                ctx.fill(CGRect(x: CGFloat(column) * 32, y: 0, width: 14, height: 128))
            }
            // Little four-point stars.
            let stars: [(CGFloat, CGFloat, CGFloat)] = [(22, 20, 7), (86, 44, 5), (54, 84, 7), (110, 104, 5), (14, 110, 4)]
            UIColor(red: 1.0, green: 0.84, blue: 0.48, alpha: 0.9).setFill()
            for (x, y, r) in stars {
                let path = UIBezierPath()
                path.move(to: CGPoint(x: x, y: y - r))
                path.addQuadCurve(to: CGPoint(x: x + r, y: y), controlPoint: CGPoint(x: x + r * 0.15, y: y - r * 0.15))
                path.addQuadCurve(to: CGPoint(x: x, y: y + r), controlPoint: CGPoint(x: x + r * 0.15, y: y + r * 0.15))
                path.addQuadCurve(to: CGPoint(x: x - r, y: y), controlPoint: CGPoint(x: x - r * 0.15, y: y + r * 0.15))
                path.addQuadCurve(to: CGPoint(x: x, y: y - r), controlPoint: CGPoint(x: x - r * 0.15, y: y - r * 0.15))
                path.fill()
            }
        }
    }

    private func paint(_ ui: UIColor) -> SCNMaterial {
        let material = SCNMaterial()
        material.lightingModel = .physicallyBased
        material.diffuse.contents = ui
        material.roughness.contents = NSNumber(value: 0.58)
        material.metalness.contents = NSNumber(value: 0.02)
        return material
    }

    private func color(_ r: CGFloat, _ g: CGFloat, _ b: CGFloat) -> UIColor {
        UIColor(red: r, green: g, blue: b, alpha: 1)
    }

    private func shifted(_ node: SCNNode, x: Float = 0, y: Float = 0, z: Float = 0) -> SCNNode {
        node.position = SCNVector3(x, y, z)
        return node
    }
}
