import SwiftUI

struct RemoteFoodImage: View {
    let urlString: String?
    let fallbackName: String
    let fallbackEmoji: String

    private var resolvedURL: URL? {
        guard let urlString, !urlString.isEmpty else { return nil }
        if let full = URL(string: urlString), full.scheme != nil { return full }
        return URL(string: urlString, relativeTo: URL(string: "http://localhost:5153"))?.absoluteURL
    }

    private var localAssetName: String? {
        let lower = fallbackName.lowercased()
        if lower.contains("amok") { return "fish_amok" }
        if lower.contains("chicken") { return "grilled_chicken_bowl" }
        if lower.contains("tofu") { return "tofu_bowl" }
        if lower.contains("roll") { return "spring_rolls" }
        if lower.contains("beef") || lower.contains("lok lak") { return "beef_lok_lak" }
        return nil
    }

    var body: some View {
        if let resolvedURL {
            AsyncImage(url: resolvedURL) { phase in
                switch phase {
                case .success(let image):
                    image.resizable().scaledToFill()
                default:
                    fallbackView
                }
            }
        } else {
            fallbackView
        }
    }

    @ViewBuilder
    private var fallbackView: some View {
        if let localAssetName, UIImage(named: localAssetName) != nil {
            Image(localAssetName).resizable().scaledToFill()
        } else {
            ZStack {
                Color.orange.opacity(0.16)
                Text(fallbackEmoji).font(.system(size: 30))
            }
        }
    }
}
