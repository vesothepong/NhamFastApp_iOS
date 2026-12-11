import Foundation
import Combine
import SwiftUI

@MainActor
final class NhamFastStore: ObservableObject {
    @Published private(set) var restaurants: [Restaurant] = []
    @Published private(set) var deliveryFees: [UUID: Decimal] = [:]
    @Published private(set) var cart: [CartLine] = []
    @Published private(set) var profile: UserProfile?
    @Published private(set) var addresses: [DeliveryAddress] = []
    @Published private(set) var orders: [OrderSummary] = []
    @Published private(set) var staffRestaurants: [RestaurantStaffRestaurant] = []
    @Published private(set) var restaurantOrders: [RestaurantOrder] = []
    @Published private(set) var isSignedIn: Bool
    @Published var isBusy = false
    @Published var errorMessage: String?

    private let api = NhamFastAPI()

    init() {
        isSignedIn = TokenVault().load() != nil
    }

    var itemCount: Int {
        cart.reduce(0) { $0 + $1.quantity }
    }

    var subtotal: Decimal {
        cart.reduce(0) { $0 + $1.subtotal }
    }

    var cartDeliveryFee: Decimal {
        guard let restaurantId = cart.first?.item.restaurantId else {
            return 0
        }

        return deliveryFees[restaurantId] ?? 0
    }

    var cartTotal: Decimal {
        subtotal + cartDeliveryFee
    }

    func loadRestaurants(search: String = "") async {
        isBusy = true
        defer { isBusy = false }

        do {
            restaurants = try await api.restaurants(search: search)

            for restaurant in restaurants {
                deliveryFees[restaurant.id] = restaurant.deliveryFee
            }

            errorMessage = nil
        } catch {
            errorMessage = error.localizedDescription
        }
    }

    func restaurant(id: UUID) async throws -> RestaurantDetail {
        let detail = try await api.restaurant(id: id)
        deliveryFees[detail.id] = detail.deliveryFee
        return detail
    }

    func addToCart(_ item: MenuItem, quantity: Int = 1) {
        guard (1...20).contains(quantity) else {
            errorMessage = "You can order between 1 and 20 of a dish."
            return
        }

        if cart.contains(where: { $0.item.restaurantId != item.restaurantId }) {
            errorMessage = "A basket can include dishes from one restaurant. Clear it before choosing another."
            return
        }

        if let index = cart.firstIndex(where: { $0.item.id == item.id }) {
            let combinedQuantity = cart[index].quantity + quantity

            guard combinedQuantity <= 20 else {
                errorMessage = "You can order up to 20 of each dish."
                return
            }

            cart[index].quantity = combinedQuantity
        } else {
            cart.append(CartLine(item: item, quantity: quantity))
        }

        errorMessage = nil
    }

    func setQuantity(for itemId: UUID, quantity: Int) {
        guard let index = cart.firstIndex(where: { $0.item.id == itemId }) else {
            return
        }

        if quantity <= 0 {
            cart.remove(at: index)
        } else {
            cart[index].quantity = min(quantity, 20)
        }
    }

    func signIn(email: String, password: String) async throws {
        isBusy = true
        defer { isBusy = false }

        try await api.login(
            email: email.trimmingCharacters(in: .whitespacesAndNewlines),
            password: password
        )

        isSignedIn = true
        try await loadAccountData()
    }

    func register(
        fullName: String,
        email: String,
        phone: String?,
        password: String
    ) async throws {
        isBusy = true
        defer { isBusy = false }

        let normalizedEmail = email.trimmingCharacters(in: .whitespacesAndNewlines)

        try await api.register(email: normalizedEmail, password: password)
        try await api.login(email: normalizedEmail, password: password)

        isSignedIn = true
        profile = try await api.updateProfile(
            fullName: fullName,
            phoneNumber: phone
        )
        addresses = try await api.addresses()
    }

    func loadAccountData() async throws {
        profile = try await api.profile()
        addresses = try await api.addresses()
        orders = try await api.orders()
        staffRestaurants = try await api.staffRestaurants()
        restaurantOrders = try await api.staffOrders()
    }

    func updateProfile(
        fullName: String,
        phoneNumber: String?
    ) async throws {
        let cleanedName = fullName.trimmingCharacters(in: .whitespacesAndNewlines)

        guard !cleanedName.isEmpty else {
            throw APIError.server("Enter your name.")
        }

        let cleanedPhone = phoneNumber?
            .trimmingCharacters(in: .whitespacesAndNewlines)

        isBusy = true
        defer { isBusy = false }

        profile = try await api.updateProfile(
            fullName: cleanedName,
            phoneNumber: cleanedPhone?.isEmpty == true ? nil : cleanedPhone
        )
    }

    func refreshRestaurantOrders() async {
        do {
            restaurantOrders = try await api.staffOrders()
            errorMessage = nil
        } catch {
            errorMessage = error.localizedDescription
        }
    }

    func updateRestaurantOrderStatus(
        _ order: RestaurantOrder,
        to status: String
    ) async {
        do {
            let updated = try await api.updateStaffOrderStatus(
                id: order.id,
                status: status
            )

            if let index = restaurantOrders.firstIndex(
                where: { $0.id == updated.id }
            ) {
                restaurantOrders[index] = updated
            }

            errorMessage = nil
        } catch {
            errorMessage = error.localizedDescription
        }
    }

    func addAddress(_ request: AddressRequest) async throws {
        _ = try await api.addAddress(request)
        addresses = try await api.addresses()
    }

    func updateAddress(
        id: UUID,
        request: AddressRequest
    ) async throws {
        _ = try await api.updateAddress(id: id, request: request)
        addresses = try await api.addresses()
    }

    func deleteAddress(id: UUID) async throws {
        try await api.deleteAddress(id: id)
        addresses.removeAll { $0.id == id }
    }

    func refreshOrders() async {
        do {
            orders = try await api.orders()
            errorMessage = nil
        } catch {
            errorMessage = error.localizedDescription
        }
    }

    func cancelOrder(id: UUID) async throws {
        try await api.cancelOrder(id: id)
        orders = try await api.orders()
    }

    func placeOrder(
        addressId: UUID,
        notes: String?
    ) async throws -> OrderSummary {
        guard !cart.isEmpty else {
            throw APIError.server("Add a dish before checking out.")
        }

        isBusy = true
        defer { isBusy = false }

        let created = try await api.createOrder(
            addressId: addressId,
            items: cart,
            notes: notes
        )

        cart.removeAll()
        orders.insert(created, at: 0)
        return created
    }

    func signOut() {
        NhamFastAPI().logout()
        isSignedIn = false
        profile = nil
        addresses = []
        orders = []
        staffRestaurants = []
        restaurantOrders = []
    }

    func deleteAccount() async throws {
        try await api.deleteAccount()
        signOut()
    }
}
