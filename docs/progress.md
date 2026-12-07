# CommerceCore — İlerleme Durumu

> Bu dosya CommerceCore projesinin güncel ilerleme durumunu ve sıradaki hedeflerini takip eder.

## Mevcut Aşama
- **Aktif Aşama:** Aşama 1 — Catalog Service
- **Durum:** Aşama 0 (Architecture & Domain Design) tamamlandı.

## Sonraki Aşamalara Planlanan Bileşenler
Aşağıdaki bileşenler ilgili yol haritası aşamalarında devreye alınacaktır:
- YARP API Gateway ve merkezi Identity/JWT doğrulaması *(Aşama 7)*
- SignalR canlı bildirim altyapısı, React Frontend, OpenTelemetry ve CI/CD *(Aşama 6, 9, 10)*
- RabbitMQ, Outbox Pattern ve Saga orkestrasyonu *(Aşama 5)*
- `Catalog` toplu ürün fiyat/aktiflik doğrulama uç noktası *(Aşama 3-4 `Basket` & `Order` checkout entegrasyonu)*

## Aktif Görev Listesi — Aşama 1 (`Catalog Service`)
- [x] `docs/services/catalog.md` — Catalog API kontratı, entity/kurallar ve endpoint özeti
- [x] `CommerceCore.sln` + `Catalog` katman iskeleti (`Domain`, `Application`, `Infrastructure`, `API`)
- [ ] `docker-compose.yml` içinde PostgreSQL kurulumu ve EF Core migration
- [ ] Ürün & Kategori CRUD, validation, pagination/filtering/sorting ve global error handling
- [ ] Domain & handler unit testleri (`dotnet test`)

## Tamamlananlar
- [x] Dokümantasyon ve mimari takip düzeni (`docs/context.md`, `docs/progress.md`)
- [x] Aşama 0: MVP gereksinimleri (`requirements.md`), Context Map (`context-map.md`), Domain & Checkout (`domain-and-checkout.md`), İlk 3 ADR (`adrs.md`)

## Sıradaki Hedef
`Catalog.Infrastructure` katmanında PostgreSQL / EF Core entegrasyonunu tamamlamak ve `Catalog.API` uç noktalarını devreye almak.
