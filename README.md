# 🍕 ContosoPizza Management System

A full-stack restaurant management application for **ContosoPizza**, built with **ASP.NET Core Web API (.NET 10)**, **C#**, **Entity Framework Core** and **SQL Server**, with a single-page management dashboard written in plain **HTML, CSS and JavaScript**.

It manages the pizza menu, ingredient-level inventory, customer orders, discounts and coupons, invoices, customers and sales reports, and it keeps everything consistent with transactional stock deduction.

> This project started as the Microsoft Learn *ContosoPizza* web API exercise and was extended into a complete restaurant management platform.

---

## Table of contents

1. [Features](#features)
2. [Tech stack](#tech-stack)
3. [Project structure](#project-structure)
4. [Getting started](#getting-started)
5. [Using the application](#using-the-application)
6. [Business rules](#business-rules)
7. [Sample invoice](#sample-invoice)
8. [Data model](#data-model)
9. [API reference](#api-reference)
10. [Seed data](#seed-data)
11. [Frontend concepts demonstrated](#frontend-concepts-demonstrated)
12. [Acceptance checklist](#acceptance-checklist)
13. [Troubleshooting](#troubleshooting)
14. [Roadmap](#roadmap)

---

## Features

| Module | What it does |
|---|---|
| **Dashboard** | Total pizzas, total orders, confirmed revenue, pending orders and live low-stock ingredient alerts |
| **Pizza menu** | Add, edit, delete and view pizzas (name, description, category, size, price, availability) |
| **Search, filter and sort** | Search by name; filter by category, size, availability and price range; sort by price, popularity or sales |
| **Inventory** | Ingredient list with stock levels, add ingredients, update stock, *In stock / Low stock / Out of stock* status |
| **Orders** | Multi-line orders, invoice preview, ingredient validation, confirmation and cancellation |
| **Discounts** | Percentage coupons, minimum-order rules, and an automatic order-value discount |
| **Billing** | Subtotal, discount, 18% tax and final payable amount, with a printable invoice |
| **Customers** | Contact details and order history, with duplicate-phone protection |
| **External API** | Sample products fetched asynchronously from DummyJSON, with loading state, error handling and retry |
| **Reports** | Daily sales, popular pizzas, revenue summary and order statistics |
| **Persistence** | All data stored in SQL Server through EF Core migrations |

### Highlights

- **Transactional orders.** Validation, invoice, order record and stock deduction happen inside one database transaction. An order never exists without its stock deduction, and a failed order never changes inventory.
- **Recipe-based inventory.** Each pizza has a recipe (ingredient and quantity). An order needs `recipe quantity × order quantity` per ingredient.
- **Safe concurrent stock updates.** Stock is deducted with an atomic conditional update, so two simultaneous orders cannot drive stock negative.
- **Local data is separate from API data.** Fetching DummyJSON products never touches the local pizza menu, inventory or orders.
- **Cancellation restores stock** inside its own transaction.

---

## Tech stack

**Backend**
- C# and ASP.NET Core Web API on **.NET 10**
- Entity Framework Core with the SQL Server provider
- Dependency injection, DTOs, data annotations, `ProblemDetails` error responses
- LINQ for filtering, sorting and reporting
- Typed `HttpClient` with timeout and retry for the external API

**Database**
- SQL Server (LocalDB by default), managed with SQL Server Management Studio

**Frontend**
- Plain HTML, CSS and JavaScript (ES6+), no framework and no build step
- `fetch`, `async/await`, event delegation, toast notifications

---

## Project structure

```
ContosoPizza/
├── Controllers/        API endpoints (Pizza, Ingredients, Orders, Customers,
│                       External, Dashboard, Reports)
├── Data/               EF Core DbContext and seed data
├── DTOs/               Request and response models
├── Models/             Entities (Pizza, Ingredient, PizzaIngredient, Customer,
│                       Order, OrderItem, Coupon)
├── Services/           Business logic (InventoryService, OrderService,
│                       CustomerService, InvoiceCalculator, DiscountFactory,
│                       ExternalProductService)
├── Migrations/         EF Core migrations
├── wwwroot/
│   ├── index.html      Classic home page
│   ├── app.html        Management dashboard (single-page UI)
│   ├── css/app.css
│   └── js/app.js
├── appsettings.json    Connection string and settings
└── Program.cs          Service registration and middleware
```

Folder names may differ slightly in your copy of the repository.

---

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server LocalDB (installed with Visual Studio), SQL Server Express or SQL Server Developer
- Visual Studio 2026 (or any editor with the .NET CLI)
- Optional: SQL Server Management Studio (SSMS) to browse the database
- Optional: EF Core CLI tools: `dotnet tool install --global dotnet-ef`

### 1. Clone the repository

```bash
git clone https://github.com/<your-username>/<your-repo>.git
cd <your-repo>
```

### 2. Configure the connection string

Open `appsettings.json` and check the connection string for `ContosoPizzaDb`:

```json
"ConnectionStrings": {
  "ContosoDb": "Server=(localdb)\\MSSQLLocalDB;Database=ContosoPizzaDb;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

The key name in your file may differ; keep whatever name `Program.cs` reads. If you use SQL Server Express, change the server to `localhost\\SQLEXPRESS`. For a default SQL Server instance, use `localhost`.

### 3. Create the database

```bash
dotnet ef database update
```

This applies the migrations and creates the `ContosoPizzaDb` database with all tables. The application seeds the initial data automatically on startup when the tables are empty, and restarting never creates duplicates.

### 4. Run the application

```bash
dotnet run
```

Or press **Ctrl+F5** in Visual Studio (Start Without Debugging). The console shows the listening URLs, for example `https://localhost:7282`.

| URL | Page |
|---|---|
| `/` | Classic home page |
| `/app.html` | **ContosoPizza Management System** |

### 5. Browse the data in SSMS (optional)

Connect to `(localdb)\MSSQLLocalDB` with Windows Authentication and tick **Trust Server Certificate**, then expand **Databases → ContosoPizzaDb → Tables**.

---

## Using the application

Open `/app.html`. The top tab bar switches between sections without reloading the page.

1. **Dashboard**: overview cards and low-stock alerts. Use **Refresh** to reload.
2. **Menu**: search, filter and sort pizzas. Use the form to add or edit a pizza, and the row buttons to edit or delete.
3. **Inventory**: type a new stock value and click **Update**. Negative values are rejected. Status badges show *In stock*, *Low stock* or *Out of stock*.
4. **New Order**: pick or enter a customer, add pizza lines with quantities, optionally enter a coupon, click **Preview invoice**, then **Confirm order**.
5. **Orders**: filter by status, open an invoice (with print support) or cancel a confirmed order (stock is restored).
6. **Customers**: search by name or phone, add or edit customers, view order history.
7. **Reports**: daily sales, popular pizzas and summary figures.
8. **External Menu**: loads sample products from DummyJSON. If the request fails, an error message and a **Retry** button appear.

---

## Business rules

- **Money** uses `decimal`, rounded to 2 decimal places (`MidpointRounding.AwayFromZero`).
- **Invoice**: `subtotal = Σ(unit price × quantity)`; `tax = 18% × (subtotal − discount)`; `total = subtotal − discount + tax`.
- **Discounts**: one discount per order.
  - A valid, active **coupon** must exist and the subtotal must meet its minimum order amount.
  - Without a coupon, orders with a subtotal of **INR 1,500 or more** receive an automatic **5%** discount.
  - A coupon takes precedence over the automatic discount.
- **Validation**: negative prices, negative stock, non-numeric or non-positive quantities, unknown or unavailable pizzas, invalid coupons and insufficient ingredients all return clear `400`-level `ProblemDetails` errors.
- **Quantity** accepts numeric strings (for example `"2"`) and converts them to numbers before any calculation.
- **Stock status**: out of stock when quantity is `0`; low stock when quantity is at or below the ingredient's threshold.
- **Order confirmation** (single transaction): validate request, check ingredients, compute invoice, save the order with prices captured at order time, deduct stock, commit. After a successful commit only, a confirmation callback logs the order.
- **Cancellation** of a confirmed order restores the recipe stock.
- **Reports** count confirmed orders only. The daily report uses the UTC date.

---

## Sample invoice

| Pizza | Unit price (INR) | Qty | Amount (INR) |
|---|---:|---:|---:|
| Margherita Pizza | 299 | 2 | 598 |
| Farmhouse Pizza | 399 | 1 | 399 |
| Cheese Burst Pizza | 449 | 1 | 449 |
| **Subtotal** | | | **1,446.00** |

| Step | Amount (INR) |
|---|---:|
| Discount (coupon `SAVE10`, 10%) | 144.60 |
| Taxable amount | 1,301.40 |
| Tax (18%) | 234.25 |
| **Final payable** | **1,535.65** |

---

## Data model

```mermaid
erDiagram
    Pizza ||--o{ PizzaIngredient : "recipe"
    Ingredient ||--o{ PizzaIngredient : "used in"
    Customer ||--o{ Order : "places"
    Order ||--|{ OrderItem : "contains"
    Pizza ||--o{ OrderItem : "ordered as"

    Pizza {
        int Id
        string Name
        string Category
        string Size
        decimal Price
        bool IsAvailable
        bool IsLocal
    }
    Ingredient {
        int Id
        string Name
        string Unit
        decimal StockQuantity
        decimal LowStockThreshold
    }
    PizzaIngredient {
        int PizzaId
        int IngredientId
        decimal QuantityRequired
    }
    Customer {
        int Id
        string Name
        string Phone
        string Email
    }
    Order {
        int Id
        int CustomerId
        datetime CreatedAt
        string Status
        string CouponCode
        decimal Subtotal
        decimal Discount
        decimal Tax
        decimal Total
    }
    OrderItem {
        int Id
        int OrderId
        int PizzaId
        int Quantity
        decimal UnitPrice
    }
    Coupon {
        int Id
        string Code
        decimal Percent
        decimal MinOrderAmount
        bool IsActive
    }
```

Deleting a pizza that appears in order history is restricted, and deleting a customer keeps their orders (the customer reference is set to null).

---

## API reference

All endpoints return JSON. Errors use RFC 7807 `ProblemDetails`.

### Pizzas: `/api/Pizza`

| Method | Route | Description |
|---|---|---|
| GET | `/api/Pizza` | List pizzas. Query: `search`, `category`, `size`, `isAvailable`, `minPrice`, `maxPrice`, `sortBy` |
| GET | `/api/Pizza/{id}` | Get one pizza |
| POST | `/api/Pizza` | Create a pizza (price must not be negative) |
| PUT | `/api/Pizza/{id}` | Update a pizza |
| DELETE | `/api/Pizza/{id}` | Delete a pizza |

### Ingredients and inventory: `/api/Ingredients`

| Method | Route | Description |
|---|---|---|
| GET | `/api/Ingredients` | List ingredients. Query: `search`, `status` |
| GET | `/api/Ingredients/{id}` | Get one ingredient |
| POST | `/api/Ingredients` | Create an ingredient (duplicate name returns `409`) |
| PUT | `/api/Ingredients/{id}` | Update name, unit or threshold |
| PATCH | `/api/Ingredients/{id}/stock` | Set stock (negative values rejected) |
| DELETE | `/api/Ingredients/{id}` | Delete (`409` if used in a recipe) |
| GET | `/api/Ingredients/alerts` | Low-stock and out-of-stock ingredients |

### Orders: `/api/Orders`

| Method | Route | Description |
|---|---|---|
| POST | `/api/Orders/preview` | Calculate an invoice without saving or changing stock |
| POST | `/api/Orders` | Validate, confirm and save an order, deducting stock |
| GET | `/api/Orders` | List orders. Query: `status`, `from`, `to`, `customerId` |
| GET | `/api/Orders/{id}` | Get one order |
| GET | `/api/Orders/{id}/invoice` | Get the invoice |
| POST | `/api/Orders/{id}/cancel` | Cancel a confirmed order and restore stock |

Example request:

```json
POST /api/Orders
{
  "customer": { "name": "Asha", "phone": "9876543210", "email": "asha@example.com" },
  "couponCode": "SAVE10",
  "items": [
    { "pizzaId": 1, "quantity": 2 },
    { "pizzaId": 2, "quantity": 1 },
    { "pizzaId": 5, "quantity": 1 }
  ]
}
```

Pizza IDs depend on your seeded data; check `GET /api/Pizza` for the real values. Omitting both `customerId` and `customer` creates a guest order.

### Customers: `/api/Customers`

| Method | Route | Description |
|---|---|---|
| GET | `/api/Customers` | List customers. Query: `search` (name or phone) |
| GET | `/api/Customers/{id}` | Customer with order history |
| POST | `/api/Customers` | Create (phone must be 10 to 15 digits; duplicate phone returns `409`) |
| PUT | `/api/Customers/{id}` | Update |

### Dashboard and reports

| Method | Route | Description |
|---|---|---|
| GET | `/api/Dashboard` | Totals and low-stock alerts |
| GET | `/api/Reports/daily` | Daily sales (query: `date`) |
| GET | `/api/Reports/popular` | Popular pizzas by quantity sold |
| GET | `/api/Reports/summary` | Order count, revenue, average order value, cancelled orders |

### External API: `/api/External`

| Method | Route | Description |
|---|---|---|
| GET | `/api/External/products` | Sample products from DummyJSON (timeout, retries, `502` on failure) |

---

## Seed data

On first startup the database is seeded with:

- **8 pizzas**: Margherita, Farmhouse, Pepperoni, Veggie Supreme, Cheese Burst, BBQ Chicken, Mexican Green Wave, Paneer Tikka
- **Ingredients** with stock levels and low-stock thresholds, plus a **recipe** for every pizza
- **Coupons**: `SAVE10` (10%) and `WELCOME20` (20% on orders of at least INR 500)

Seeding runs only when the tables are empty, so restarts never duplicate data.

---

## Frontend concepts demonstrated

- Variables and scope with `const` and `let`, arrow functions and function declarations
- **Closures**: a toast notifier created with a closure, and closure-based discount calculators on the server (`DiscountFactory`) with independent state per instance
- **Callbacks**: order-confirmation notification
- **DOM manipulation**: dynamic tables, forms and invoice rendering without page reloads
- **Event delegation** for dynamically created edit, delete, view and cancel buttons
- Template literals, destructuring, spread and rest operators
- **Asynchronous JavaScript**: `fetch`, Promises, `async/await`, `try...catch`, JSON parsing, loading and error states, retry
- **Array methods**: `map` (rendering), `filter` (checks), `reduce` (client totals), `sort`
- Input validation and conversion of string inputs to numbers before calculation
- Output escaping to prevent XSS

On the C# side, the same ideas appear as LINQ (`Select`, `Where`, `GroupBy`, `Sum`, `OrderBy`), `async/await`, dependency injection and delegates (`Func<decimal, decimal>`).

---

## Acceptance checklist

| Test | Expected behaviour |
|---|---|
| Negative pizza price | Rejected with a validation error |
| Negative ingredient quantity | Stock update rejected, value unchanged |
| Order exceeding available ingredients | Rejected with a shortage list, inventory unchanged |
| Search for an unavailable pizza | "No pizzas found" message |
| External API request fails | Error message and Retry button |
| Delete a dynamically added pizza | Correct pizza removed |
| Refresh the browser | Menu, inventory and orders restored from SQL Server |
| Quantity sent as a string | Converted to a number before calculation |
| Two discount calculator instances | Independent state per instance |
| Apply a discount | Discount, tax and final total correct |
| Confirm an invalid order | Not confirmed, no stock deducted |
| Confirm a valid order | Order saved and ingredient stock deducted |
| Update ingredient stock | Low-stock and out-of-stock alerts refresh |
| Generate sales summary | Revenue and order statistics correct |

---

## Troubleshooting

| Problem | Fix |
|---|---|
| SSMS or the app reports a certificate error | Tick **Trust Server Certificate** in SSMS; keep `TrustServerCertificate=True` in the connection string |
| `dotnet ef` command not found | `dotnet tool install --global dotnet-ef` |
| Cannot connect to LocalDB | Run `sqllocaldb start MSSQLLocalDB`, and make sure the server name matches in both the app and SSMS |
| Tabs or buttons do nothing after changing JavaScript | Hard-refresh with **Ctrl+F5** to clear the cached `app.js` |
| `TaskCanceledException` pops up in Visual Studio | Harmless: a request was cancelled by the browser. Press F5, or run with **Ctrl+F5** (without the debugger) |
| `browserLink` errors in the browser console | Visual Studio's auto-refresh tool. Harmless; running without the debugger removes them |
| Dashboard empty after restart | Check that the connection string points to the same database you migrated |

---

## Roadmap

- Automated unit and integration tests (xUnit) covering the acceptance checklist
- Authentication and role-based access for administrators and store managers
- Local-time reporting instead of UTC
- Docker support for the API and SQL Server
- Pagination for large order and customer lists

---

## License

This project was built for learning purposes. Add a license of your choice (for example MIT) before reusing it publicly.
