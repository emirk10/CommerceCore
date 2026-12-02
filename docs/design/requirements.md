# CommerceCore — MVP Gereksinimleri (`Requirements`)

Bu doküman CommerceCore ilk sürümünün (MVP) fonksiyonel, fonksiyonel olmayan gereksinimlerini ve kapsam sınırlarını netleştirir. Context'i şişirmemek için yalnızca çekirdek ihtiyaçlar listelenmiştir.

---

## 1. Kapsam Sınırları

### İlk Sürümde Var (MVP)
- Kullanıcı kaydı, girişi ve rol bazlı yetkilendirme (`Customer`, `Admin`)
- Ürün ve kategori yönetimi, filtreleme/sayfalama ile ürün listeleme
- Kullanıcıya özel geçici alışveriş sepeti (Redis)
- Sepetten checkout, Catalog üzerinden fiyat doğrulama ve sipariş oluşturma
- Eşzamanlılığa dayanıklı stok yönetimi ve stok rezervasyonu
- Sipariş yaşam döngüsü (`Pending → Confirmed / Cancelled → Preparing → Shipped → Delivered`)
- Sipariş durumu değişikliklerinin kullanıcıya canlı (SignalR) iletilmesi
- Sanal/simüle ödeme akışı (gerçek ödeme entegrasyonu yok)

### İlk Sürümde Kapsam Dışı
- Çoklu satıcı / pazaryeri modeli
- Gerçek ödeme kuruluşu entegrasyonu, iade / geri ödeme
- Kupon, kampanya, indirim motoru
- Gelişmiş kargo entegrasyonları, çoklu para birimi
- Öneri/kişiselleştirme, gelişmiş analitik, Kubernetes / çok bölgeli deployment

---

## 2. Roller (Aktörler)

| Rol | Temel Yetkiler |
|---|---|
| **Customer** | Kayıt/giriş, ürünleri görüntüleme, sepet yönetimi, checkout, kendi sipariş geçmişini ve canlı sipariş durumunu görme, uygun durumdaki siparişi iptal etme |
| **Admin** | Kategori ve ürün CRUD (aktif/pasif dahil), stok miktarı tanımlama/güncelleme, sipariş durumunu ilerletme (`Preparing`, `Shipped`, `Delivered`) |

---

## 3. Fonksiyonel Gereksinimler

### `FR-01` Kimlik Doğrulama ve Yetkilendirme (`Identity`)
- Kullanıcı e-posta ve parola ile kayıt olup giriş yapabilmelidir.
- Başarılı girişte JWT access token ve refresh token üretilmelidir.
- Rol bazlı erişim (`Customer`, `Admin`) korunmalıdır.
- *(Geliştirme sırası gereği ilk servis iskeletlerinde test kimliği kullanılacak, Aşama 7'de merkezi Identity/Gateway bağlanacaktır.)*

### `FR-02` Ürün ve Kategori Yönetimi (`Catalog`)
- Admin yeni kategori ve ürün oluşturabilmeli, ürün bilgilerini/fiyatını güncelleyebilmeli, ürünü aktif/pasif yapabilmelidir.
- Kullanıcılar aktif ürünleri sayfalama (pagination), kategori filtresi ve sıralama ile listeleyebilmeli, ürün detayını görebilmelidir.
- Catalog servisi stok miktarını tutmaz; fiyat güncellendiğinde cache invalidation için `ProductUpdated` event'i yayınlayabilir.

### `FR-03` Stok Yönetimi ve Rezervasyon (`Inventory`)
- Admin ürün bazında mevcut stok miktarını tanımlayabilmeli ve güncelleyebilmelidir.
- Sipariş oluşturulduğunda (`OrderCreated` event'i) ilgili ürünler için stok rezervasyonu yapılmalıdır.
- Stok yeterliyse rezervasyon kaydedilip `StockReserved`, yetersizse `StockReservationFailed` yayınlanmalıdır.
- Sipariş iptal edildiğinde (`OrderCancelled`) veya rezervasyon süresi (`ExpiresAt`) dolduğunda ayrılan stok serbest bırakılmalıdır.
- Son ürün için eşzamanlı isteklerde tutarsızlık (overselling) engellenmelidir.

### `FR-04` Alışveriş Sepeti (`Basket`)
- Giriş yapmış kullanıcı sepetine ürün ekleyebilmeli, miktar güncelleyebilmeli, ürün çıkarabilmeli ve sepeti temizleyebilmelidir.
- Sepet verisi geçici olarak Redis'te (`basket:{userId}`, TTL'li) tutulmalıdır.
- Sepetteki fiyat bilgisi güvenilir kaynak kabul edilmez; checkout anında güncel fiyatlar `Catalog` servisinden senkron HTTP ile doğrulanmalıdır.

### `FR-05` Sipariş ve Checkout Süreci (`Order`)
- Kullanıcı sepetten checkout başlatabilmelidir; boş sepetle sipariş oluşturulamaz.
- Sipariş oluşturulurken ürün adı ve birim fiyatı sipariş kalemine (`OrderItem`) **snapshot** olarak kaydedilir; sonradan katalog fiyatı değişse bile eski sipariş etkilenmez.
- Sipariş başlangıçta `Pending` durumunda oluşturulur; `StockReserved` ile `Confirmed`, `StockReservationFailed` ile `Cancelled` olur.
- Sipariş toplam tutarı yalnızca `OrderItem` kalemlerinden hesaplanır, dışarıdan doğrudan değiştirilemez.
- Geçersiz durum geçişleri domain kurallarınca engellenmelidir (ör. iptal edilmiş sipariş onaylanamaz, teslim edilmiş sipariş hazırlanmaya dönemez).
- Kullanıcı kendi sipariş geçmişini ve tekil sipariş detayını görüntüleyebilmelidir.

### `FR-06` Canlı Sipariş Bildirimleri (`Notification`)
- Sipariş onaylandığında, iptal edildiğinde veya kargoya verildiğinde kullanıcıya SignalR Hub üzerinden anlık bildirim iletilmelidir.
- Bildirimler yalnızca kimliği doğrulanmış ilgili kullanıcıya (`user:{userId}` grubu) gönderilmelidir.
- Bildirimler kullanıcı deneyimi içindir; kalıcı sipariş durumunun tek kaynağı `Order` servisidir.

---

## 4. Fonksiyonel Olmayan Gereksinimler

- **`NFR-01` Veri Sahipliği ve İzolasyon:** Her servis kendi veritabanının sahibidir; servisler arası doğrudan veritabanı erişimi yasaktır.
- **`NFR-02` Dağıtık Güvenilirlik:** Asenkron event akışlarında en-az-bir-kez teslimat varsayılır; Outbox Pattern, Idempotent Consumer, Retry ve Dead Letter Queue (DLQ) ile mesaj kaybı ve çift işleme önlenir.
- **`NFR-03` Eşzamanlılık:** Stok rezervasyonunda race condition'a karşı optimistic locking / atomik kontrol uygulanır.
- **`NFR-04` Güvenlik:** Sepet ve sipariş işlemlerinde kullanıcı kimliği istemci payload'ından değil doğrulanmış authentication context'ten alınır; kullanıcı yalnızca kendi verisine erişebilir.
- **`NFR-05` Test ve Gözlemlenebilirlik:** Domain kuralları unit testlerle, altyapı Testcontainers entegrasyon testleriyle doğrulanır; istekler Correlation ID üzerinden Serilog ve OpenTelemetry ile izlenebilir.
- **`NFR-06` Taşınabilirlik:** Tüm servisler ve bağımlılıklar (PostgreSQL, Redis, RabbitMQ) Docker Compose ile local ortamda tek düzen içinde ayağa kalkabilmelidir.

---

## 5. MVP Kabul Senaryoları
1. **Mutlu Yol:** `Kayıt/Giriş → Ürün Listeleme → Sepete Ekleme → Checkout (Fiyat Doğrulama) → Pending Order → Stok Rezervasyonu → Order Confirmed → SignalR Canlı Bildirimi`
2. **Yetersiz Stok:** `Checkout → Pending Order → StockReservationFailed → Order Cancelled → SignalR İptal Bildirimi`
3. **Eşzamanlılık Yarışı:** Son `1` adet stok için 2 kullanıcı aynı anda checkout yaptığında yalnızca biri `Confirmed`, diğeri `Cancelled` sonucunu almalıdır.
