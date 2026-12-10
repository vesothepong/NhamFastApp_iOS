using Microsoft.EntityFrameworkCore;
using NhamFast.Api.Models;

namespace NhamFast.Api.Data;

public static class DbSeeder
{
    public static async Task SeedCatalogAsync(NhamFastDbContext db,
        CancellationToken cancellationToken = default)
    {
        if (await db.Restaurants.AnyAsync(cancellationToken)) return;

        var malis = new Restaurant
        {
            Name = "Malis Khmer Kitchen",
            Description = "Comforting Khmer classics made fresh every day.",
            PhoneNumber = "+855 12 000 101",
            AddressLine = "Street 310",
            District = "BKK 1",
            City = "Phnom Penh",
            IsOpen = true,
            IsActive = true
        };
        var green = new Restaurant
        {
            Name = "Green Bowl",
            Description = "Fresh bowls, herbs, and bright seasonal flavors.",
            PhoneNumber = "+855 12 000 202",
            AddressLine = "Street 278",
            District = "BKK 1",
            City = "Phnom Penh",
            IsOpen = true,
            IsActive = true
        };

        var khmerFavorites = new MenuCategory
        {
            Restaurant = malis,
            Name = "Khmer favorites",
            Description = "Traditional dishes from our kitchen.",
            DisplayOrder = 1,
            IsActive = true
        };
        var sides = new MenuCategory
        {
            Restaurant = malis,
            Name = "Sides",
            DisplayOrder = 2,
            IsActive = true
        };
        var bowls = new MenuCategory
        {
            Restaurant = green,
            Name = "Signature bowls",
            DisplayOrder = 1,
            IsActive = true
        };

        khmerFavorites.MenuItems.Add(new MenuItem
        {
            Restaurant = malis, MenuCategory = khmerFavorites,
            Name = "Classic fish amok", Description = "Coconut curry, herbs, and steamed rice.",
            Price = 8.50m, IsAvailable = true
        });
        khmerFavorites.MenuItems.Add(new MenuItem
        {
            Restaurant = malis, MenuCategory = khmerFavorites,
            Name = "Lok lak beef", Description = "Pepper-lime beef with rice and greens.",
            Price = 9.00m, IsAvailable = true
        });
        sides.MenuItems.Add(new MenuItem
        {
            Restaurant = malis, MenuCategory = sides,
            Name = "Crispy spring rolls", Description = "Four rolls with a light dipping sauce.",
            Price = 4.00m, IsAvailable = true
        });
        bowls.MenuItems.Add(new MenuItem
        {
            Restaurant = green, MenuCategory = bowls,
            Name = "Lemongrass tofu bowl", Description = "Rice, greens, herbs, and lemongrass tofu.",
            Price = 7.50m, IsAvailable = true
        });
        bowls.MenuItems.Add(new MenuItem
        {
            Restaurant = green, MenuCategory = bowls,
            Name = "Grilled chicken bowl", Description = "Seasoned chicken with crunchy vegetables.",
            Price = 8.25m, IsAvailable = true
        });

        malis.MenuCategories.Add(khmerFavorites);
        malis.MenuCategories.Add(sides);
        green.MenuCategories.Add(bowls);
        db.Restaurants.AddRange(malis, green);
        await db.SaveChangesAsync(cancellationToken);
    }
}
