import AppKit
import SwiftUI

/// Which links from the config may be opened in the browser: only absolute https links.
enum SafeLink {
    static func isOpenable(_ url: URL) -> Bool {
        url.scheme?.lowercased() == "https" && !(url.host ?? "").isEmpty
    }

    static func open(_ url: URL) {
        guard isOpenable(url) else { return }
        NSWorkspace.shared.open(url)
    }
}

/// The foot of the settings, as in the Nida integration and the Windows app: "Support the developer" in Nida's gold,
/// with the name and version under it. The click is handed up, so the confirmation can cover the whole card.
struct DonateFooter: View {
    let support: AppConfig.Support
    let l: Localizing
    let nameAndVersion: String
    let onDonate: () -> Void

    var body: some View {
        VStack(spacing: 6) {
            if SafeLink.isOpenable(support.donateUrl) {
                Button(action: onDonate) {
                    Label(l.t("donate.button"), systemImage: "heart")
                }
                .buttonStyle(GoldOutlineButtonStyle())
            }
            Text(nameAndVersion).font(.caption2).foregroundStyle(.secondary)
        }
        .frame(maxWidth: .infinity)
        .padding(.top, 16)
    }
}

/// First explains that PayPal opens in the browser; only Continue opens the donate page.
struct DonateConfirmation: View {
    let support: AppConfig.Support
    let l: Localizing
    let onClose: () -> Void

    var body: some View {
        ZStack {
            Color.black.opacity(0.35)
                .onTapGesture(perform: onClose)
            VStack(alignment: .leading, spacing: 0) {
                Text(l.t("donate.button")).font(.headline).padding(12)
                Divider()
                VStack(alignment: .leading, spacing: 10) {
                    Text(l.t("donate.redirect")).font(.callout)
                    Text(l.t("donate.note")).font(.caption).foregroundStyle(.secondary)
                }
                .fixedSize(horizontal: false, vertical: true)
                .padding(12)
                Divider()
                // One row when it fits; otherwise Contact me goes on its own row.
                ViewThatFits(in: .horizontal) {
                    HStack(spacing: 8) {
                        answers
                        Spacer(minLength: 0)
                        contact
                    }
                    VStack(alignment: .leading, spacing: 8) {
                        HStack(spacing: 8) { answers }
                        contact
                    }
                }
                .padding(12)
            }
            .background(RoundedRectangle(cornerRadius: 12).fill(Color(nsColor: .windowBackgroundColor)))
            .padding(.horizontal, 4)
        }
    }
}

private extension DonateConfirmation {
    @ViewBuilder var answers: some View {
        Button(l.t("donate.continue")) {
            SafeLink.open(support.donateUrl)
            onClose()
        }
        .buttonStyle(GoldFilledButtonStyle())
        Button(l.t("action.cancel"), action: onClose)
            .buttonStyle(GoldOutlineButtonStyle())
            .keyboardShortcut(.cancelAction)
    }

    @ViewBuilder var contact: some View {
        if SafeLink.isOpenable(support.contactUrl) {
            Button { SafeLink.open(support.contactUrl) } label: {
                Label(l.t("donate.contact"), systemImage: "envelope")
            }
            .buttonStyle(GoldOutlineButtonStyle())
        }
    }
}

/// A gold outline with the normal text colour, so it stays readable on light and dark backgrounds.
struct GoldOutlineButtonStyle: ButtonStyle {
    func makeBody(configuration: Configuration) -> some View {
        configuration.label
            .font(.callout)
            .lineLimit(1)
            .fixedSize()
            .labelStyle(GoldIconLabelStyle())
            .padding(.horizontal, 10).padding(.vertical, 5)
            .background(RoundedRectangle(cornerRadius: 7)
                .fill(MenuBarRenderer.goldColor.opacity(configuration.isPressed ? 0.25 : 0)))
            .overlay(RoundedRectangle(cornerRadius: 7).stroke(MenuBarRenderer.goldColor, lineWidth: 1))
            .contentShape(Rectangle())
    }
}

/// Gold with its dark ink, for the one action that leaves the app.
struct GoldFilledButtonStyle: ButtonStyle {
    func makeBody(configuration: Configuration) -> some View {
        configuration.label
            .font(.callout)
            .lineLimit(1)
            .fixedSize()
            .foregroundStyle(Color(nsColor: MenuBarRenderer.goldInk))
            .padding(.horizontal, 10).padding(.vertical, 5)
            .background(RoundedRectangle(cornerRadius: 7)
                .fill(MenuBarRenderer.goldColor.opacity(configuration.isPressed ? 0.8 : 1)))
            .contentShape(Rectangle())
    }
}

/// The icon in gold, the text in the normal colour.
private struct GoldIconLabelStyle: LabelStyle {
    func makeBody(configuration: Configuration) -> some View {
        HStack(spacing: 6) {
            configuration.icon.foregroundStyle(MenuBarRenderer.goldColor)
            configuration.title
        }
    }
}
