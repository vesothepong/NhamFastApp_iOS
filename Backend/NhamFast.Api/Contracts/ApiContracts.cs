namespace NhamFast.Api.Contracts;

public sealed record MenuItemDto(Guid Id, Guid RestaurantId, Guid MenuCategoryId,
    string Name, string? Description, decimal Price, string? ImageUrl, bool IsAvailable);

public sealed record MenuCategoryDto(Guid Id, string Name, string? Description,
    IReadOnlyList<MenuItemDto> Items);

public sealed record RestaurantSummaryDto(Guid Id, string Name, string Description,
    string City, string District, string? LogoUrl, string? CoverImageUrl,
    bool IsOpen, decimal DeliveryFee);

public sealed record RestaurantDetailDto(Guid Id, string Name, string Description,
    string PhoneNumber, string AddressLine, string District, string City,
    string? LogoUrl, string? CoverImageUrl, bool IsOpen, decimal DeliveryFee,
    IReadOnlyList<MenuCategoryDto> Categories);

public sealed record ProfileDto(Guid Id, string FullName, string? Email, string? PhoneNumber);

public sealed record UpdateProfileRequest(string FullName, string? PhoneNumber);

public sealed record AddressRequest(string Label, string RecipientName, string PhoneNumber,
    string AddressLine, string District, string City, double? Latitude,
    double? Longitude, bool IsDefault);

public sealed record AddressDto(Guid Id, string Label, string RecipientName, string PhoneNumber,
    string AddressLine, string District, string City, double? Latitude,
    double? Longitude, bool IsDefault);

public sealed record OrderLineRequest(Guid MenuItemId, int Quantity);

public sealed record CreateOrderRequest(Guid AddressId, IReadOnlyList<OrderLineRequest> Items,
    string? Notes);

public sealed record OrderLineDto(Guid Id, string ItemName, decimal UnitPrice,
    int Quantity, decimal Subtotal);

public sealed record OrderSummaryDto(Guid Id, string OrderNumber, string Status,
    string RestaurantName, DateTimeOffset CreatedAtUtc, decimal TotalAmount,
    string PaymentMethod, string PaymentStatus);

public sealed record OrderDetailDto(Guid Id, string OrderNumber, string Status,
    string RestaurantName, string AddressLabel, string AddressLine, string District,
    string City, DateTimeOffset CreatedAtUtc, decimal Subtotal, decimal DeliveryFee,
    decimal TotalAmount, string PaymentMethod, string PaymentStatus, string? Notes,
    IReadOnlyList<OrderLineDto> Items);

public sealed record UpdateOrderStatusRequest(string Status);

public sealed record RestaurantOrderItemDto(Guid Id, string ItemName, decimal UnitPrice,
    int Quantity, decimal Subtotal);

public sealed record RestaurantStaffRestaurantDto(Guid Id, string Name, string City, string District);

public sealed record RestaurantOrderDto(Guid Id, string OrderNumber, string Status,
    string RestaurantName, string CustomerName, string RecipientName, string PhoneNumber,
    string AddressLine, string District, string City, DateTimeOffset CreatedAtUtc,
    decimal Subtotal, decimal DeliveryFee, decimal TotalAmount, string? Notes,
    IReadOnlyList<RestaurantOrderItemDto> Items);

public sealed record AssignRestaurantStaffRequest(string Email);
