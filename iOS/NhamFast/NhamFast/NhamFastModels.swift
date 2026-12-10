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
}

struct RestaurantStaffRestaurant: Codable, Identifiable {
    let id: UUID
    let name: String
    let city: String
    let district: String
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
