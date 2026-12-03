# BranchUsers Endpoints

Bu doküman, şube kullanıcı yönetimi (`BranchUsersController`) ve ilgili şube moderasyon (`BranchBlacklistController`) endpoint sözleşmelerini açıklar.

**Yetki Modeli (`Owner > Manager > Staff > Customer`):**
- `BrandOwner` (rank: `3`): Şubede tam yetkili. Kendisi hariç `Manager`, `Staff` ve `Customer` rollerini yönetebilir ve uzaklaştırabilir/banlayabilir.
- `Manager` (rank: `2`): Şube yönetim ve moderasyon yetkisine sahiptir. Yalnızca kendinden düşük yetkili kullanıcılar (`Staff`, `Customer`) üzerinde rol güncelleme (`Customer` ↔ `Staff`) ve uzaklaştırma/banlama yapabilir.
- `Staff` (rank: `1`): Şube kadrosu rozetine sahiptir, moderasyon/yönetim yetkisi yoktur.
- `Customer` (rank: `0`): Standart müşteri.

**Kimlik Doğrulama:** Tüm endpoint'ler `[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]` ile korunur. İşlemi yapan kullanıcı kimliği daima Bearer token claim'lerinden (`sub` / `NameIdentifier`) okunur.

---

## 1. Şube Kullanıcılarını Listeleme

- **HTTP Metodu & Route:** `GET /api/branches/{branchId}/users`
- **Yetki:** `BrandOwner` veya `Manager`
- **Query Parametreleri:**
  - `PageNumber` (`int`, varsayılan: `1`)
  - `PageSize` (`int`, varsayılan: `20`, maks: `100`)
  - `filter` (`All | Customer | Manager | Staff | Banned`, varsayılan: `All`)
  - `searchTerm` (`string`, opsiyonel — `UserName`, `FirstName`, `LastName` ve tam ad üzerinde büyük/küçük harf duyarsız `ILike` arama)
- **Sıralama:** Aktif kullanıcılar üstte (`BrandOwner` → `Manager` → `Staff` → `Customer`), aktif `Blacklist` (`isBanned = true`) kullanıcıları alt grupta listelenir.

**Response (`200 OK` — `Result<PaginatedResponse<BranchUserListItemDto>>`):**
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
        "userName": "ahmetyilmaz",
        "firstName": "Ahmet",
        "lastName": "Yılmaz",
        "fileId": null,
        "role": "Manager",
        "roleRank": 2,
        "isBrandOwner": false,
        "isCheckedIn": true,
        "isOnline": true,
        "lastSeenAt": "2026-12-03T11:00:00Z",
        "isBanned": false,
        "activeBan": null
      }
    ],
    "pageNumber": 1,
    "pageSize": 20,
    "totalCount": 1,
    "totalPages": 1,
    "hasPreviousPage": false,
    "hasNextPage": false
  },
  "error": null
}
```

---

## 2. Şube Kullanıcı Detayı

- **HTTP Metodu & Route:** `GET /api/branches/{branchId}/users/{userId}`
- **Yetki:** `BrandOwner` veya `Manager`
- **Response (`200 OK` — `Result<BranchUserDetailDto>`):**
```json
{
  "success": true,
  "data": {
    "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "userName": "ahmetyilmaz",
    "firstName": "Ahmet",
    "lastName": "Yılmaz",
    "fileId": null,
    "role": "Staff",
    "roleRank": 1,
    "isBrandOwner": false,
    "isCheckedIn": true,
    "isOnline": true,
    "lastSeenAt": "2026-12-03T11:00:00Z",
    "checkedInAt": "2026-12-03T10:30:00Z",
    "isBanned": false,
    "activeBan": null,
    "isSelf": false,
    "canManageRole": true,
    "canModerate": true,
    "assignableRoles": ["Customer", "Staff", "Manager"]
  },
  "error": null
}
```

---

## 3. Şube Kullanıcı Rolünü Güncelleme

- **HTTP Metodu & Route:** `PUT /api/branches/{branchId}/users/{userId}/role`
- **Yetki:** `BrandOwner` veya `Manager` (`actingRank > targetCurrentRank` ve `actingRank > targetNewRank` zorunludur)
- **Request Body:**
```json
{
  "role": "Manager"
}
```
  - Kabul edilen değerler: `"Customer"`, `"Staff"`, `"Manager"` (`"BrandOwner"` atanamaz).
  - Aktif banı olan bir kullanıcıya `Staff` veya `Manager` rolü atanamaz (`400 Bad Request`).
- **Response (`200 OK` — `Result<BranchUserDetailDto>`):** Güncel kullanıcı detayını döner.

---

## 4. İlişkili Moderasyon Endpoint'leri (`BranchBlacklistController`)

- **Uzaklaştırma (Süreli) / Banlama (Kalıcı):** `POST /api/branches/{branchId}/blacklist`
  - Payload: `{ "userId": "GUID", "reason": "string", "finishTime": "ISO-8601 | null" }`
  - `finishTime != null`: Süreli uzaklaştırma.
  - `finishTime == null`: Kalıcı banlama.
  - Yetki hiyerarşisi (`actingRank > targetRank`) zorunludur; yasaklanan `Manager` veya `Staff` kullanıcısının şube kadro rolü otomatik temizlenir.
- **Yasak / Uzaklaştırma Kaldırma:** `DELETE /api/branches/{branchId}/blacklist/{userId}`
  - Aktif yasak/uzaklaştırma kaydını sonlandırır.
