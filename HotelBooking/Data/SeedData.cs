using HotelBooking.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HotelBooking.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            await context.Database.MigrateAsync();

            string[] roles = { "Admin", "Client" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            string adminEmail = "admin@hotelbooking.com";
            string adminPassword = "Admin123!";

            var adminUser = await userManager.FindByEmailAsync(adminEmail);

            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FirstName = "System",
                    LastName = "Admin",
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(adminUser, adminPassword);

                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            if (!context.RoomTypes.Any())
            {
                var single = new RoomType
                {
                    Name = "Single",
                    Description = "Camera pentru o persoana"
                };

                var doubleRoom = new RoomType
                {
                    Name = "Double",
                    Description = "Camera pentru doua persoane"
                };

                var suite = new RoomType
                {
                    Name = "Suite",
                    Description = "Camera premium cu spatiu extins"
                };

                context.RoomTypes.AddRange(single, doubleRoom, suite);
                await context.SaveChangesAsync();
            }

            if (!context.Rooms.Any())
            {
                var singleType = await context.RoomTypes.FirstAsync(rt => rt.Name == "Single");
                var doubleType = await context.RoomTypes.FirstAsync(rt => rt.Name == "Double");
                var suiteType = await context.RoomTypes.FirstAsync(rt => rt.Name == "Suite");

                var rooms = new List<Room>
                {
                    new Room
                    {
                        Name = "Camera 101",
                        Description = "Camera single confortabila, potrivita pentru sejururi scurte.",
                        PricePerNight = 180,
                        Capacity = 1,
                        ImageUrl = "https://images.unsplash.com/photo-1566073771259-6a8506099945",
                        IsAvailable = true,
                        RoomTypeId = singleType.Id
                    },
                    new Room
                    {
                        Name = "Camera 202",
                        Description = "Camera dubla moderna, ideala pentru cupluri.",
                        PricePerNight = 280,
                        Capacity = 2,
                        ImageUrl = "https://images.unsplash.com/photo-1522708323590-d24dbb6b0267",
                        IsAvailable = true,
                        RoomTypeId = doubleType.Id
                    },
                    new Room
                    {
                        Name = "Suite 301",
                        Description = "Suite spatioasa cu design elegant si confort ridicat.",
                        PricePerNight = 450,
                        Capacity = 4,
                        ImageUrl = "https://images.unsplash.com/photo-1578683010236-d716f9a3f461",
                        IsAvailable = true,
                        RoomTypeId = suiteType.Id
                    }
                };

                context.Rooms.AddRange(rooms);
                await context.SaveChangesAsync();
            }
        }
    }
}