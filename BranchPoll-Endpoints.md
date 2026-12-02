# BranchPollController Endpoints

Tüm endpoint'ler `[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]` ile korunur ve yanıtları standart `Result<T>` zarfı içinde döner. Kullanıcı kimliği (`UserId` / `ActingUserId`) her zaman token'daki `sub` / `ClaimTypes.NameIdentifier` claim'i üzerinden çözülür.

---

## 1. Şubenin Aktif Oylamalarını Getir
- **HTTP Metodu:** `GET`
- **Route:** `/api/branchpolls/branch/{branchId}`
- **Yetki:** Giriş yapmış kullanıcı (OpenIddict Bearer Token)
- **Response (`200 OK` - `Result<List<BranchPollDto>>`):**
```json
{
  "success": true,
  "data": [
    {
      "id": "b1981928-6b2c-4f24-8f30-3f9045ec8d10",
      "branchId": "8f8c47d1-4a7e-4b3b-99d1-62b1053b27e9",
      "categoryLabel": "SIRADAKİ ŞARKI",
      "question": "16:00 akustik saatinde hangi plak çalsın?",
      "subtitle": "Ana salon ses sistemi",
      "closesInMinutes": 25,
      "selectedOptionId": "d5b1024c-2a4a-4e28-8e44-29f2d8a17284",
      "voterInitials": ["Ahmet Yılmaz", "Mert Kaya"],
      "additionalVotersCount": 12,
      "isProximityVerified": true,
      "options": [
        {
          "id": "d5b1024c-2a4a-4e28-8e44-29f2d8a17284",
          "label": "Miles Davis — Kind of Blue",
          "votes": 8
        },
        {
          "id": "2c844a9e-0c18-4f63-9173-93cf215a0214",
          "label": "Chet Baker — Chet Baker Sings",
          "votes": 6
        }
      ]
    }
  ],
  "error": null
}
```

---

## 2. Yeni Oylama Oluştur
- **HTTP Metodu:** `POST`
- **Route:** `/api/branchpolls/branch/{branchId}`
- **Yetki:** Marka sahibi veya ilgili şubenin atanmış yöneticisi (`CanUserManageBranchAsync`)
- **Request Payload (`CreateBranchPollCommand`):** (`subtitle` opsiyoneldir, boş veya `null` gönderilebilir)
```json
{
  "categoryLabel": "SIRADAKİ ŞARKI",
  "question": "Akşamüstü seansında hangi liste çalsın?",
  "subtitle": "Teras ve iç mekan ortak yayın",
  "durationInMinutes": 45,
  "isProximityVerified": true,
  "options": [
    "Bill Evans Trio — Waltz for Debby",
    "Stan Getz — Jazz Samba",
    "Dave Brubeck — Time Out"
  ]
}
```
- **Response (`200 OK` - `Result<Guid>`):**
```json
{
  "success": true,
  "data": "b1981928-6b2c-4f24-8f30-3f9045ec8d10",
  "error": null
}
```
- **SignalR Yayını:** `branch:{branchId}` grubuna `BranchPollsChanged` olayı gönderilir (`{ branchId, pollId }`).

---

## 3. Oy Ver / Oy Değiştir / Oyu Geri Al
- **HTTP Metodu:** `POST`
- **Route:** `/api/branchpolls/{pollId}/vote`
- **Yetki:** İlgili şubede aktif check-in yapmış kullanıcı veya şube yöneticisi
- **Davranış:**
  - Kullanıcı henüz oy vermemişse seçilen şıkka oy eklenir (`selectedOptionId = optionId`).
  - Kullanıcı farklı bir şıkka tıklarsa oyu yeni şıkka taşınır (`selectedOptionId = optionId`).
  - Kullanıcı zaten seçili şıkkına tekrar tıklarsa oyu geri alınır (`selectedOptionId = null`).
- **Request Payload (`VoteBranchPollCommand`):**
```json
{
  "optionId": "d5b1024c-2a4a-4e28-8e44-29f2d8a17284"
}
```
- **Response (`200 OK` - `Result<VoteBranchPollResponseDto>`):**
```json
{
  "success": true,
  "data": {
    "pollId": "b1981928-6b2c-4f24-8f30-3f9045ec8d10",
    "selectedOptionId": "d5b1024c-2a4a-4e28-8e44-29f2d8a17284",
    "snapshot": {
      "branchId": "8f8c47d1-4a7e-4b3b-99d1-62b1053b27e9",
      "pollId": "b1981928-6b2c-4f24-8f30-3f9045ec8d10",
      "closesInMinutes": 24,
      "voterInitials": ["Ahmet Yılmaz", "Mert Kaya"],
      "additionalVotersCount": 12,
      "options": [
        {
          "id": "d5b1024c-2a4a-4e28-8e44-29f2d8a17284",
          "label": "Miles Davis — Kind of Blue",
          "votes": 8
        },
        {
          "id": "2c844a9e-0c18-4f63-9173-93cf215a0214",
          "label": "Chet Baker — Chet Baker Sings",
          "votes": 6
        }
      ]
    }
  },
  "error": null
}
```
- **SignalR Yayını:** `branch:{branchId}` grubundaki tüm bağlı istemcilere `PollVotesUpdated` olayı (`PollVotesUpdatedPayload`) gönderilir.

---

## 4. Oylamayı Sil (Soft Delete)
- **HTTP Metodu:** `DELETE`
- **Route:** `/api/branchpolls/{pollId}`
- **Yetki:** Marka sahibi veya ilgili şubenin atanmış yöneticisi
- **Response (`200 OK` - `Result<bool>`):**
```json
{
  "success": true,
  "data": true,
  "error": null
}
```
- **SignalR Yayını:** `branch:{branchId}` grubuna `BranchPollsChanged` olayı gönderilir (`{ branchId, pollId }`).
