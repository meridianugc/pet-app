import SwiftUI

struct NamingView: View {
    @EnvironmentObject private var session: PetSession
    @State private var name = ""
    @FocusState private var nameFocused: Bool

    @State private var bob = false

    var body: some View {
        NavigationStack {
            ScrollView {
                VStack(spacing: 22) {
                    VStack(spacing: 4) {
                        Text("Pocket Pet")
                            .font(PocketTheme.display(44))
                            .foregroundStyle(.white)
                            .shadow(color: PocketTheme.night.opacity(0.45), radius: 8, y: 4)
                        Text("A tiny alien to raise")
                            .font(PocketTheme.label(.headline))
                            .foregroundStyle(.white.opacity(0.9))
                    }
                    .padding(.top, 28)

                    ZStack {
                        Circle()
                            .fill(RadialGradient(colors: [Color.white.opacity(0.9), Color.white.opacity(0)], center: .center, startRadius: 8, endRadius: 150))
                            .frame(width: 300, height: 300)
                        PetCreatureView(
                            stage: .egg,
                            mood: .egging,
                            accessibilityLabel: "An egg, waiting for a name."
                        )
                        .frame(width: 210, height: 230)
                        .offset(y: bob ? -8 : 6)
                        .rotationEffect(.degrees(bob ? 3 : -3))
                    }
                    .onAppear {
                        withAnimation(.easeInOut(duration: 1.6).repeatForever(autoreverses: true)) { bob = true }
                    }

                    VStack(alignment: .leading, spacing: 14) {
                        Text("Someone is wiggling in this star egg")
                            .font(PocketTheme.title(.title3))
                        Text("Give them a name. Feed them, play with them, tuck them in, and they will grow into a star, a cloud, or something spikier.")
                            .font(PocketTheme.body(.subheadline))
                            .foregroundStyle(PocketTheme.inkSoft)
                            .fixedSize(horizontal: false, vertical: true)

                        TextField("Name", text: $name, prompt: Text("Mochi").foregroundStyle(PocketTheme.inkSoft.opacity(0.6)))
                            .font(PocketTheme.title(.title3))
                            .padding(.horizontal, 16)
                            .frame(height: 54)
                            .background(
                                RoundedRectangle(cornerRadius: 16, style: .continuous)
                                    .fill(PocketTheme.grape.opacity(0.08))
                                    .overlay(
                                        RoundedRectangle(cornerRadius: 16, style: .continuous)
                                            .strokeBorder(nameFocused ? PocketTheme.grape : PocketTheme.grape.opacity(0.2), lineWidth: 2)
                                    )
                            )
                            .textInputAutocapitalization(.words)
                            .submitLabel(.done)
                            .focused($nameFocused)
                            .accessibilityLabel("Pet name")
                            .onSubmit(start)
                            .onChange(of: name) { _, newValue in
                                if newValue.count > 24 {
                                    name = String(newValue.prefix(24))
                                }
                            }

                        Button(action: start) {
                            Label("Hatch my egg", systemImage: "sparkles")
                        }
                        .buttonStyle(.candy)
                        .accessibilityHint("Creates an egg and starts the pet.")
                    }
                    .pocketCard(padding: 20)
                }
                .padding(.horizontal, 20)
                .padding(.bottom, 24)
            }
            .scrollDismissesKeyboard(.interactively)
            .background(PocketBackground().ignoresSafeArea())
            .toolbar(.hidden, for: .navigationBar)
            .pocketScreen()
        }
    }

    private func start() {
        nameFocused = false
        session.createPet(named: name)
    }
}

enum PocketButton {
    static let tint = PocketTheme.grape
}
