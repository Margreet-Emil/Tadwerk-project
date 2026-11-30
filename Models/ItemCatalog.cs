namespace Tadweerk.Models;

/// <summary>
/// Typical weights of everyday items, for people who do not know how much their waste weighs.
/// The collector still weighs the real amount; coins are paid on the real weight.
/// Change or add rows here. Key must be unique and never change once used.
/// </summary>
public record CatalogItem(string Key, string Material, string Name, double Kg);

public static class ItemCatalog
{
    public static readonly CatalogItem[] All =
    {
        // Plastic
        new("pl-bottle-small", "Plastic", "Water bottle 0.5 L", 0.02),
        new("pl-bottle-large", "Plastic", "Water bottle 1.5 L", 0.045),
        new("pl-detergent",    "Plastic", "Shampoo / detergent bottle", 0.10),
        new("pl-food-box",     "Plastic", "Food container", 0.05),
        new("pl-crate",        "Plastic", "Plastic crate", 1.5),
        new("pl-bag-small",    "Plastic", "Small bag of mixed plastic (about a shopping bag)", 1),
        new("pl-bag-large",    "Plastic", "Large bag of mixed plastic", 4),
        // Paper
        new("pa-newspaper",    "Paper", "Newspaper (one copy)", 0.2),
        new("pa-magazine",     "Paper", "Magazine", 0.25),
        new("pa-book",         "Paper", "Paperback book", 0.35),
        new("pa-egg-tray",     "Paper", "Egg tray", 0.1),
        new("pa-box-medium",   "Paper", "Cardboard box (medium)", 0.5),
        new("pa-ream",         "Paper", "A4 paper ream (500 sheets)", 2.5),
        new("pa-bag-small",    "Paper", "Small bag of mixed paper", 2),
        new("pa-bag-large",    "Paper", "Large bag of mixed paper", 6),
        // Glass
        new("gl-bottle-330",   "Glass", "Glass bottle 330 ml", 0.25),
        new("gl-bottle-1l",    "Glass", "Glass bottle 1 L", 0.5),
        new("gl-jar",          "Glass", "Glass jar", 0.2),
        new("gl-bag-small",    "Glass", "Small bag of mixed glass", 3),
        // Metal
        new("me-soda-can",     "Metal", "Soft-drink can", 0.015),
        new("me-food-can",     "Metal", "Food tin can", 0.08),
        new("me-pot",          "Metal", "Metal pot or pan", 1),
        new("me-bag-small",    "Metal", "Small bag of mixed metal cans", 1),
        // Electronics
        new("el-phone",        "Electronics", "Old mobile phone", 0.15),
        new("el-charger",      "Electronics", "Charger or cable", 0.1),
        new("el-tablet",       "Electronics", "Tablet", 0.5),
        new("el-keyboard",     "Electronics", "Keyboard", 0.6),
        new("el-small-app",    "Electronics", "Small appliance (kettle, toaster...)", 1.2),
        new("el-laptop",       "Electronics", "Laptop", 2.2),
        new("el-tv",           "Electronics", "TV (32 inch)", 6),
    };

    public static CatalogItem? Find(string? key) =>
        All.FirstOrDefault(i => string.Equals(i.Key, key, StringComparison.OrdinalIgnoreCase));
}
