# CommerceCore — Domain Modelleri ve Checkout Akışı

Bu doküman sistemdeki temel entity'lerin sınırlarını, değişmez iş kurallarını (invariants) ve Checkout sürecindeki senkron/asenkron adımları tanımlar.

---

## 1. Domain / Entity Özeti (Servis Bazlı)

Her entity yalnızca kendi servisinin veritabanında yaşar; servisler arası foreign key yoktur (`ProductId`, `OrderId`, `CustomerId` yalnızca referans ID'dir).

### `Catalog` (PostgreSQL)
- **`Product`:** `Id`, `Name`, `Description`, `Price`, `CategoryId`, `SKU`, `IsActive`, `CreatedAt`
  - *Kurallar:* `Price > 0`, `Name` ve `SKU` boş olamaz; pasif (`IsActive = false`) ürünlerle yeni sipariş oluşturulamaz.
- **`Category`:** `Id`, `Name`
  - *Kurallar:* `Name` boş olamaz ve benzersizdir.

### `Basket` (Redis — `basket:{userId}`)
- **`Basket`:** `UserId`, `Items` (`List<BasketItem>`), `UpdatedAt`, `TTL` *(7 gün)*
- **`BasketItem`:** `ProductId`, `Quantity`
  - *Kurallar:* `Quantity > 0`. Sepette ürün fiyatı veya stok bilgisi tutulmaz; bunlar checkout anında doğrulanır.

### `Inventory` (PostgreSQL)
- **`InventoryItem`:** `ProductId`, `AvailableQuantity`, `ReservedQuantity`, `Version`
  - *Kurallar:* `AvailableQuantity >= 0`, `ReservedQuantity >= 0`. Eşzamanlı güncelleme çakışmaları `Version` (optimistic locking) ile yakalanır.
- **`StockReservation`:** `Id`, `OrderId`, `ProductId`, `Quantity`, `Status` (`Reserved`, `Released`, `Committed`), `ExpiresAt`, `CreatedAt`
  - *Kurallar:* `Quantity > 0`. Aynı `OrderId` için mükerrer rezervasyon oluşturulmaz (idempotency).

### `Order` (PostgreSQL) — *Aggregate Root: `Order`*
- **`Order`:** `Id`, `CustomerId`, `Status`, `TotalPrice`, `CreatedAt`
- **`OrderItem`:** `Id`, `OrderId`, `ProductId`, `ProductName`, `UnitPrice`, `Quantity`
  - *Kurallar:*
    - Boş (`Items.Count == 0`) sipariş oluşturulamaz/onaylanamaz.
    - `OrderItem`, sipariş anındaki `ProductName` ve `UnitPrice` bilgisini **snapshot** olarak saklar; katalogdaki sonraki değişikliklerden etkilenmez.
    - `TotalPrice` dışarıdan doğrudan set edilemez; yalnızca kalemlerden hesaplanır.
    - `OrderItem`, `Order` Aggregate Root'u dışında tek başına güncellenemez.

### `Identity` (PostgreSQL — ASP.NET Core Identity)
- **`User`:** `Id`, `Email`, `PasswordHash`, `FullName`, `Roles` (`Customer`, `Admin`), `CreatedAt`

---

## 2. Sipariş Durum Geçişleri (`Order` Aggregate)

```text
[*] ──▶ Pending ──(StockReserved)──────────▶ Confirmed ──▶ Preparing ──▶ Shipped ──▶ Delivered
            │                                    │            │
            └──(StockReservationFailed / İptal)──┴────────────┴──▶ Cancelled
```

- İptal edilmiş (`Cancelled`) sipariş tekrar onaylanamaz.
- Teslim edilmiş (`Delivered`) sipariş iptal edilemez veya `Preparing` durumuna dönemez.

---

## 3. Checkout Akışı (Senkron HTTP vs Asenkron RabbitMQ)

### A. Mutlu Yol (`StockReserved → Confirmed`)
```text
[1. Sync HTTP]  Client ──POST /api/orders/checkout──▶ Order
[2. Sync HTTP]  Order  ──GET /basket/{userId}───────▶ Basket       (Sepeti oku; boşsa 400 dön)
[3. Sync HTTP]  Order  ──GET/POST validate──────────▶ Catalog      (Aktiflik & güncel fiyatı doğrula)
[4. Local TX]   Order  ──INSERT Order(Pending) + Outbox(OrderCreated)──▶ Order DB
[5. Sync HTTP]  Order  ──DELETE /basket/{userId}────▶ Basket       (Sepeti temizle)
                Order  ──202/201 (orderId, Pending)─▶ Client       (HTTP isteği burada biter)

--- Arka Plan (Async RabbitMQ — Eventual Consistency) ---
[6. Async]      Order        ══OrderCreated══════════▶ RabbitMQ ══▶ Inventory (Optimistic locking ile stok ayır)
[7. Async]      Inventory    ══StockReserved═════════▶ RabbitMQ ══▶ Order     (Durumu Confirmed yap)
[8. Async]      Order        ══OrderConfirmed════════▶ RabbitMQ ══▶ Notification ──SignalR──▶ Client
```

### B. Yetersiz Stok Akışı (`StockReservationFailed → Cancelled`)
```text
[6. Async]      Order        ══OrderCreated══════════▶ RabbitMQ ══▶ Inventory (Yetersiz stok veya çakışma sonrası stok 0)
[7. Async]      Inventory    ══StockReservationFailed▶ RabbitMQ ══▶ Order     (Durumu Cancelled yap)
[8. Async]      Order        ══OrderCancelled════════▶ RabbitMQ ══▶ Notification ──SignalR──▶ Client
```

### C. Onaylı Siparişin Kullanıcı Tarafından İptali
```text
[1. Sync HTTP]  Client ──POST /api/orders/{id}/cancel─▶ Order (Pending/Confirmed/Preparing kontrolü → Cancelled + Outbox)
[2. Async]      Order  ══OrderCancelled══════════════▶ RabbitMQ ══▶ Inventory    (Rezerve stoğu AvailableQuantity'ye iade et)
                                                                └──▶ Notification ──SignalR──▶ Client
```

> **Tasarım Notu:** `5. adım`da sepet `Pending` anında temizlenir (senkron akışta `Order` ile `Basket` birbirini event ile beklemez). Eğer stok yetersizliği sık yaşanırsa kullanıcı deneyimi için sepet temizliği ileride `OrderConfirmed` event'ine taşınabilir.
