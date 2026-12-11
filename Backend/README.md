# NhamFast customer MVP source

This project implements the first customer-facing MVP from the roadmap: restaurant discovery and search, menus, customer accounts, saved delivery addresses, a one-restaurant basket, cash-on-delivery checkout, order history, and order status display.

The iOS app uses ASP.NET Core Identity API bearer tokens and stores them in the iOS Keychain. The built-in Identity API tokens are intended for simple first-party client scenarios; the Microsoft documentation notes that they are proprietary tokens rather than standard JWTs. For a larger production marketplace, plan an OIDC identity provider before public launch.

## Included

- ASP.NET Core 10 Minimal API with EF Core and PostgreSQL.
- Restaurant and menu catalog endpoints plus development seed data.
- Identity registration, login, token refresh, and protected customer endpoints.
- Address create, update, list, and delete.
- Server-priced order creation, COD payment records, order history, details, and cancellation while pending.
- A development-only order status endpoint for trying the status flow before a restaurant management tool exists.
- Restaurant staff order inbox with authorized accept, prepare, handoff, delivery, and early cancellation transitions.
- A development-only route for assigning an existing local account to a sample restaurant so the staff flow can be exercised.
- Database foundations for restaurant manager/staff memberships, Phnom Penh delivery zones, NhamFast courier profiles and assignments, delivery status/location, order status history, and COD/KHQR payment events.
- SwiftUI screens for discovery, search, menus, dish details, basket, checkout, sign-in, addresses, orders, and profile.
- Keychain storage for customer bearer tokens.

The courier and payment tables are foundations only: courier assignment APIs and app screens, live location updates, KHQR provider integration, and payment reconciliation are not implemented yet. Restaurant staff onboarding is still development-only; production restaurant onboarding and the admin-to-manager assignment flow remain future work. The local development data is illustrative.

## Backend setup

1. Copy `Database/.env.example` to `Database/.env` and set a local PostgreSQL password.
2. Copy `Backend/NhamFast.Api/appsettings.Local.example.json` to `Backend/NhamFast.Api/appsettings.Local.json`. Put the same password in both files and keep the local files uncommitted.
3. Start PostgreSQL from the repository root:

   ```bash
   docker compose -f Database/docker-compose.yml up -d
   ```

4. Restore and build the API:

   ```bash
   dotnet restore Backend/NhamFast.slnx
   dotnet build Backend/NhamFast.slnx
   ```

5. The project includes the `InitialCreate`, `AddIdentityApi`, `AddRestaurantStaff`, and `AddDeliveryOperations` migrations. Apply all pending migrations to your database:

   ```bash
   ASPNETCORE_ENVIRONMENT=Development dotnet ef database update --project Backend/NhamFast.Api --startup-project Backend/NhamFast.Api
   ```

6. Run the API:

   ```bash
   dotnet run --project Backend/NhamFast.Api
   ```

   The development profile uses `http://localhost:5153`. After applying the migration, seed two sample restaurants and five menu items by sending `POST http://localhost:5153/api/dev/seed`. This route only exists in Development; it does not create customer accounts.

## iOS setup

Open `iOS/NhamFast/NhamFast.xcodeproj` in Xcode and build the `NhamFast` scheme. The SwiftUI app and its product images are already included in the project. Use iOS 17 or later.

The sample API client targets the iOS Simulator at `http://localhost:5153`. A physical iPhone needs the Mac’s LAN address and a development transport-security exception for local HTTP; use HTTPS for a deployed API. Keep any local networking exception out of production builds.

## API routes

| Route | Purpose |
|---|---|
| `POST /api/auth/register` | Create an account with email and password |
| `POST /api/auth/login` | Sign in and receive access and refresh tokens |
| `POST /api/auth/refresh` | Refresh an expired access token |
| `GET /api/restaurants?q=` | Browse or search restaurants |
| `GET /api/restaurants/{id}` | Read restaurant details and menu |
| `GET /api/menu-items/{id}` | Read one available dish |
| `GET, PUT, DELETE /api/me` | Read, update, or remove customer profile |
| `GET, POST /api/addresses` | List or add delivery addresses |
| `PUT, DELETE /api/addresses/{id}` | Update or delete an owned address |
| `GET, POST /api/orders` | List customer orders or place an order |
| `GET /api/orders/{id}` | Read an owned order and its status |
| `POST /api/orders/{id}/cancel` | Cancel a pending order |
| `PUT /api/dev/orders/{id}/status` | Development-only status simulation |
| `GET /api/staff/restaurants` | List restaurants assigned to the signed-in staff account |
| `GET /api/staff/orders` | List orders for assigned restaurants |
| `PUT /api/staff/orders/{id}/status` | Move an assigned order through its allowed status steps |
| `POST /api/dev/restaurants/{id}/staff` | Development-only assignment of an existing account to a restaurant |

Protected routes require `Authorization: Bearer <accessToken>`. The API calculates order prices from the database and rejects mixed-restaurant baskets. Delivery fee is configured in `appsettings.json`.

## Try restaurant order management locally

1. Create a normal customer account in the iOS app.
2. Get a sample restaurant ID from `GET http://localhost:5153/api/restaurants`.
3. In `NhamFast.Api.http`, replace `<restaurant-id>` with that ID and `staff@example.com` with the account email, then send the Development-only assignment request.
4. Sign out and sign back in. The account will show **Manage incoming orders** on the Profile screen.
5. Place a customer order, then accept it and move it through preparation, courier handoff, and delivery. Staff can reject an order while it is pending or accepted.

The assignment route is not available outside Development. Staff order routes require a signed-in account assigned to the order's restaurant; the API returns only orders for assigned restaurants.

## Important schema note

`User` now extends `IdentityUser<Guid>` and maps to the existing `Users` table. `AddIdentityApi` adds Identity’s required fields and supporting tables, `AddRestaurantStaff` adds restaurant memberships, and `AddDeliveryOperations` adds delivery, payment-event, and order-history storage. The latest migration copies the saved delivery address onto each existing order and records each order’s current state as a migration-time snapshot. It retains existing users, addresses, and orders. Do not reset the database volume to apply these migrations; use `dotnet ef database update`.
