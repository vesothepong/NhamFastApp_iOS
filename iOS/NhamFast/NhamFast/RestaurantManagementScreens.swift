import SwiftUI

struct ManagerRestaurantsScreen: View {
    @EnvironmentObject private var store: NhamFastStore

    private var managedRestaurants: [RestaurantStaffRestaurant] {
        store.staffRestaurants.filter { $0.role == "Manager" }
    }

    var body: some View {
        List {
            if managedRestaurants.isEmpty {
                ContentUnavailableView("No managed restaurants", systemImage: "storefront",
                    description: Text("A platform admin must assign you as a restaurant manager."))
            } else {
                ForEach(managedRestaurants) { restaurant in
                    NavigationLink {
                        RestaurantMenuManagementScreen(restaurant: restaurant)
                    } label: {
                        VStack(alignment: .leading, spacing: 4) {
                            Text(restaurant.name).font(.headline)
                            Text("\(restaurant.district), \(restaurant.city)")
                                .font(.caption).foregroundStyle(.secondary)
                        }
                    }
                }
            }
        }
        .navigationTitle("Your restaurants")
    }
}

struct RestaurantMenuManagementScreen: View {
    @EnvironmentObject private var store: NhamFastStore
    let restaurant: RestaurantStaffRestaurant

    @State private var catalog: ManagedRestaurantCatalog?
    @State private var loading = false
    @State private var showingCategoryEditor = false
    @State private var categoryBeingEdited: ManagedMenuCategory?
    @State private var itemEditor: MenuItemEditorTarget?

    var body: some View {
        List {
            if let catalog {
                Section("Store status") {
                    Toggle("Accepting orders", isOn: Binding(
                        get: { catalog.isOpen },
                        set: { isOpen in
                            Task {
                                do {
                                    try await store.setRestaurantAvailability(
                                        restaurantId: restaurant.id, isOpen: isOpen)
                                    await reload()
                                } catch { store.errorMessage = error.localizedDescription }
                            }
                        }
                    ))
                    Text(catalog.isOpen
                        ? "Customers can place orders while you are open."
                        : "Your menu is temporarily unavailable to customers.")
                        .font(.caption).foregroundStyle(.secondary)
                }

                ForEach(catalog.categories) { category in
                    Section {
                        if category.items.isEmpty {
                            Text("No dishes in this category yet.")
                                .font(.subheadline).foregroundStyle(.secondary)
                        }
                        ForEach(category.items) { item in
                            Button {
                                itemEditor = MenuItemEditorTarget(categoryId: category.id,
                                    categoryName: category.name, item: item)
                            } label: {
                                HStack(spacing: 12) {
                                    VStack(alignment: .leading, spacing: 3) {
                                        Text(item.name).foregroundStyle(.primary)
                                        Text(Money.string(item.price))
                                            .font(.caption).foregroundStyle(.secondary)
                                    }
                                    Spacer()
                                    Text(item.isAvailable ? "Available" : "Hidden")
                                        .font(.caption.weight(.semibold))
                                        .foregroundStyle(item.isAvailable ? .green : .secondary)
                                    Image(systemName: "chevron.right")
                                        .font(.caption.weight(.semibold)).foregroundStyle(.tertiary)
                                }
                                .contentShape(Rectangle())
                            }
                            .buttonStyle(.plain)
                            .swipeActions {
                                if item.isAvailable {
                                    Button("Hide", systemImage: "eye.slash", role: .destructive) {
                                        Task {
                                            do {
                                                try await store.archiveManagedMenuItem(
                                                    restaurantId: restaurant.id, itemId: item.id)
                                                await reload()
                                            } catch { store.errorMessage = error.localizedDescription }
                                        }
                                    }
                                }
                            }
                        }
                        if category.isActive {
                            Button {
                                itemEditor = MenuItemEditorTarget(categoryId: category.id,
                                    categoryName: category.name, item: nil)
                            } label: {
                                Label("Add dish", systemImage: "plus.circle")
                            }
                        }
                    } header: {
                        HStack {
                            Text(category.name)
                            if !category.isActive {
                                Text("Archived").font(.caption2).foregroundStyle(.secondary)
                            }
                            Spacer()
                            Menu {
                                Button("Edit category", systemImage: "pencil") {
                                    categoryBeingEdited = category
                                    showingCategoryEditor = true
                                }
                                if category.isActive {
                                    Button("Archive category", systemImage: "archivebox",
                                        role: .destructive) {
                                        Task {
                                            do {
                                                try await store.archiveMenuCategory(
                                                    restaurantId: restaurant.id,
                                                    categoryId: category.id)
                                                await reload()
                                            } catch { store.errorMessage = error.localizedDescription }
                                        }
                                    }
                                }
                            } label: {
                                Image(systemName: "ellipsis.circle")
                                    .foregroundStyle(.secondary)
                            }
                            .accessibilityLabel("Category actions")
                        }
                    }
                }
                Section {
                    Button {
                        categoryBeingEdited = nil
                        showingCategoryEditor = true
                    } label: {
                        Label("Add menu category", systemImage: "plus")
                    }
                }
            } else if loading {
                Section { ProgressView("Loading menu…").frame(maxWidth: .infinity) }
            }
        }
        .navigationTitle(restaurant.name)
        .toolbar {
            ToolbarItem(placement: .topBarTrailing) {
                Button("Refresh", systemImage: "arrow.clockwise") {
                    Task { await reload() }
                }
                .accessibilityLabel("Refresh menu")
            }
        }
        .refreshable { await reload() }
        .task { await reload() }
        .sheet(isPresented: $showingCategoryEditor) {
            MenuCategoryEditorSheet(restaurantId: restaurant.id,
                category: categoryBeingEdited,
                nextDisplayOrder: (catalog?.categories.map(\.displayOrder).max() ?? -1) + 1) {
                    await reload()
                }
        }
        .sheet(item: $itemEditor) { target in
            MenuItemEditorSheet(restaurantId: restaurant.id, target: target) {
                await reload()
            }
        }
    }

    @MainActor
    private func reload() async {
        loading = true
        defer { loading = false }
        do { catalog = try await store.managedCatalog(restaurantId: restaurant.id) }
        catch { store.errorMessage = error.localizedDescription }
    }
}

private struct MenuItemEditorTarget: Identifiable {
    let id = UUID()
    let categoryId: UUID
    let categoryName: String
    let item: ManagedMenuItem?
}

private struct MenuCategoryEditorSheet: View {
    @EnvironmentObject private var store: NhamFastStore
    @Environment(\.dismiss) private var dismiss
    let restaurantId: UUID
    let category: ManagedMenuCategory?
    let nextDisplayOrder: Int
    let onSaved: () async -> Void

    @State private var name: String
    @State private var description: String
    @State private var displayOrder: Int
    @State private var saving = false

    init(restaurantId: UUID, category: ManagedMenuCategory?,
        nextDisplayOrder: Int, onSaved: @escaping () async -> Void) {
        self.restaurantId = restaurantId
        self.category = category
        self.nextDisplayOrder = nextDisplayOrder
        self.onSaved = onSaved
        _name = State(initialValue: category?.name ?? "")
        _description = State(initialValue: category?.description ?? "")
        _displayOrder = State(initialValue: category?.displayOrder ?? nextDisplayOrder)
    }

    var body: some View {
        NavigationStack {
            Form {
                Section("Menu category") {
                    TextField("Name", text: $name)
                    TextField("Description (optional)", text: $description, axis: .vertical)
                        .lineLimit(2...4)
                    Stepper("Display order · \(displayOrder)", value: $displayOrder, in: 0...1000)
                }
                if category?.isActive == false {
                    Text("Saving this category restores it. Dishes stay hidden until you make them available again.")
                        .font(.caption).foregroundStyle(.secondary)
                }
            }
            .navigationTitle(category == nil ? "Add category" : "Edit category")
            .navigationBarTitleDisplayMode(.inline)
            .toolbar {
                ToolbarItem(placement: .cancellationAction) {
                    Button("Cancel") { dismiss() }
                }
                ToolbarItem(placement: .confirmationAction) {
                    Button("Save") { save() }
                        .disabled(name.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty || saving)
                }
            }
        }
    }

    private func save() {
        saving = true
        Task {
            defer { saving = false }
            do {
                let cleanedDescription = description.trimmingCharacters(in: .whitespacesAndNewlines)
                if let category {
                    try await store.updateMenuCategory(restaurantId: restaurantId,
                        categoryId: category.id, name: name, description: cleanedDescription,
                        displayOrder: displayOrder)
                } else {
                    try await store.createMenuCategory(restaurantId: restaurantId,
                        name: name, description: cleanedDescription, displayOrder: displayOrder)
                }
                await onSaved()
                dismiss()
            } catch { store.errorMessage = error.localizedDescription }
        }
    }
}

private struct MenuItemEditorSheet: View {
    @EnvironmentObject private var store: NhamFastStore
    @Environment(\.dismiss) private var dismiss
    let restaurantId: UUID
    let target: MenuItemEditorTarget
    let onSaved: () async -> Void

    @State private var name: String
    @State private var description: String
    @State private var price: Decimal
    @State private var imageUrl: String
    @State private var isAvailable: Bool
    @State private var saving = false

    init(restaurantId: UUID, target: MenuItemEditorTarget,
        onSaved: @escaping () async -> Void) {
        self.restaurantId = restaurantId
        self.target = target
        self.onSaved = onSaved
        _name = State(initialValue: target.item?.name ?? "")
        _description = State(initialValue: target.item?.description ?? "")
        _price = State(initialValue: target.item?.price ?? 0)
        _imageUrl = State(initialValue: target.item?.imageUrl ?? "")
        _isAvailable = State(initialValue: target.item?.isAvailable ?? true)
    }

    var body: some View {
        NavigationStack {
            Form {
                Section("\(target.categoryName) dish") {
                    TextField("Dish name", text: $name)
                    TextField("Description", text: $description, axis: .vertical)
                        .lineLimit(2...5)
                    TextField("Price in USD", value: $price,
                        format: .number.precision(.fractionLength(0...2)))
                        .keyboardType(.decimalPad)
                    TextField("Image link (HTTPS, optional)", text: $imageUrl)
                        .textInputAutocapitalization(.never)
                        .keyboardType(.URL).autocorrectionDisabled()
                }
                Section("Availability") {
                    Toggle("Show this dish to customers", isOn: $isAvailable)
                    Text("Hidden dishes remain in order history but cannot be added to a new basket.")
                        .font(.caption).foregroundStyle(.secondary)
                }
            }
            .navigationTitle(target.item == nil ? "Add dish" : "Edit dish")
            .navigationBarTitleDisplayMode(.inline)
            .toolbar {
                ToolbarItem(placement: .cancellationAction) {
                    Button("Cancel") { dismiss() }
                }
                ToolbarItem(placement: .confirmationAction) {
                    Button("Save") { save() }
                        .disabled(name.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty ||
                            price < 0 || saving)
                }
            }
        }
    }

    private func save() {
        saving = true
        Task {
            defer { saving = false }
            do {
                let cleanDescription = description.trimmingCharacters(in: .whitespacesAndNewlines)
                let cleanImage = imageUrl.trimmingCharacters(in: .whitespacesAndNewlines)
                try await store.saveManagedMenuItem(restaurantId: restaurantId,
                    categoryId: target.categoryId, item: target.item,
                    request: ManagerMenuItemRequest(name: name,
                        description: cleanDescription.isEmpty ? nil : cleanDescription,
                        price: price,
                        imageUrl: cleanImage.isEmpty ? nil : cleanImage,
                        isAvailable: isAvailable))
                await onSaved()
                dismiss()
            } catch { store.errorMessage = error.localizedDescription }
        }
    }
}
