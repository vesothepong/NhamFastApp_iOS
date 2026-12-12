# NhamFast customer MVP source

This project implements the first customer-facing MVP from the roadmap: restaurant discovery and search, menus, customer accounts, saved delivery addresses, a one-restaurant basket, cash-on-delivery checkout, order history, and order status display.

The iOS app uses ASP.NET Core Identity API bearer tokens and stores them in the iOS Keychain. The built-in Identity API tokens are intended for simple first-party client scenarios; the Microsoft documentation notes that they are proprietary tokens rather than standard JWTs. For a larger production marketplace, plan an OIDC identity provider before public launch.

## Included

- ASP.NET Core 10 Minimal API with EF Core and PostgreSQL.
- Restaurant and menu catalog endpoints plus development seed data.
- Identity registration, login, token refresh, and protected customer endpoints.
- Address create, update, list, and delete.
- Server-priced order creation, COD payment records, order history, details, and cancellation while pending.
- A development-only order status endpoint for local diagnostics.
- Restaurant staff order inbox with authorized accept, prepare, ready-for-courier, and early cancellation transitions.
- A development-only route for assigning an existing local account to a sample restaurant so the staff flow can be exercised.
- A configured bootstrap Platform Admin, admin assignment of restaurant managers/staff, courier application review, and a dispatch board.
- Courier assignment acceptance/decline, pickup, foreground location sharing, and delivery confirmation with a protected, expiring 4-digit code.
- Restaurant managers can open/close their own restaurant, manage menu categories, edit prices and dish details, and hide or restore menu items.
- Database foundations for restaurant manager/staff memberships, Phnom Penh delivery zones, NhamFast courier profiles and assignments, delivery status/location, order status history, and COD/KHQR payment events.
- SwiftUI screens for customer ordering and tracking, restaurant order and menu management, admin dispatch, courier delivery, sign-in, and profile.
- Keychain storage for customer bearer tokens.

KHQR provider integration, payment reconciliation, and full restaurant onboarding remain future work. The local development data is illustrative.

## Backend setup

1. Copy `Database/.env.example` to `Database/.env` and set a local PostgreSQL password.
2. Copy `Backend/NhamFast.Api/appsettings.Local.example.json` to `Backend/NhamFast.Api/appsettings.Local.json`. Put the same password in both files and keep the local files uncommitted.
   Set `BootstrapAdmin:Email` in the local file to the email of your admin account. Register that account in the app, restart the backend, then sign out and sign back in so the new admin access is loaded.
3. Start PostgreSQL from the repository root:

   ```bash
   docker compose -f Database/docker-compose.yml up -d
   ```

4. Restore and build the API:

   ```bash
   dotnet restore Backend/NhamFast.slnx
   dotnet build Backend/NhamFast.slnx
   ```

5. The project includes the `InitialCreate`, `AddIdentityApi`, `AddRestaurantStaff`, `AddDeliveryOperations`, and `AddDeliveryConfirmationCodes` migrations. Apply all pending migrations to your database:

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
| `GET /api/manager/restaurants` | List restaurants where the signed-in member is a manager |
| `GET /api/manager/restaurants/{id}/catalog` | Read all menu categories and dishes, including hidden ones |
| `PUT /api/manager/restaurants/{id}/availability` | Open or close a manager's restaurant |
| `POST /api/manager/restaurants/{id}/categories` | Create a menu category |
| `PUT, DELETE /api/manager/restaurants/{id}/categories/{categoryId}` | Edit or archive a category |
| `POST /api/manager/restaurants/{id}/categories/{categoryId}/items` | Add a dish to a category |
| `PUT, DELETE /api/manager/restaurants/{id}/items/{itemId}` | Edit or hide a menu dish |
| `POST /api/admin/restaurants/{id}/staff` | Assign an existing account as a restaurant manager or staff member |
| `GET /api/admin/couriers` | Review courier applications and account status |
| `PUT /api/admin/couriers/{userId}/status` | Approve, suspend, or reactivate a courier |
| `GET /api/admin/dispatch` | View ready orders and available couriers |
| `POST /api/admin/delivery-jobs/{id}/assign` | Offer a ready order to an available courier |
| `POST /api/courier/application` | Apply to become a NhamFast courier |
| `GET /api/courier/profile` | Read courier status |
| `PUT /api/courier/availability` | Change courier availability |
| `GET /api/courier/assignments` | View current courier offers and active delivery |
| `POST /api/courier/assignments/{id}/accept`, `/decline`, `/pickup`, `/complete` | Respond to an offer and progress delivery |
| `PUT /api/courier/jobs/{id}/location` | Share the latest location during an active delivery |

Protected routes require `Authorization: Bearer <accessToken>`. The API calculates order prices from the database and rejects mixed-restaurant baskets. Delivery fee is configured in `appsettings.json`.

## Try restaurant order management locally

1. Register an account in the iOS app and set its email as `BootstrapAdmin:Email` in the ignored local settings file. Restart the backend and sign out/in; Profile should show **Admin dashboard**.
2. In the admin dashboard, assign an existing account as a restaurant **Manager**. A manager sees **Manage menu and availability** in Profile; staff see incoming orders.
3. Add or edit menu categories and dishes, then place a customer order and move it through restaurant preparation.
4. Apply for courier access from a courier account. The admin approves the application and offers a ready order from the dispatch board.
5. The courier accepts the offer, picks up the food, shares foreground location while delivering, and enters the customer's code to finish. The customer sees the code and recent courier location in order tracking.

The legacy development assignment route is not available outside Development. Production admin routes require the `PlatformAdmin` role. The configured bootstrap email receives that role when the backend starts and the matching account exists. Staff order routes return orders only for restaurants assigned to the signed-in account.

Only active restaurant members with the `Manager` membership can edit menu content or open/close the store. Archiving a category hides its dishes; order records are retained. A manager can restore the category later and choose which dishes to show again.

Delivery confirmation values are protected by ASP.NET Core Data Protection. For production, persist and share the Data Protection key ring across app instances so issued codes remain readable after restarts. iOS location sharing requires the courier to allow location access and keep the app active during the delivery.

## Important schema note

`User` now extends `IdentityUser<Guid>` and maps to the existing `Users` table. `AddIdentityApi` adds Identity’s required fields and supporting tables, `AddRestaurantStaff` adds restaurant memberships, `AddDeliveryOperations` adds delivery, payment-event, and order-history storage, and `AddDeliveryConfirmationCodes` adds delivery-code protection fields. Earlier migrations copy saved delivery addresses onto orders and record order states as migration-time snapshots. Migrations retain existing users, addresses, and orders. Do not reset the database volume to apply migrations; use `dotnet ef database update`.
