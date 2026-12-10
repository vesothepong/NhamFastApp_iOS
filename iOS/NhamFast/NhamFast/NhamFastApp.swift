import SwiftUI

@main
struct NhamFastApp: App {
    @StateObject private var store = NhamFastStore()

    var body: some Scene {
        WindowGroup {
            ContentView().environmentObject(store)
        }
    }
}
