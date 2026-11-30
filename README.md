# TADWEERK

ASP.NET Core 9 MVC. Light theme, no cash: customers earn coins, turn them into vouchers, and get finished goods.
TADWEERK is the intermediary; the partner company does the recycling.

## Run
```
cd Tadweerk
dotnet run
```
Open the address printed in the terminal (for example http://localhost:5000).
The SQLite database `tadweerk.db` is created and filled with demo data on the first run.
To start over, stop the app and delete `tadweerk.db`.

Targets .NET 9 (works with the .NET 9 or 10 SDK). To use another version, change `net9.0` in Tadweerk.csproj
and the EF Core package version to the same major version.

## Demo accounts
| Role | Email | Password |
|---|---|---|
| Customer (individual) | customer@tadweerk.com | Customer@123 |
| Company (sells large quantities) | company@tadweerk.com | Company@123 |
| Collector (pickups only) | collector@tadweerk.com | Collector@123 |
| Delivery (finished goods only) | delivery@tadweerk.com | Delivery@123 |
| Admin | admin@tadweerk.com | Admin@123 |
| Factory (partner business) | factory@tadweerk.com | Factory@123 |

## The full cycle (try it in this order)
1. **Customer** logs in (shopping needs a login, there is no guest checkout). First time: save phone + address in "My details".
2. **Customer**: New pickup request. Three ways: "I don't know the weight" (pick items like 3 x Newspaper, 1 x Laptop), "Bottles by count", or "I know the weight (kg)". The estimate shows kg and coins.
3. **Admin**: approve the pickup and assign a collector. Approve the company's 0.5 ton plastic pickup too.
4. **Collector**: weighs and confirms the real weight. The customer gets coins, stock goes up.
5. **Factory**: asks for 1 ton plastic, sees "Only 0.5 ton available now", accepts or declines. Admin approves. Factory sends finished goods back, admin receives and lists them.
6. **Customer**: Finished goods. Pay with coins, vouchers or cash on delivery. The order uses the saved address and phone.
7. **Admin**: assigns the order to a **delivery person** (Staff accounts section creates collectors and delivery people).
8. **Delivery person**: Start delivery, then Mark as delivered (or Return to admin if the customer was not there). Cash orders show the amount to collect.
9. **Customer**: sees the order tracker move, taps Confirm receipt, and a review window opens ("Let's review"). Collected pickups can be reviewed too. Reviews show on the home page.

## Where to change things
- Coins per kg, stock, bottle weight (kg per liter): `Data/Seed.cs` (Materials). Voucher value: `Models/Fmt.cs` (`Rates.VoucherCoins`).
- Product list and prices: `Data/Seed.cs` (FinishedGoods). Photos: `wwwroot/images/products/README.txt`.
- Everyday items and their typical weights (for people who do not know the weight): `Models/ItemCatalog.cs`.
- Animations: `wwwroot/css/motion.css` and `wwwroot/js/site.js` (reduced-motion settings are respected).
- Colors and brand: `wwwroot/css/site.css` (variables at the top), logo: `wwwroot/images/logo.svg`.

## Use SQL Server instead of SQLite
Replace the package with `Microsoft.EntityFrameworkCore.SqlServer`, use `UseSqlServer(...)` in Program.cs,
and set a SQL Server connection string in appsettings.json.

## Upgrading an old tadweerk.db
New columns (phone, address, delivery person, review links, item name) are added automatically at start-up, so an old database keeps working.
Orders an older version had given to a collector go back to "Order placed" so the admin can pick a delivery person.
To start clean with the new demo data, stop the app and delete `tadweerk.db`.

## Notes
- Passwords are hashed with ASP.NET's PasswordHasher. Cookie login, roles: Admin, Collector, Customer, Business.
- The coin rates, the 0.03 kg per liter bottle weight and the 100 coins = 1 voucher rule are sample values.
- Admin approves company pickups by hand. Automatic acceptance up to the factories' demand is not built in.
- Requests that end as "Waiting for stock" stay waiting; nothing fulfils them automatically yet. An old "partial offer" keeps its offered amount even if stock grew later.
