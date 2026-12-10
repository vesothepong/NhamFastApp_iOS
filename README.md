# NhamFast

NhamFast is a multi-restaurant food delivery marketplace.

## Technology Stack

### iOS
- SwiftUI
- MVVM

### Backend
- ASP.NET Core Web API
- Entity Framework Core
- PostgreSQL

### Database
- PostgreSQL
- Docker

## Project Structure

```text
NhamFast/
├── Backend/
├── Database/
├── Documentation/
├── iOS/
└── README.md
```

## Payment Method

- Cash on Delivery (MVP)

## MVP Features

- Restaurant discovery, search, menus, and dish details.
- Customer registration, sign-in, and profile management.
- Saved delivery addresses and a single-restaurant basket.
- Cash-on-delivery checkout, order history, cancellation while pending, and status tracking.
- Restaurant staff order inbox with accept, prepare, handoff, and delivery status updates.
- Sample catalog and food photography for the five demo menu items.

## Run the MVP

Follow [Backend setup and API routes](Backend/README.md) to configure PostgreSQL and start the API. Then open `iOS/NhamFast/NhamFast.xcodeproj` in Xcode and run the `NhamFast` scheme on an iOS Simulator.

This is a development MVP. Restaurant staff assignment is development-only; courier tracking and online payments remain future features.
