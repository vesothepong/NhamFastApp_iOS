import Foundation

enum APIError: LocalizedError {
    case invalidURL
    case invalidResponse
    case server(String)

    var errorDescription: String? {
        switch self {
        case .invalidURL: return "The API address is invalid."
        case .invalidResponse: return "The server returned an unexpected response."
        case .server(let message): return message
        }
    }
}

final class NhamFastAPI {
    // iOS Simulator can reach the Mac through localhost. For a physical iPhone, use your Mac's LAN IP.
    private let baseURL = URL(string: "http://localhost:5153")!
    private let session = URLSession.shared
    private let vault = TokenVault()
    private let decoder: JSONDecoder = {
        let decoder = JSONDecoder()
        decoder.keyDecodingStrategy = .convertFromSnakeCase
        decoder.dateDecodingStrategy = .custom { decoder in
            let container = try decoder.singleValueContainer()
            let value = try container.decode(String.self)
            let formatter = ISO8601DateFormatter()
            formatter.formatOptions = [.withInternetDateTime, .withFractionalSeconds]
            if let date = formatter.date(from: value) { return date }
            formatter.formatOptions = [.withInternetDateTime]
            if let date = formatter.date(from: value) { return date }
            throw DecodingError.dataCorruptedError(in: container, debugDescription: "Invalid ISO date: \(value)")
        }
        return decoder
    }()

    func register(email: String, password: String) async throws {
        let request = IdentityRegisterRequest(email: email, password: password)
        try await sendVoid("/api/auth/register", method: "POST", body: request, requiresAuth: false)
    }

    func login(email: String, password: String) async throws {
        let request = IdentityLoginRequest(email: email, password: password)
        let tokens: IdentityTokenResponse = try await send("/api/auth/login", method: "POST", body: request, requiresAuth: false)
        try vault.save(tokens)
    }

    func logout() { vault.clear() }

    func refreshSession() async throws {
        guard let current = vault.load() else { throw APIError.server("Sign in again to continue.") }
        let tokens: IdentityTokenResponse = try await send("/api/auth/refresh", method: "POST",
            body: RefreshRequest(refreshToken: current.refreshToken), requiresAuth: false)
        try vault.save(tokens)
    }

    func updateProfile(fullName: String, phoneNumber: String?) async throws -> UserProfile {
        try await send("/api/me", method: "PUT", body: UpdateProfileRequest(fullName: fullName, phoneNumber: phoneNumber))
    }

    func profile() async throws -> UserProfile { try await send("/api/me") }

    func deleteAccount() async throws {
        try await sendVoid("/api/me", method: "DELETE")
        vault.clear()
    }

    func restaurants(search: String = "") async throws -> [Restaurant] {
        var path = "/api/restaurants"
        if !search.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty {
            var components = URLComponents(string: path)!
            components.queryItems = [URLQueryItem(name: "q", value: search)]
            path = components.string!
        }
        return try await send(path)
    }

    func restaurant(id: UUID) async throws -> RestaurantDetail {
        try await send("/api/restaurants/\(id.uuidString)")
    }

    func addresses() async throws -> [DeliveryAddress] { try await send("/api/addresses") }

    func addAddress(_ request: AddressRequest) async throws -> DeliveryAddress {
        try await send("/api/addresses", method: "POST", body: request)
    }
    func updateAddress(id: UUID, request: AddressRequest) async throws -> DeliveryAddress {
        try await send(
            "/api/addresses/\(id.uuidString)",
            method: "PUT",
            body: request
        )
    }

    func deleteAddress(id: UUID) async throws {
        try await sendVoid(
            "/api/addresses/\(id.uuidString)",
            method: "DELETE"
        )
    }

    func orders() async throws -> [OrderSummary] { try await send("/api/orders") }

    func staffRestaurants() async throws -> [RestaurantStaffRestaurant] {
        try await send("/api/staff/restaurants")
    }

    func managedRestaurants() async throws -> [RestaurantStaffRestaurant] {
        try await send("/api/manager/restaurants")
    }

    func managedCatalog(restaurantId: UUID) async throws -> ManagedRestaurantCatalog {
        try await send("/api/manager/restaurants/\(restaurantId.uuidString)/catalog")
    }

    func setRestaurantAvailability(restaurantId: UUID, isOpen: Bool) async throws {
        try await sendVoid("/api/manager/restaurants/\(restaurantId.uuidString)/availability",
            method: "PUT", body: SetRestaurantAvailabilityRequest(isOpen: isOpen))
    }

    func createMenuCategory(restaurantId: UUID, request: MenuCategoryRequest) async throws {
        try await sendVoid("/api/manager/restaurants/\(restaurantId.uuidString)/categories",
            method: "POST", body: request)
    }

    func updateMenuCategory(restaurantId: UUID, categoryId: UUID,
        request: MenuCategoryRequest) async throws {
        try await sendVoid("/api/manager/restaurants/\(restaurantId.uuidString)/categories/\(categoryId.uuidString)",
            method: "PUT", body: request)
    }

    func archiveMenuCategory(restaurantId: UUID, categoryId: UUID) async throws {
        try await sendVoid("/api/manager/restaurants/\(restaurantId.uuidString)/categories/\(categoryId.uuidString)",
            method: "DELETE")
    }

    func createManagedMenuItem(restaurantId: UUID, categoryId: UUID,
        request: ManagerMenuItemRequest) async throws {
        try await sendVoid("/api/manager/restaurants/\(restaurantId.uuidString)/categories/\(categoryId.uuidString)/items",
            method: "POST", body: request)
    }

    func updateManagedMenuItem(restaurantId: UUID, itemId: UUID,
        request: ManagerMenuItemRequest) async throws {
        try await sendVoid("/api/manager/restaurants/\(restaurantId.uuidString)/items/\(itemId.uuidString)",
            method: "PUT", body: request)
    }

    func archiveManagedMenuItem(restaurantId: UUID, itemId: UUID) async throws {
        try await sendVoid("/api/manager/restaurants/\(restaurantId.uuidString)/items/\(itemId.uuidString)",
            method: "DELETE")
    }

    func staffOrders() async throws -> [RestaurantOrder] {
        try await send("/api/staff/orders")
    }

    func applyForCourier(vehicleType: String, vehiclePlate: String?) async throws {
        try await sendVoid("/api/courier/application", method: "POST",
            body: CourierApplicationRequest(vehicleType: vehicleType, vehiclePlate: vehiclePlate))
    }

    func courierProfile() async throws -> CourierProfile {
        try await send("/api/courier/profile")
    }

    func setCourierAvailability(_ isAvailable: Bool) async throws -> CourierProfile {
        try await send("/api/courier/availability", method: "PUT",
            body: CourierAvailabilityRequest(isAvailable: isAvailable))
    }

    func courierAssignments() async throws -> [CourierAssignment] {
        try await send("/api/courier/assignments")
    }

    func respondToCourierAssignment(id: UUID, accept: Bool) async throws {
        let action = accept ? "accept" : "decline"
        try await sendVoid("/api/courier/assignments/\(id.uuidString)/\(action)", method: "POST")
    }

    func pickUpDelivery(assignmentId: UUID) async throws {
        try await sendVoid("/api/courier/assignments/\(assignmentId.uuidString)/pickup", method: "POST")
    }

    func updateCourierLocation(deliveryJobId: UUID, latitude: Double,
        longitude: Double, accuracyMeters: Double?) async throws {
        try await sendVoid("/api/courier/jobs/\(deliveryJobId.uuidString)/location",
            method: "PUT", body: CourierLocationRequest(latitude: latitude,
                longitude: longitude, accuracyMeters: accuracyMeters))
    }

    func completeDelivery(assignmentId: UUID, code: String) async throws {
        try await sendVoid("/api/courier/assignments/\(assignmentId.uuidString)/complete",
            method: "POST", body: DeliveryCodeRequest(code: code))
    }

    func adminCouriers() async throws -> [AdminCourierProfile] {
        try await send("/api/admin/couriers")
    }

    func updateCourierStatus(userId: UUID, status: String) async throws {
        try await sendVoid("/api/admin/couriers/\(userId.uuidString)/status",
            method: "PUT", body: UpdateCourierStatusRequest(status: status))
    }

    func adminDispatchBoard() async throws -> AdminDispatchBoard {
        try await send("/api/admin/dispatch")
    }

    func assignCourier(deliveryJobId: UUID, courierUserId: UUID) async throws {
        try await sendVoid("/api/admin/delivery-jobs/\(deliveryJobId.uuidString)/assign",
            method: "POST", body: AssignCourierRequest(courierUserId: courierUserId))
    }

    func assignRestaurantMember(restaurantId: UUID, email: String, role: String) async throws {
        try await sendVoid("/api/admin/restaurants/\(restaurantId.uuidString)/staff",
            method: "POST", body: AssignRestaurantMemberRequest(email: email, role: role))
    }

    func updateStaffOrderStatus(id: UUID, status: String) async throws -> RestaurantOrder {
        try await send("/api/staff/orders/\(id.uuidString)/status", method: "PUT",
            body: StaffOrderStatusRequest(status: status))
    }

    func order(id: UUID) async throws -> OrderDetail { try await send("/api/orders/\(id.uuidString)") }
    func cancelOrder(id: UUID) async throws {
        try await sendVoid(
            "/api/orders/\(id.uuidString)/cancel",
            method: "POST"
        )
    }
    func createOrder(addressId: UUID, items: [CartLine], notes: String?) async throws -> OrderSummary {
        let body = CreateOrderRequest(addressId: addressId,
            items: items.map { CreateOrderLine(menuItemId: $0.item.id, quantity: $0.quantity) },
            notes: notes)
        return try await send("/api/orders", method: "POST", body: body)
    }

    private func send<Response: Decodable, Body: Encodable>(_ path: String,
        method: String = "GET", body: Body?, requiresAuth: Bool = true) async throws -> Response {
        let data = try await perform(path, method: method, body: body, requiresAuth: requiresAuth)
        do { return try decoder.decode(Response.self, from: data) }
        catch { throw APIError.server("The server response could not be read.") }
    }

    private func send<Response: Decodable>(_ path: String) async throws -> Response {
        try await send(path, method: "GET", body: Optional<EmptyRequest>.none)
    }

    private func sendVoid(_ path: String, method: String,
        requiresAuth: Bool = true) async throws {
        _ = try await perform(path, method: method, body: Optional<EmptyRequest>.none,
            requiresAuth: requiresAuth)
    }

    private func sendVoid<Body: Encodable>(_ path: String, method: String,
        body: Body, requiresAuth: Bool = true) async throws {
        _ = try await perform(path, method: method, body: body, requiresAuth: requiresAuth)
    }

    private func perform<Body: Encodable>(_ path: String, method: String,
        body: Body?, requiresAuth: Bool, mayRefresh: Bool = true) async throws -> Data {
        guard let url = URL(string: path, relativeTo: baseURL)?.absoluteURL else { throw APIError.invalidURL }
        var request = URLRequest(url: url)
        request.httpMethod = method
        request.setValue("application/json", forHTTPHeaderField: "Accept")
        if let body {
            request.setValue("application/json", forHTTPHeaderField: "Content-Type")
            request.httpBody = try JSONEncoder().encode(body)
        }
        if requiresAuth, let tokens = vault.load() {
            request.setValue("Bearer \(tokens.accessToken)", forHTTPHeaderField: "Authorization")
        }

        let (data, response) = try await session.data(for: request)
        guard let http = response as? HTTPURLResponse else { throw APIError.invalidResponse }
        if http.statusCode == 401, requiresAuth, mayRefresh,
           let oldTokens = vault.load(), await refresh(using: oldTokens.refreshToken) {
            return try await perform(path, method: method, body: body,
                requiresAuth: requiresAuth, mayRefresh: false)
        }
        guard (200..<300).contains(http.statusCode) else {
            throw APIError.server(
                errorMessage(from: data, statusCode: http.statusCode)
            )
        }
        return data
    }
    
    private func errorMessage(from data: Data, statusCode: Int) -> String {
        guard let problem = try? JSONSerialization.jsonObject(with: data)
            as? [String: Any] else {
            return "Request failed (\(statusCode)). Please try again."
        }

        if let errors = problem["errors"] as? [String: Any] {
            let details = errors.keys.sorted().flatMap { field -> [String] in
                let messages = errors[field] as? [String] ?? []
                return messages.map { "\(field): \($0)" }
            }

            if !details.isEmpty {
                return details.joined(separator: "\n")
            }
        }

        if let message = problem["detail"] as? String
            ?? problem["message"] as? String {
            return message
        }

        if let title = problem["title"] as? String {
            return title
        }

        return "Request failed (\(statusCode)). Please try again."
    }

    

    private func refresh(using refreshToken: String) async -> Bool {
        do {
            let tokens: IdentityTokenResponse = try await send("/api/auth/refresh", method: "POST",
                body: RefreshRequest(refreshToken: refreshToken), requiresAuth: false)
            try vault.save(tokens)
            return true
        } catch { vault.clear(); return false }
    }
}

private struct EmptyRequest: Encodable {}
