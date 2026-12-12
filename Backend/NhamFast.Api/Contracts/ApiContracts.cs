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

public sealed record ProfileDto(Guid Id, string FullName, string? Email, string? PhoneNumber,
    IReadOnlyList<string> Roles, string? CourierStatus, bool? CourierIsAvailable);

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
    IReadOnlyList<OrderLineDto> Items, string? DeliveryConfirmationCode,
    CourierLocationDto? CurrentCourierLocation);

public sealed record UpdateOrderStatusRequest(string Status);

public sealed record RestaurantOrderItemDto(Guid Id, string ItemName, decimal UnitPrice,
    int Quantity, decimal Subtotal);

public sealed record RestaurantStaffRestaurantDto(Guid Id, string Name, string City,
    string District, string Role);

public sealed record ManagedMenuItemDto(Guid Id, string Name, string? Description,
    decimal Price, string? ImageUrl, bool IsAvailable);

public sealed record ManagedMenuCategoryDto(Guid Id, string Name, string? Description,
    int DisplayOrder, bool IsActive, IReadOnlyList<ManagedMenuItemDto> Items);

public sealed record ManagedRestaurantCatalogDto(Guid Id, string Name, bool IsOpen,
    IReadOnlyList<ManagedMenuCategoryDto> Categories);

public sealed record SetRestaurantAvailabilityRequest(bool IsOpen);

public sealed record MenuCategoryRequest(string Name, string? Description, int DisplayOrder);

public sealed record MenuItemRequest(string Name, string? Description, decimal Price,
    string? ImageUrl, bool IsAvailable);

public sealed record RestaurantOrderDto(Guid Id, string OrderNumber, string Status,
    string RestaurantName, string CustomerName, string RecipientName, string PhoneNumber,
    string AddressLine, string District, string City, DateTimeOffset CreatedAtUtc,
    decimal Subtotal, decimal DeliveryFee, decimal TotalAmount, string? Notes,
    IReadOnlyList<RestaurantOrderItemDto> Items);

public sealed record AssignRestaurantStaffRequest(string Email, string Role = "Manager");

public sealed record ApplyCourierRequest(string VehicleType, string? VehiclePlate);

public sealed record CourierProfileDto(Guid UserId, string Status, string VehicleType,
    string? VehiclePlate, bool IsAvailable, DateTimeOffset CreatedAtUtc);

public sealed record AdminCourierProfileDto(Guid UserId, string FullName, string? Email,
    string Status, string VehicleType, string? VehiclePlate, bool IsAvailable,
    DateTimeOffset CreatedAtUtc);

public sealed record CourierAvailabilityRequest(bool IsAvailable);

public sealed record AssignCourierRequest(Guid CourierUserId);

public sealed record CourierAssignmentDto(Guid Id, Guid DeliveryJobId, Guid OrderId,
    string OrderNumber, string Status, string DeliveryStatus, string RestaurantName, string RecipientName,
    string PhoneNumber, string AddressLine, string District, string City,
    double? Latitude, double? Longitude, decimal CashToCollect, DateTimeOffset CreatedAtUtc);

public sealed record DeliveryCodeRequest(string Code);

public sealed record CourierLocationRequest(double Latitude, double Longitude,
    double? AccuracyMeters);

public sealed record CourierLocationDto(double Latitude, double Longitude,
    double? AccuracyMeters, DateTimeOffset UpdatedAtUtc);

public sealed record AdminDispatchOrderDto(Guid DeliveryJobId, Guid OrderId,
    string OrderNumber, string RestaurantName, string RecipientName, string PhoneNumber,
    string AddressLine, string District, string City, double? Latitude, double? Longitude,
    decimal TotalAmount, DateTimeOffset CreatedAtUtc);

public sealed record AdminCourierDto(Guid UserId, string FullName, string? Email,
    string Status, bool IsAvailable);

public sealed record AdminDispatchBoardDto(IReadOnlyList<AdminDispatchOrderDto> ReadyOrders,
    IReadOnlyList<AdminCourierDto> Couriers);

public sealed record CourierApplicationDto(string Status, string VehicleType,
    string? VehiclePlate, DateTimeOffset CreatedAtUtc);

public sealed record UpdateCourierStatusRequest(string Status);

public sealed record AssignRestaurantMemberRequest(string Email, string Role);
