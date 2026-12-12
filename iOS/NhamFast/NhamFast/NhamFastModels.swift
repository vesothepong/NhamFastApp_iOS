import Foundation

struct Restaurant: Codable, Identifiable, Hashable {
    let id: UUID
    let name: String
    let description: String
    let city: String
    let district: String
    let logoUrl: String?
    let coverImageUrl: String?
    let isOpen: Bool
    let deliveryFee: Decimal
}

struct RestaurantDetail: Codable, Identifiable {
    let id: UUID
    let name: String
    let description: String
    let phoneNumber: String
    let addressLine: String
    let district: String
    let city: String
    let logoUrl: String?
    let coverImageUrl: String?
    let isOpen: Bool
    let deliveryFee: Decimal
    let categories: [MenuCategory]
}

struct MenuCategory: Codable, Identifiable {
    let id: UUID
    let name: String
    let description: String?
    let items: [MenuItem]
}

struct MenuItem: Codable, Identifiable, Hashable {
    let id: UUID
    let restaurantId: UUID
    let menuCategoryId: UUID
    let name: String
    let description: String?
    let price: Decimal
    let imageUrl: String?
    let isAvailable: Bool
}

struct UserProfile: Codable, Identifiable {
    let id: UUID
    var fullName: String
    var email: String?
    var phoneNumber: String?
    var roles: [String]
    var courierStatus: String?
    var courierIsAvailable: Bool?
}

struct DeliveryAddress: Codable, Identifiable {
    let id: UUID
    var label: String
    var recipientName: String
    var phoneNumber: String
    var addressLine: String
    var district: String
    var city: String
    var latitude: Double?
    var longitude: Double?
    var isDefault: Bool

    var oneLine: String { "\(addressLine), \(district), \(city)" }
}

struct AddressRequest: Encodable {
    var label: String
    var recipientName: String
    var phoneNumber: String
    var addressLine: String
    var district: String
    var city: String
    var latitude: Double? = nil
    var longitude: Double? = nil
    var isDefault: Bool
}

struct IdentityRegisterRequest: Encodable { let email: String; let password: String }
struct IdentityLoginRequest: Encodable { let email: String; let password: String }
struct UpdateProfileRequest: Encodable { let fullName: String; let phoneNumber: String? }

struct IdentityTokenResponse: Codable {
    let tokenType: String
    let accessToken: String
    let expiresIn: Int
    let refreshToken: String
}

struct RefreshRequest: Encodable { let refreshToken: String }

struct CreateOrderRequest: Encodable {
    let addressId: UUID
    let items: [CreateOrderLine]
    let notes: String?
}

struct CreateOrderLine: Encodable { let menuItemId: UUID; let quantity: Int }

struct OrderSummary: Codable, Identifiable {
    let id: UUID
    let orderNumber: String
    let status: String
    let restaurantName: String
    let createdAtUtc: Date
    let totalAmount: Decimal
    let paymentMethod: String
    let paymentStatus: String
}

struct OrderLine: Codable, Identifiable {
    let id: UUID
    let itemName: String
    let unitPrice: Decimal
    let quantity: Int
    let subtotal: Decimal
}

struct OrderDetail: Codable, Identifiable {
    let id: UUID
    let orderNumber: String
    let status: String
    let restaurantName: String
    let addressLabel: String
    let addressLine: String
    let district: String
    let city: String
    let createdAtUtc: Date
    let subtotal: Decimal
    let deliveryFee: Decimal
    let totalAmount: Decimal
    let paymentMethod: String
    let paymentStatus: String
    let notes: String?
    let items: [OrderLine]
    let deliveryConfirmationCode: String?
    let currentCourierLocation: CourierLocation?
}

struct CourierLocation: Codable {
    let latitude: Double
    let longitude: Double
    let accuracyMeters: Double?
    let updatedAtUtc: Date
}

struct CourierLocationRequest: Encodable {
    let latitude: Double
    let longitude: Double
    let accuracyMeters: Double?
}

struct CourierApplicationRequest: Encodable {
    let vehicleType: String
    let vehiclePlate: String?
}

struct CourierAvailabilityRequest: Encodable {
    let isAvailable: Bool
}

struct CourierProfile: Codable {
    let userId: UUID
    let status: String
    let vehicleType: String
    let vehiclePlate: String?
    let isAvailable: Bool
    let createdAtUtc: Date
}

struct CourierAssignment: Codable, Identifiable {
    let id: UUID
    let deliveryJobId: UUID
    let orderId: UUID
    let orderNumber: String
    var status: String
    let deliveryStatus: String
    let restaurantName: String
    let recipientName: String
    let phoneNumber: String
    let addressLine: String
    let district: String
    let city: String
    let latitude: Double?
    let longitude: Double?
    let cashToCollect: Decimal
    let createdAtUtc: Date
}

struct AdminCourierProfile: Codable, Identifiable {
    let userId: UUID
    var id: UUID { userId }
    let fullName: String
    let email: String?
    var status: String
    let vehicleType: String
    let vehiclePlate: String?
    let isAvailable: Bool
    let createdAtUtc: Date
}

struct AdminCourier: Codable, Identifiable {
    let userId: UUID
    var id: UUID { userId }
    let fullName: String
    let email: String?
    let status: String
    let isAvailable: Bool
}

struct AdminDispatchOrder: Codable, Identifiable {
    let deliveryJobId: UUID
    var id: UUID { deliveryJobId }
    let orderId: UUID
    let orderNumber: String
    let restaurantName: String
    let recipientName: String
    let phoneNumber: String
    let addressLine: String
    let district: String
    let city: String
    let latitude: Double?
    let longitude: Double?
    let totalAmount: Decimal
    let createdAtUtc: Date
}

struct AdminDispatchBoard: Codable {
    let readyOrders: [AdminDispatchOrder]
    let couriers: [AdminCourier]
}

struct AssignCourierRequest: Encodable {
    let courierUserId: UUID
}

struct UpdateCourierStatusRequest: Encodable {
    let status: String
}

struct AssignRestaurantMemberRequest: Encodable {
    let email: String
    let role: String
}

struct DeliveryCodeRequest: Encodable {
    let code: String
}

struct RestaurantStaffRestaurant: Codable, Identifiable {
    let id: UUID
    let name: String
    let city: String
    let district: String
    let role: String
}

struct ManagedRestaurantCatalog: Codable, Identifiable {
    let id: UUID
    let name: String
    var isOpen: Bool
    let categories: [ManagedMenuCategory]
}

struct ManagedMenuCategory: Codable, Identifiable {
    let id: UUID
    let name: String
    let description: String?
    let displayOrder: Int
    var isActive: Bool
    let items: [ManagedMenuItem]
}

struct ManagedMenuItem: Codable, Identifiable {
    let id: UUID
    let name: String
    let description: String?
    let price: Decimal
    let imageUrl: String?
    var isAvailable: Bool
}

struct SetRestaurantAvailabilityRequest: Encodable {
    let isOpen: Bool
}

struct MenuCategoryRequest: Encodable {
    let name: String
    let description: String?
    let displayOrder: Int
}

struct ManagerMenuItemRequest: Encodable {
    let name: String
    let description: String?
    let price: Decimal
    let imageUrl: String?
    let isAvailable: Bool
}

struct RestaurantOrder: Codable, Identifiable {
    let id: UUID
    let orderNumber: String
    let status: String
    let restaurantName: String
    let customerName: String
    let recipientName: String
    let phoneNumber: String
    let addressLine: String
    let district: String
    let city: String
    let createdAtUtc: Date
    let subtotal: Decimal
    let deliveryFee: Decimal
    let totalAmount: Decimal
    let notes: String?
    let items: [RestaurantOrderItem]
}

struct RestaurantOrderItem: Codable, Identifiable {
    let id: UUID
    let itemName: String
    let unitPrice: Decimal
    let quantity: Int
    let subtotal: Decimal
}

struct StaffOrderStatusRequest: Encodable {
    let status: String
}

struct CartLine: Identifiable {
    let item: MenuItem
    var quantity: Int
    var id: UUID { item.id }
    var subtotal: Decimal { item.price * Decimal(quantity) }
}

enum Money {
    static func string(_ amount: Decimal) -> String {
        let number = NSDecimalNumber(decimal: amount)
        return "$\(number.stringValue)"
    }
}
