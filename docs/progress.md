# CommerceCore — İlerleme Durumu

> Bu dosya CommerceCore projesinin güncel ilerleme durumunu ve sıradaki hedeflerini takip eder.

## Mevcut Aşama
- **Aktif Aşama:** Aşama 1 — Catalog Service (Kodlamaya Geçiş)
- **Durum:** Aşama 0 (1. Hafta — Architecture & Domain Design) tamamlandı.

## Şimdilik Ertelenenler (Odak Dağıtmamak İçin)
Aşağıdaki konular sırası gelene kadar düşünülmeyecek:
- YARP API Gateway, Identity/JWT (ilk servislerde basit test kimliği yeterli)
- SignalR, React Frontend, OpenTelemetry, CI/CD
- Outbox Pattern & Saga (`Catalog`, `Inventory` ve `Basket` oturduktan sonra gelecek)

## Aktif Görev Listesi — Aşama 1 (`Catalog Service`)
- [ ] `docs/services/catalog.md` — Catalog API kontratı, entity/kurallar ve endpoint özeti
- [ ] `CommerceCore.sln` + `Catalog` katman iskeleti (`Domain`, `Application`, `Infrastructure`, `API`)
- [ ] `docker-compose.yml` içinde PostgreSQL kurulumu ve EF Core migration
- [ ] Ürün & Kategori CRUD, validation, pagination/filtering/sorting ve global error handling
- [ ] Domain & handler unit testleri (`dotnet test`)

## Tamamlananlar
- [x] Dokümantasyon ve mimari takip düzeni (`docs/context.md`, `docs/progress.md`)
- [x] Hafta 1 (Aşama 0): MVP gereksinimleri (`requirements.md`), Context Map (`context-map.md`), Domain & Checkout (`domain-and-checkout.md`), İlk 3 ADR (`adrs.md`)

## Sıradaki Hedef
`docs/services/catalog.md` kontratını netleştirip `CommerceCore.sln` ve `Catalog.Domain` katmanından başlayarak ilk çalışan servisi ayağa kaldırmak.
