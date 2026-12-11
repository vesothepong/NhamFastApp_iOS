import SwiftUI

private enum NhamFastStyle {
    static let orange = Color(red: 0.84, green: 0.31, blue: 0.17)
    static let cream = Color(red: 0.98, green: 0.96, blue: 0.92)
    static let ink = Color(red: 0.12, green: 0.17, blue: 0.14)
    static let green = Color(red: 0.18, green: 0.46, blue: 0.31)
}

struct ContentView: View {
    @EnvironmentObject private var store: NhamFastStore

    var body: some View {
        TabView {
            DiscoverScreen()
                .tabItem { Label("Explore", systemImage: "fork.knife") }
            CartScreen()
                .tabItem { Label("Basket · \(store.itemCount)", systemImage: "basket") }
            OrdersScreen()
                .tabItem { Label("Orders", systemImage: "receipt") }
            ProfileScreen()
                .tabItem { Label("Profile", systemImage: "person.crop.circle") }
        }
        .tint(NhamFastStyle.orange)
        .alert("NhamFast", isPresented: Binding(
            get: { store.errorMessage != nil },
            set: { if !$0 { store.errorMessage = nil } }
        )) {
            Button("OK", role: .cancel) { store.errorMessage = nil }
        } message: {
            Text(store.errorMessage ?? "Please try again.")
        }
    }
}

struct DiscoverScreen: View {
    @EnvironmentObject private var store: NhamFastStore
    @State private var search = ""

    var body: some View {
        NavigationStack {
            ScrollView {
                VStack(alignment: .leading, spacing: 18) {
                    VStack(alignment: .leading, spacing: 4) {
                        Text("DELIVER TO").font(.caption2.weight(.bold)).foregroundStyle(.secondary)
                        Label("BKK 1, Phnom Penh", systemImage: "mappin.and.ellipse")
                            .font(.subheadline.weight(.semibold))
                    }
                    Text("What sounds\ngood today?")
                        .font(.system(size: 30, weight: .bold, design: .rounded))
                        .foregroundStyle(NhamFastStyle.ink)
                    HStack {
                        Image(systemName: "magnifyingglass").foregroundStyle(.secondary)
                        TextField("Search dishes or restaurants", text: $search)
                            .submitLabel(.search)
                            .onSubmit { Task { await store.loadRestaurants(search: search) } }
                    }
                    .padding(13).background(.white, in: RoundedRectangle(cornerRadius: 14))
                    
                    HStack {
                        VStack(alignment: .leading, spacing: 5) {
                            Text("A little treat, on us").font(.headline)
                            Text("Free delivery on your first order").font(.caption)
                        }
                        Spacer()
                        Text("🍜").font(.system(size: 42))
                    }
                    .padding(16).foregroundStyle(.white)
                    .background(LinearGradient(colors: [NhamFastStyle.orange, Color.orange.opacity(0.8)], startPoint: .topLeading, endPoint: .bottomTrailing), in: RoundedRectangle(cornerRadius: 18))
                    HStack {
                        Text("Popular near you").font(.title3.bold())
                        Spacer()
                        Button("Refresh") { Task { await store.loadRestaurants(search: search) } }
                            .font(.caption.weight(.semibold))
                    }
                    if store.isBusy && store.restaurants.isEmpty {
                        ProgressView().frame(maxWidth: .infinity).padding()
                    } else if store.restaurants.isEmpty {
                        ContentUnavailableView("No restaurants yet", systemImage: "fork.knife", description: Text("Try again after the catalog is loaded."))
                    } else {
                        ForEach(store.restaurants) { restaurant in
                            NavigationLink { RestaurantScreen(restaurant: restaurant) } label: {
                                RestaurantRow(restaurant: restaurant)
                            }
                            .buttonStyle(.plain)
                        }
                    }
                }
                .padding()
            }
            .background(NhamFastStyle.cream.opacity(0.55))
            .navigationTitle("NhamFast")
            .navigationBarTitleDisplayMode(.inline)
            .toolbar {
                ToolbarItem(placement: .topBarTrailing) {
                    NavigationLink { CartScreen() } label: {
                        Image(systemName: "basket").badge(store.itemCount)
                    }
                }
            }
            .task { if store.restaurants.isEmpty { await store.loadRestaurants() } }
        }
    }

    private func category(_ title: String, selected: Bool = false) -> some View {
        Text(title).font(.caption.weight(.semibold))
            .padding(.horizontal, 12).padding(.vertical, 8)
            .foregroundStyle(selected ? NhamFastStyle.green : .secondary)
            .background(selected ? Color.green.opacity(0.12) : Color.gray.opacity(0.1), in: Capsule())
    }
}

private struct RestaurantRow: View {
    let restaurant: Restaurant
    var body: some View {
        HStack(spacing: 12) {
            ZStack {
                RemoteFoodImage(urlString: restaurant.logoUrl ?? restaurant.coverImageUrl, fallbackName: restaurant.name, fallbackEmoji: "🍲")
                    .frame(width: 76, height: 72)
                    .clipShape(RoundedRectangle(cornerRadius: 14))

            }.frame(width: 76, height: 72)
            VStack(alignment: .leading, spacing: 4) {
                Text(restaurant.name).font(.headline).foregroundStyle(NhamFastStyle.ink)
                Text(restaurant.description).font(.caption).foregroundStyle(.secondary).lineLimit(2)
                Text("\(restaurant.district) · 25–35 min · Delivery \(Money.string(restaurant.deliveryFee))")
                    .font(.caption2).foregroundStyle(.secondary)
            }
            Spacer(minLength: 0)
            Image(systemName: "chevron.right").font(.caption.bold()).foregroundStyle(.tertiary)
        }
        .padding(10)
        .background(.white, in: RoundedRectangle(cornerRadius: 17))
    }
}

struct RestaurantScreen: View {
    let restaurant: Restaurant
    @EnvironmentObject private var store: NhamFastStore
    @State private var detail: RestaurantDetail?
    @State private var loading = true

    var body: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 14) {
                ZStack {
                    RemoteFoodImage(urlString: detail?.coverImageUrl ?? restaurant.coverImageUrl, fallbackName: restaurant.name, fallbackEmoji: "🥢")
                        .frame(height: 165)
                        .frame(maxWidth: .infinity)
                        .clipShape(RoundedRectangle(cornerRadius: 22))

                }.frame(height: 165)
                Text(restaurant.name).font(.title2.bold())
                Text(restaurant.description).foregroundStyle(.secondary)
                Label("\(restaurant.district), \(restaurant.city) · Delivery \(Money.string(restaurant.deliveryFee))", systemImage: "clock")
                    .font(.caption).foregroundStyle(.secondary)

                if loading { ProgressView().frame(maxWidth: .infinity).padding() }
                else if let detail {
                    ForEach(detail.categories) { category in
                        VStack(alignment: .leading, spacing: 8) {
                            Text(category.name).font(.title3.bold()).padding(.top, 4)
                            ForEach(category.items) { item in
                                NavigationLink { DishScreen(item: item) } label: { MenuItemRow(item: item) }
                                    .buttonStyle(.plain)
                            }
                        }
                    }
                }
            }.padding()
        }
        .navigationTitle(restaurant.name).navigationBarTitleDisplayMode(.inline)
        .task {
            do { detail = try await store.restaurant(id: restaurant.id) }
            catch { store.errorMessage = error.localizedDescription }
            loading = false
        }
    }
}

private struct MenuItemRow: View {
    let item: MenuItem
    var body: some View {
        HStack(spacing: 12) {
            RemoteFoodImage(urlString: item.imageUrl, fallbackName: item.name, fallbackEmoji: "🍛")
                .frame(width: 58, height: 58)
                .clipShape(RoundedRectangle(cornerRadius: 12))

            VStack(alignment: .leading, spacing: 4) {
                Text(item.name).font(.subheadline.bold()).foregroundStyle(.primary)
                Text(item.description ?? "Made fresh to order").font(.caption).foregroundStyle(.secondary).lineLimit(2)
                Text(Money.string(item.price)).font(.subheadline.weight(.semibold)).foregroundStyle(NhamFastStyle.green)
            }
            Spacer()
            Image(systemName: "plus.circle.fill").font(.title2).foregroundStyle(NhamFastStyle.orange)
        }
        .padding(10).background(.white, in: RoundedRectangle(cornerRadius: 15))
    }
}

struct DishScreen: View {
    let item: MenuItem
    @EnvironmentObject private var store: NhamFastStore
    @State private var quantity = 1
    @State private var note = ""
    @Environment(\.dismiss) private var dismiss

    var body: some View {
        Form {
            Section {
                RemoteFoodImage(urlString: item.imageUrl, fallbackName: item.name, fallbackEmoji: "🍛")
                    .frame(height: 200)
                    .frame(maxWidth: .infinity)
                    .clipShape(RoundedRectangle(cornerRadius: 16))
                    .listRowInsets(EdgeInsets())

                Text(item.name).font(.title2.bold())
                Text(item.description ?? "Prepared fresh in the restaurant kitchen.").foregroundStyle(.secondary)
                Text(Money.string(item.price)).font(.headline).foregroundStyle(NhamFastStyle.green)
            }
            Section("Kitchen note") {
                TextField("For example: mild spice", text: $note, axis: .vertical)
                    .lineLimit(2...4)
            }
            Section("Quantity") {
                Stepper("\(quantity)", value: $quantity, in: 1...20)
            }
            Section {
                Button("Add to basket · \(Money.string(item.price * Decimal(quantity)))") {
                    for _ in 0..<quantity { store.addToCart(item, quantity: quantity) }
                    if store.errorMessage == nil { dismiss() }
                }
                .font(.headline).foregroundStyle(.white).frame(maxWidth: .infinity)
                .listRowBackground(NhamFastStyle.orange)
            }
        }
        .navigationTitle("Dish details").navigationBarTitleDisplayMode(.inline)
    }
}

struct CartScreen: View {
    @EnvironmentObject private var store: NhamFastStore
    var body: some View {
        NavigationStack {
            Group {
                if store.cart.isEmpty {
                    ContentUnavailableView("Your basket is empty", systemImage: "basket", description: Text("Explore restaurants and add a dish to get started."))
                } else {
                    List {
                        if let first = store.cart.first {
                            Section(first.item.name.isEmpty ? "Your basket" : "From one restaurant") {
                                ForEach(store.cart) { line in
                                    HStack {
                                        VStack(alignment: .leading, spacing: 4) {
                                            Text(line.item.name).font(.subheadline.bold())
                                            Text(Money.string(line.item.price)).font(.caption).foregroundStyle(.secondary)
                                        }
                                        Spacer()
                                        Button { store.setQuantity(for: line.id, quantity: line.quantity - 1) } label: { Image(systemName: "minus.circle") }
                                        Text("\(line.quantity)").monospacedDigit().frame(minWidth: 20)
                                        Button { store.setQuantity(for: line.id, quantity: line.quantity + 1) } label: { Image(systemName: "plus.circle") }
                                    }
                                }
                            }
                        }
                        Section {
                            totalRow("Subtotal", amount: store.subtotal)
                            totalRow("Delivery", amount: store.cartDeliveryFee)
                            totalRow("Total", amount: store.cartTotal, strong: true)
                        }
                        Section {
                            NavigationLink { CheckoutScreen() } label: {
                                Text("Continue to checkout").font(.headline).frame(maxWidth: .infinity)
                            }
                        }
                    }
                }
            }
            .navigationTitle("Your basket")
        }
    }

    private func totalRow(_ title: String, amount: Decimal, strong: Bool = false) -> some View {
        HStack { Text(title).fontWeight(strong ? .bold : .regular); Spacer(); Text(Money.string(amount)).fontWeight(strong ? .bold : .regular) }
    }
}

struct CheckoutScreen: View {
    @EnvironmentObject private var store: NhamFastStore
    @State private var selectedAddress: UUID?
    @State private var notes = ""
    @State private var placedOrder: OrderSummary?
    @State private var showingSignIn = false

    var body: some View {
        Form {
            if !store.isSignedIn {
                Section("Your account") {
                    Text("Sign in or create an account before placing an order.").font(.subheadline)
                    Button("Sign in or create account") { showingSignIn = true }
                }
            } else {
                Section("Deliver to") {
                    if store.addresses.isEmpty {
                        NavigationLink("Add a delivery address") { AddAddressScreen() }
                    } else {
                        Picker("Address", selection: $selectedAddress) {
                            ForEach(store.addresses) { address in
                                Text("\(address.label) · \(address.addressLine)").tag(Optional(address.id))
                            }
                        }
                        NavigationLink("Manage addresses") {
                            AddressListScreen()
                        }
                    }
                }
                
                Section("Payment") {
                    Label("Cash on delivery", systemImage: "banknote")
                    Text("Pay the driver when your order arrives.").font(.caption).foregroundStyle(.secondary)
                }
                
                Section("Order note") {
                    TextField("Optional note for the restaurant", text: $notes, axis: .vertical).lineLimit(2...4)
                }
                
                Section("Total") {
                    LabeledContent("Subtotal", value: Money.string(store.subtotal))
                    LabeledContent("Delivery", value: Money.string(store.cartDeliveryFee))
                    LabeledContent("Due on delivery", value: Money.string(store.cartTotal))
                        .font(.headline)
                }

                Section {
                    Button {
                        guard let selectedAddress else { return }
                        Task {
                            do { placedOrder = try await store.placeOrder(addressId: selectedAddress, notes: notes.isEmpty ? nil : notes) }
                            catch { store.errorMessage = error.localizedDescription }
                        }
                    } label: {
                        if store.isBusy { ProgressView() }
                        else { Text("Place order · \(Money.string(store.cartTotal))")
                                .font(.headline)
                                .frame(maxWidth: .infinity)
                        }
                    }
                    .disabled(selectedAddress == nil || store.cart.isEmpty || store.isBusy)
                }
            }
        }
        .navigationTitle("Checkout")
        .task(id: store.isSignedIn) {
            guard store.isSignedIn else { return }
            try? await store.loadAccountData()
            if selectedAddress == nil { selectedAddress = store.addresses.first(where: \.isDefault)?.id ?? store.addresses.first?.id }
        }
        .sheet(isPresented: $showingSignIn) { SignInScreen() }
        .sheet(item: $placedOrder) { OrderStatusScreen(order: $0) }
    }
}
    
struct OrderStatusScreen: View {
    let order: OrderSummary
    @EnvironmentObject private var store: NhamFastStore
    @State private var detail: OrderDetail?

    private let steps = [
        "Pending", "Accepted", "Preparing", "ReadyForPickup",
        "CourierAssigned", "PickedUp", "OutForDelivery", "Delivered"
    ]
    private var currentStatus: String {
        detail?.status ?? order.status
    }
    var body: some View {
        List {
            Section {
                VStack(spacing: 7) {
                    Image(systemName: "checkmark.circle.fill").font(.system(size: 42)).foregroundStyle(NhamFastStyle.green)
                    Text(currentStatus == "Pending" ? "Order received" : currentStatus.displayStatus)
                        .font(.title3.bold())
                    Text("\(order.orderNumber) · \(detail?.paymentMethod == "KHQR" ? "KHQR" : "Cash on delivery")")
                        .font(.caption).foregroundStyle(.secondary)
                }.frame(maxWidth: .infinity).padding(.vertical, 12)
            }
            Section("Order progress") {
                if ["Cancelled", "DeliveryFailed"].contains(currentStatus) {
                    Label(currentStatus.displayStatus, systemImage: "xmark.circle.fill")
                        .foregroundStyle(.red)
                } else {
                    ForEach(steps, id: \.self) { step in
                        Label(step.displayStatus, systemImage: statusSymbol(step))
                            .foregroundStyle(
                                isReached(step) ? NhamFastStyle.green : .secondary
                            )
                    }
                }
            }
            if let detail {
                Section("Items") {
                    ForEach(detail.items) { item in
                        LabeledContent("\(item.quantity) × \(item.itemName)", value: Money.string(item.subtotal))
                    }
                    LabeledContent("Delivery", value: Money.string(detail.deliveryFee))
                    LabeledContent("Total", value: Money.string(detail.totalAmount)).font(.headline)
                }
                Section("Delivery address") { Text("\(detail.addressLabel) · \(detail.addressLine), \(detail.district), \(detail.city)") }
            }
        }
        .navigationTitle("Order status").navigationBarTitleDisplayMode(.inline)
        .task {
            let api = NhamFastAPI()
            while !Task.isCancelled {
                detail = try? await api.order(id: order.id)
                guard !["Delivered", "Cancelled", "DeliveryFailed"].contains(currentStatus) else { break }
                do { try await Task.sleep(nanoseconds: 8_000_000_000) }
                catch { break }
            }
        }
    }

    private func isReached(_ step: String) -> Bool {
        let current = steps.firstIndex(of: currentStatus) ?? 0
        let index = steps.firstIndex(of: step) ?? 0
        return index <= current
    }
    private func statusSymbol(_ step: String) -> String { isReached(step) ? "checkmark.circle.fill" : "circle" }
}

struct OrdersScreen: View {
    @EnvironmentObject private var store: NhamFastStore
    @State private var orderToCancel: OrderSummary?
    @State private var showingCancelConfirmation = false

    var body: some View {
        NavigationStack {
            Group {
                if !store.isSignedIn {
                    ContentUnavailableView(
                        "Sign in to see orders",
                        systemImage: "receipt",
                        description: Text("Your order history will appear here.")
                    )
                } else if store.orders.isEmpty {
                    ContentUnavailableView(
                        "No orders yet",
                        systemImage: "takeoutbag.and.cup.and.straw",
                        description: Text("Your first order is waiting to happen.")
                    )
                } else {
                    List {
                        ForEach(store.orders) { order in
                            NavigationLink {
                                OrderStatusScreen(order: order)
                            } label: {
                                VStack(alignment: .leading, spacing: 5) {
                                    HStack {
                                        Text(order.restaurantName)
                                            .font(.headline)
                                        Spacer()
                                        Text(order.status.displayStatus)
                                            .font(.caption.weight(.semibold))
                                            .foregroundStyle(NhamFastStyle.green)
                                    }

                                    Text(
                                        "\(order.orderNumber) · " +
                                        "\(order.createdAtUtc.formatted(date: .abbreviated, time: .shortened))"
                                    )
                                    .font(.caption)
                                    .foregroundStyle(.secondary)

                                    Text(
                                        Money.string(order.totalAmount) +
                                        " · Cash on delivery"
                                    )
                                    .font(.caption.weight(.medium))
                                }
                                .padding(.vertical, 4)
                            }
                            .swipeActions(
                                edge: .trailing,
                                allowsFullSwipe: false
                            ) {
                                if order.status == "Pending" {
                                    Button("Cancel", role: .destructive) {
                                        orderToCancel = order
                                        showingCancelConfirmation = true
                                    }
                                }
                            }
                        }
                    }
                    .refreshable {
                        await store.refreshOrders()
                    }
                }
            }
            .navigationTitle("My orders")
            .confirmationDialog(
                "Cancel this order?",
                isPresented: $showingCancelConfirmation,
                titleVisibility: .visible
            ) {
                Button("Keep order", role: .cancel) {
                    orderToCancel = nil
                }

                Button("Cancel order", role: .destructive) {
                    guard let order = orderToCancel else { return }

                    Task {
                        do {
                            try await store.cancelOrder(id: order.id)
                        } catch {
                            store.errorMessage = error.localizedDescription
                        }
                        orderToCancel = nil
                    }
                }
            } message: {
                Text("You can cancel only while the restaurant has not accepted the order.")
            }
            .task {
                if store.isSignedIn {
                    await store.refreshOrders()
                }
            }
        }
    }
}

struct RestaurantOrdersScreen: View {
    @EnvironmentObject private var store: NhamFastStore

    var body: some View {
        List {
            if store.restaurantOrders.isEmpty {
                ContentUnavailableView("No incoming orders", systemImage: "tray",
                    description: Text("New customer orders for your restaurant will appear here."))
            } else {
                ForEach(store.restaurantOrders) { order in
                    RestaurantOrderCard(order: order) { status in
                        Task { await store.updateRestaurantOrderStatus(order, to: status) }
                    }
                    .listRowInsets(EdgeInsets(top: 10, leading: 16, bottom: 10, trailing: 16))
                }
            }
        }
        .navigationTitle("Restaurant orders")
        .refreshable { await store.refreshRestaurantOrders() }
        .task { await store.refreshRestaurantOrders() }
    }
}

private struct RestaurantOrderCard: View {
    let order: RestaurantOrder
    let onChangeStatus: (String) -> Void

    private var nextStep: (title: String, status: String)? {
        switch order.status {
        case "Pending": ("Accept order", "Accepted")
        case "Accepted": ("Start preparing", "Preparing")
        case "Preparing": ("Mark ready for courier", "ReadyForPickup")
        default: nil
        }
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            HStack(alignment: .top) {
                VStack(alignment: .leading, spacing: 3) {
                    Text(order.orderNumber).font(.headline)
                    Text(order.restaurantName).font(.caption).foregroundStyle(.secondary)
                }
                Spacer()
                Text(order.status.displayStatus)
                    .font(.caption.weight(.semibold))
                    .foregroundStyle(NhamFastStyle.green)
            }
            Text("\(order.createdAtUtc.formatted(date: .abbreviated, time: .shortened)) · \(order.customerName)")
                .font(.caption)
            ForEach(order.items) { item in
                HStack {
                    Text("\(item.quantity) × \(item.itemName)")
                    Spacer()
                    Text(Money.string(item.subtotal)).foregroundStyle(.secondary)
                }
                .font(.subheadline)
            }
            VStack(alignment: .leading, spacing: 2) {
                Text("Deliver to \(order.recipientName) · \(order.phoneNumber)").font(.caption.weight(.medium))
                Text("\(order.addressLine), \(order.district), \(order.city)")
                    .font(.caption).foregroundStyle(.secondary)
            }
            if let notes = order.notes, !notes.isEmpty {
                Text("Note: \(notes)").font(.caption).foregroundStyle(.secondary)
            }
            HStack {
                Text("Total · \(Money.string(order.totalAmount))").font(.subheadline.bold())
                Spacer()
                if let nextStep {
                    Button(nextStep.title) { onChangeStatus(nextStep.status) }
                        .buttonStyle(.borderedProminent)
                        .tint(NhamFastStyle.orange)
                }
                if order.status == "Pending" || order.status == "Accepted" {
                    Menu {
                        Button("Reject order", role: .destructive) { onChangeStatus("Cancelled") }
                    } label: {
                        Image(systemName: "ellipsis.circle")
                    }
                }
            }
        }
        .padding(12)
        .background(.background, in: RoundedRectangle(cornerRadius: 14))
        .overlay(RoundedRectangle(cornerRadius: 14).stroke(.quaternary, lineWidth: 1))
    }
}

struct ProfileScreen: View {
    @EnvironmentObject private var store: NhamFastStore
    @State private var showSignIn = false
    @State private var confirmDelete = false

    var body: some View {
        NavigationStack {
            List {
                if let profile = store.profile, store.isSignedIn {
                    Section {
                        VStack(spacing: 5) {
                            Image(systemName: "person.crop.circle.fill").font(.system(size: 52)).foregroundStyle(NhamFastStyle.orange)
                            Text(profile.fullName).font(.headline)
                            Text(profile.email ?? "").font(.caption).foregroundStyle(.secondary)
                        }.frame(maxWidth: .infinity).padding(.vertical, 12)
                    }
                    Section("Your account") {
                        NavigationLink("Edit profile") {
                            EditProfileScreen(profile: profile)
                        }
                        NavigationLink("Saved addresses") { AddressListScreen() }
                        NavigationLink("My orders") { OrdersScreen() }
                        Label("Cash on delivery", systemImage: "banknote")
                        Label("Privacy & account", systemImage: "hand.raised")
                    }
                    if !store.staffRestaurants.isEmpty {
                        Section("Restaurant tools") {
                            NavigationLink("Manage incoming orders") {
                                RestaurantOrdersScreen()
                            }
                        }
                    }
                    Section {
                        Button("Sign out", role: .destructive) { store.signOut() }
                        Button("Delete account", role: .destructive) { confirmDelete = true }
                    }
                } else {
                    Section {
                        ContentUnavailableView("Welcome to NhamFast", systemImage: "person.crop.circle", description: Text("Sign in to save addresses and keep track of orders."))
                        Button("Sign in or create account") { showSignIn = true }
                    }
                }
            }
            .navigationTitle("Your account")
            .sheet(isPresented: $showSignIn) { SignInScreen() }
            .confirmationDialog("Delete your account?", isPresented: $confirmDelete, titleVisibility: .visible) {
                Button("Delete account", role: .destructive) {
                    Task { do { try await store.deleteAccount() } catch { store.errorMessage = error.localizedDescription } }
                }
            } message: {
                Text("Your profile and saved address details will be removed. Existing order records are retained with your personal details cleared.")
            }
            .task { if store.isSignedIn && store.profile == nil { try? await store.loadAccountData() } }
        }
    }
}

struct EditProfileScreen: View {
    @EnvironmentObject private var store: NhamFastStore
    @Environment(\.dismiss) private var dismiss

    @State private var fullName: String
    @State private var phoneNumber: String
    @State private var localError: String?

    init(profile: UserProfile) {
        _fullName = State(initialValue: profile.fullName)
        _phoneNumber = State(initialValue: profile.phoneNumber ?? "")
    }

    var body: some View {
        Form {
            Section("Your details") {
                TextField("Full name", text: $fullName)
                    .textContentType(.name)

                TextField("Phone number", text: $phoneNumber)
                    .keyboardType(.phonePad)
                    .textContentType(.telephoneNumber)
            }

            if let localError {
                Text(localError)
                    .foregroundStyle(.red)
            }

            Section {
                Button("Save changes") {
                    Task {
                        do {
                            try await store.updateProfile(
                                fullName: fullName,
                                phoneNumber: phoneNumber.isEmpty ? nil : phoneNumber
                            )
                            dismiss()
                        } catch {
                            localError = error.localizedDescription
                        }
                    }
                }
                .disabled(
                    store.isBusy ||
                    fullName.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
                )

                if store.isBusy {
                    ProgressView()
                        .frame(maxWidth: .infinity)
                }
            }
        }
        .navigationTitle("Edit profile")
        .navigationBarTitleDisplayMode(.inline)
    }
}

struct SignInScreen: View {
    @EnvironmentObject private var store: NhamFastStore
    @Environment(\.dismiss) private var dismiss
    @State private var isCreatingAccount = false
    @State private var fullName = ""
    @State private var phone = ""
    @State private var email = ""
    @State private var password = ""
    @State private var localError: String?

    var body: some View {
        NavigationStack {
            Form {
                if isCreatingAccount {
                    Section("Your details") {
                        TextField("Full name", text: $fullName).textContentType(.name)
                        TextField("Phone number", text: $phone).keyboardType(.phonePad).textContentType(.telephoneNumber)
                    }
                }
                Section("Sign in") {
                    TextField("Email", text: $email).keyboardType(.emailAddress).textInputAutocapitalization(.never).autocorrectionDisabled().textContentType(.emailAddress)

                    SecureField("Password", text: $password)
                        .textInputAutocapitalization(.never)
                        .autocorrectionDisabled()

                    if isCreatingAccount {
                        Text("Use at least 8 characters, including a lowercase letter and a number.")
                            .font(.caption)
                            .foregroundStyle(.secondary)
                    }
                    Text("Use at least 8 characters, including a lowercase letter and a number.")
                        .font(.caption)
                        .foregroundStyle(.secondary)

                }
                if let localError { Text(localError).foregroundStyle(.red) }
                Section {
                    Button(isCreatingAccount ? "Create account" : "Sign in") {
                        Task {
                            do {
                                if isCreatingAccount {
                                    try await store.register(fullName: fullName, email: email, phone: phone.isEmpty ? nil : phone, password: password)
                                } else {
                                    try await store.signIn(email: email, password: password)
                                    if store.profile?.fullName.isEmpty == true {
                                        store.errorMessage = "Please finish your profile in Account settings."
                                    }
                                }
                                dismiss()
                            } catch { localError = error.localizedDescription }
                        }
                    }
                    .disabled(store.isBusy || email.isEmpty || password.isEmpty || (isCreatingAccount && fullName.isEmpty))
                    .frame(maxWidth: .infinity)
                    if store.isBusy { ProgressView().frame(maxWidth: .infinity) }
                }
                Section {
                    Button(isCreatingAccount ? "I already have an account" : "Create a new account") {
                        isCreatingAccount.toggle(); localError = nil
                    }
                    .frame(maxWidth: .infinity)
                }
            }
            .navigationTitle(isCreatingAccount ? "Create account" : "Welcome back")
            .navigationBarTitleDisplayMode(.inline)
            .toolbar { ToolbarItem(placement: .topBarTrailing) { Button("Close") { dismiss() } } }
        }
    }
}

struct AddressListScreen: View {
    @EnvironmentObject private var store: NhamFastStore
    @State private var showingEditor = false
    @State private var selectedAddress: DeliveryAddress?

    var body: some View {
        List {
            ForEach(store.addresses) { address in
                VStack(alignment: .leading, spacing: 8) {
                    HStack {
                        Text(address.label)
                            .font(.headline)

                        if address.isDefault {
                            Text("Default")
                                .font(.caption)
                                .foregroundStyle(NhamFastStyle.green)
                        }
                    }

                    Text(address.oneLine)
                        .font(.subheadline)

                    Text("For \(address.recipientName) · \(address.phoneNumber)")
                        .font(.caption)
                        .foregroundStyle(.secondary)

                    Button("Edit address") {
                        selectedAddress = address
                        showingEditor = true
                    }
                }
                .padding(.vertical, 4)
                .swipeActions {
                    Button("Delete", role: .destructive) {
                        Task {
                            do {
                                try await store.deleteAddress(id: address.id)
                            } catch {
                                store.errorMessage = error.localizedDescription
                            }
                        }
                    }
                }
            }

            Button("Add a delivery address") {
                selectedAddress = nil
                showingEditor = true
            }
        }
        .navigationTitle("Saved addresses")
        .sheet(
            isPresented: $showingEditor,
            onDismiss: { selectedAddress = nil }
        ) {
            NavigationStack {
                AddAddressScreen(address: selectedAddress)
            }
        }
        .task {
            if store.isSignedIn {
                try? await store.loadAccountData()
            }
        }
    }
}

struct AddAddressScreen: View {
    @EnvironmentObject private var store: NhamFastStore
    @Environment(\.dismiss) private var dismiss

    private let address: DeliveryAddress?

    @State private var label: String
    @State private var recipient: String
    @State private var phone: String
    @State private var street: String
    @State private var district: String
    @State private var city: String
    @State private var isDefault: Bool
    @State private var localError: String?

    init(address: DeliveryAddress? = nil) {
        self.address = address
        _label = State(initialValue: address?.label ?? "Home")
        _recipient = State(initialValue: address?.recipientName ?? "")
        _phone = State(initialValue: address?.phoneNumber ?? "")
        _street = State(initialValue: address?.addressLine ?? "")
        _district = State(initialValue: address?.district ?? "")
        _city = State(initialValue: address?.city ?? "Phnom Penh")
        _isDefault = State(initialValue: address?.isDefault ?? true)
    }

    var body: some View {
        Form {
            Section("Address label") {
                TextField("Home, Work…", text: $label)
                Toggle("Make this my default", isOn: $isDefault)
            }

            Section("Delivery details") {
                TextField("Recipient name", text: $recipient)
                    .textContentType(.name)

                TextField("Phone number", text: $phone)
                    .keyboardType(.phonePad)

                TextField("Street address", text: $street)
                TextField("District", text: $district)
                TextField("City", text: $city)
            }

            if let localError {
                Text(localError)
                    .foregroundStyle(.red)
            }

            Section {
                Button(address == nil ? "Save address" : "Save changes") {
                    Task {
                        let request = AddressRequest(
                            label: label,
                            recipientName: recipient,
                            phoneNumber: phone,
                            addressLine: street,
                            district: district,
                            city: city,
                            isDefault: isDefault
                        )

                        do {
                            if let address {
                                try await store.updateAddress(
                                    id: address.id,
                                    request: request
                                )
                            } else {
                                try await store.addAddress(request)
                            }

                            dismiss()
                        } catch {
                            localError = error.localizedDescription
                        }
                    }
                }
                .disabled(
                    label.isEmpty ||
                    recipient.isEmpty ||
                    phone.isEmpty ||
                    street.isEmpty ||
                    district.isEmpty ||
                    city.isEmpty
                )
            }
        }
        .navigationTitle(address == nil ? "Add address" : "Edit address")
        .navigationBarTitleDisplayMode(.inline)
    }
}

private extension String {
    var displayStatus: String {
        switch self {
        case "Pending": "Order placed"
        case "ReadyForPickup": "Ready for courier"
        case "CourierAssigned": "Courier assigned"
        case "PickedUp": "Picked up"
        case "OutForDelivery": "On the way"
        case "DeliveryFailed": "Delivery issue"
        default: self
        }
    }
}
#Preview {
    ContentView()
        .environmentObject(NhamFastStore())
}
