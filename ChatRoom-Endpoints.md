# ChatRoom Admin Endpoints

Tüm yeni Admin ChatRoom endpoint'leri `ApiControllerBase` üzerinden OpenIddict token doğrulaması (`[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]`) ve standart `Result<T>` zarfı kullanır.

---

## 1. Şubenin Public Sohbet Odalarını Listele (Admin)
**Endpoint:** `GET /api/chatrooms/branch/{branchId}/public`  
**Yetki:** Marka Sahibi veya Şube Yöneticisi (`CanUserManageBranchAsync`)  
**Query Parameters:**
- `searchTerm` (`string`, opsiyonel): Oda adına göre büyük/küçük harf duyarsız filtreleme

**Response:** `200 OK` (`Result<List<ChatRoomDto>>`)
```json
{
  "success": true,
  "data": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "name": "Genel Sohbet",
      "roomType": "Public",
      "branchId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "memberCount": 14,
      "onlineMemberCount": 5,
      "lastMessagePreview": "Herkese merhaba!",
      "lastMessageAt": "2026-12-02T16:10:00Z",
      "hasNew": true,
      "unreadCount": 2
    }
  ],
  "error": null
}
```

---

## 2. Şubede Yeni Public Sohbet Odası Oluştur (Admin)
**Endpoint:** `POST /api/chatrooms/branch/{branchId}/public`  
**Yetki:** Marka Sahibi veya Şube Yöneticisi (`CanUserManageBranchAsync`)  
**Açıklama:** Yeni bir `Public` oda oluşturur, oluşturan yöneticiyi üye yapar ve `branch:{branchId}` SignalR grubuna `BranchPublicRoomCreated` (`ChatRoomDto`) yayınlar.  
**Request Body:**
```json
{
  "name": "Canlı Müzik Gecesi"
}
```

**Response:** `200 OK` (`Result<Guid>`)
```json
{
  "success": true,
  "data": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "error": null
}
```

---

## 3. Sohbet Odası Adını Güncelle (Admin)
**Endpoint:** `PUT /api/chatrooms/{roomId}`  
**Yetki:** Marka Sahibi veya Şube Yöneticisi (`CanUserManageBranchAsync`)  
**Açıklama:** Oda adını günceller; `chatroom:{roomId}` ve `branch:{branchId}` SignalR gruplarına `ChatRoomUpdated` yayınlar.

**Request Body:**
```json
{
  "name": "Güncellenmiş Oda Adı"
}
```

**Response:** `200 OK` (`Result<UpdateChatRoomResult>`)
```json
{
  "success": true,
  "data": {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "branchId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "name": "Güncellenmiş Oda Adı"
  },
  "error": null
}
```

---

## 4. Oda İçi Mesaj / Kullanıcı Mesajları Arama (Admin)
**Endpoint:** `GET /api/chatrooms/{roomId}/messages/search`  
**Yetki:** Marka Sahibi veya Şube Yöneticisi (`CanUserManageBranchAsync`)  
**Query Parameters:**
- `searchTerm` (`string`, opsiyonel): Mesaj içeriğinde büyük/küçük harf duyarsız arama
- `senderUserId` (`Guid`, opsiyonel): Belirli kullanıcının odadaki tüm mesajlarını listeleme
- `PageNumber` (`int`, opsiyonel, varsayılan: `1`)
- `PageSize` (`int`, opsiyonel, varsayılan: `10`)

**Response:** `200 OK` (`Result<PaginatedResponse<ChatRoomMessageDto>>`)

---

## 5. Odada Mesaj Yazan Kullanıcıları Arama (Admin)
**Endpoint:** `GET /api/chatrooms/{roomId}/users/search`  
**Yetki:** Marka Sahibi veya Şube Yöneticisi (`CanUserManageBranchAsync`)  
**Query Parameters:**
- `query` (`string`, opsiyonel): Kullanıcı adı / ad / soyad arama metni

**Response:** `200 OK` (`Result<List<ChatRoomSearchUserDto>>`)

---

## 6. Tekil Mesaj Sil (Admin Moderasyon)
**Endpoint:** `DELETE /api/chatrooms/{roomId}/messages/{messageId}`  
**Yetki:** Marka Sahibi veya Şube Yöneticisi (`CanUserManageBranchAsync`)  
**Açıklama:** Mesajı soft-delete eder ve `chatroom:{roomId}` grubuna `MessageDeleted` yayınlar.  
**Response:** `200 OK` (`Result<bool>`)

---

## 7. Kullanıcının Odadaki Tüm Mesajlarını Sil (Admin Moderasyon)
**Endpoint:** `DELETE /api/chatrooms/{roomId}/users/{userId}/messages`  
**Yetki:** Marka Sahibi veya Şube Yöneticisi (`CanUserManageBranchAsync`)  
**Açıklama:** Kullanıcının yalnızca ilgili odadaki aktif mesajlarını soft-delete eder ve `chatroom:{roomId}` grubuna `UserMessagesDeleted` yayınlar.  
**Response:** `200 OK` (`Result<DeleteUserChatMessagesResponse>`)
```json
{
  "success": true,
  "data": {
    "deletedCount": 5
  },
  "error": null
}
```

---

## 8. Kullanıcıyı Şubeden Süreli / Süresiz Banla
**Endpoint:** `POST /api/branches/{branchId}/blacklist`  
**Yetki:** Marka Sahibi veya Şube Yöneticisi (`CanUserManageBranchAsync` — kendisi, marka sahibi veya diğer yöneticiler banlanamaz; aktif ban varsa güncellenir)  
**Request Body:**
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "reason": "Kurallara aykırı davranış",
  "finishTime": "2026-12-03T19:00:00Z"
}
```
*(Not: `finishTime: null` gönderildiğinde süresiz ban uygulanır.)*

---

## 9. Sohbet Odasını Sil (Admin)
**Endpoint:** `DELETE /api/chatrooms/{roomId}`  
**Yetki:** Marka Sahibi veya Şube Yöneticisi (`CanUserManageBranchAsync`)  
**Açıklama:** Şubedeki `Public` sohbet odasını soft-delete eder (`IsDeleted = true`); `chatroom:{roomId}` ve `branch:{branchId}` SignalR gruplarına `ChatRoomDeleted` (`{ roomId, branchId }`) yayınlar.  
**İş Kuralları:**
- Yalnızca `RoomType.Public` odalar bu endpoint ile silinebilir (`400 Bad Request`).
- Şubede en az 1 aktif `Public` sohbet odası kalması zorunludur. Şubedeki son aktif `Public` oda silinmeye çalışıldığında `400 Bad Request` (`ChatRoomDomainException`) döner.

**Response:** `200 OK` (`Result<DeleteChatRoomResult>`)
```json
{
  "success": true,
  "data": {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "branchId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
  },
  "error": null
}
```
**Hata Durumları:**
- `400 Bad Request`: Oda `Public` değilse veya şubedeki son aktif `Public` sohbet odasıysa
- `401 Unauthorized` / `403 Forbidden`: Kullanıcının şube yönetim yetkisi yoksa
- `404 Not Found`: Oda bulunamadıysa veya zaten silinmişse
