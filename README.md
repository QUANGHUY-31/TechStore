Quy trình làm việc hằng ngày
Mỗi người làm trên nhánh riêng, ví dụ bạn làm Auth:
git switch main
git pull origin main
git switch -c feature/auth

Sau khi hoàn thành một phần và build thành công:
git add .
git commit -m "Implement authentication"
git push -u origin feature/auth

Lên GitHub tạo Pull Request từ feature/auth vào main, để người còn lại xem rồi merge. Người làm Catalog tạo nhánh riêng như feature/catalog.
Quy ước cho nhóm hai người: bạn phụ trách Entity, Configuration và tạo migration. Người còn lại đề xuất thay đổi database cho bạn; sau khi migration được merge, họ pull code rồi chạy Update-Database. Cách này giúp hạn chế xung đột ở migration và ModelSnapshot.

## Nhà cung cấp và nhập kho

Nhân viên kho (`WAREHOUSE_STAFF`) được tra cứu nhà cung cấp, xem phiếu nhập và tạo phiếu nháp. `OWNER` và `ADMIN` quản lý nhà cung cấp, sửa, hủy và xác nhận phiếu nhập. Tồn kho chỉ tăng khi xác nhận thành công.

| Endpoint | Chức năng |
| --- | --- |
| `GET /api/v1/suppliers` | Phân trang, tìm theo tên/điện thoại/email, lọc `status=ACTIVE/INACTIVE` |
| `GET /api/v1/suppliers/{id}` | Chi tiết nhà cung cấp |
| `POST /api/v1/suppliers` | Tạo mới, trả `201` và `Location` |
| `PUT /api/v1/suppliers/{id}` | Thay thế tên, liên hệ, địa chỉ và trạng thái |
| `DELETE /api/v1/suppliers/{id}` | Chuyển sang `INACTIVE`, trả `204` |
| `GET /api/v1/goods-receipts` | Phân trang, tìm mã phiếu/tên nhà cung cấp, lọc `supplierId`, `status`, `fromDate`, `toDate` |
| `GET /api/v1/goods-receipts/{id}` | Chi tiết nhà cung cấp, người tạo và các dòng hàng |
| `POST /api/v1/goods-receipts` | Tạo Draft, trả `201` và `Location` |
| `PUT /api/v1/goods-receipts/{id}` | Thay thế thông tin và toàn bộ danh sách hàng của Draft |
| `POST /api/v1/goods-receipts/{id}/complete` | Hoàn thành Draft, cộng tồn kho và ghi lịch sử, trả chi tiết phiếu |
| `POST /api/v1/goods-receipts/{id}/cancel` | Hủy Draft, trả `204` |

Danh sách dùng `pageNumber`, `pageSize`, `searchTerm`, `sortBy`, `isDescending` của `PagedQuery`. Nhà cung cấp hỗ trợ sắp xếp `name` (mặc định), `createdAt`, `updatedAt`; phiếu nhập sắp xếp theo `createdAt`. Không truyền trạng thái thì lấy tất cả trạng thái. Bộ lọc ngày phiếu nhập áp dụng lên **CreatedAt**, gồm cả hai mốc và quy đổi về UTC; truyền đầy đủ thời gian/múi giờ khi cần lọc chính xác.

Tạo/cập nhật phiếu nhận `supplierId`, `note` tùy chọn và `items` gồm `variantId`, `quantity > 0`, `unitCost >= 0`. Không được trùng biến thể. Đơn giá làm tròn 2 chữ số thập phân (`12.345` thành `12.35`), `lineTotal` tính từ đơn giá đã làm tròn. Mã phiếu có dạng `GR-yyyyMMdd-<GUID 32 ký tự>`, được bảo vệ bởi unique index.

Draft chưa đổi tồn kho. Khi hoàn thành, hệ thống kiểm tra lại nhà cung cấp và mọi biến thể còn `ACTIVE`; nếu đã ngừng hoạt động trả `409` và yêu cầu sửa phiếu. Phiếu `Completed`/`Cancelled` không được sửa, hoàn thành hoặc hủy tiếp. Hoàn thành sử dụng transaction SQL Server, khóa phiếu và tồn kho, kiểm tra `Inventory.Version`; lỗi sẽ rollback cả trạng thái, tồn kho và lịch sử. Tồn kho chưa tồn tại được tạo với `Reserved = 0`, `LowStockThreshold = 0`.

## Cấu hình VNPAY Sandbox

Không lưu thông tin merchant hoặc HashSecret trong `appsettings.json` hay commit vào Git. Cấu hình bằng User Secrets:

```powershell
dotnet user-secrets set "VnPay:vnp_TmnCode" "<merchant-code>" --project TechStoreWebApi.csproj
dotnet user-secrets set "VnPay:vnp_HashSecret" "<hash-secret>" --project TechStoreWebApi.csproj
dotnet user-secrets set "VnPay:ReturnUrl" "<frontend-return-url>" --project TechStoreWebApi.csproj
```

Có thể dùng environment variables thay thế: `VnPay__vnp_TmnCode`, `VnPay__vnp_HashSecret` và `VnPay__ReturnUrl`. Cần cấu hình `ReturnUrl` riêng trước khi khởi tạo thanh toán qua trình duyệt; không dùng IPN URL làm Return URL. Đăng ký chính xác IPN URL `https://opossum-ouch-sesame.ngrok-free.dev/api/payment/vnpay-ipn` với VNPAY và đảm bảo địa chỉ ngrok đang chuyển tiếp đến API.

## GHN Sandbox

Trong `appsettings.json` ở môi trường local, tự điền các key `Ghn:ApiToken`, `Ghn:ShopId`, `Ghn:PickupDistrictId`, `Ghn:FromAddress`, `Ghn:FromWardName`, `Ghn:FromDistrictName`, `Ghn:FromProvinceName`, `Ghn:CancelReasonCode` và `Ghn:WebhookSecret`. Các trường `From*` được gửi tường minh trong request tạo đơn theo mô hình địa chỉ legacy; `PickupDistrictId` cũng được dùng làm `from_district` khi tra dịch vụ. `ApiBaseUrl` mặc định trỏ tới GHN Sandbox; không đổi sang Production khi đang kiểm thử. Không commit token hoặc webhook secret. Có thể dùng User Secrets thay cho appsettings:

```powershell
dotnet user-secrets set "Ghn:ApiToken" "<ghn-sandbox-token>" --project TechStoreWebApi.csproj
dotnet user-secrets set "Ghn:ShopId" "<ghn-shop-id>" --project TechStoreWebApi.csproj
dotnet user-secrets set "Ghn:PickupDistrictId" "<ghn-pickup-district-id>" --project TechStoreWebApi.csproj
dotnet user-secrets set "Ghn:FromAddress" "<sender-street-address>" --project TechStoreWebApi.csproj
dotnet user-secrets set "Ghn:FromWardName" "<legacy-ward-name>" --project TechStoreWebApi.csproj
dotnet user-secrets set "Ghn:FromDistrictName" "<legacy-district-name>" --project TechStoreWebApi.csproj
dotnet user-secrets set "Ghn:FromProvinceName" "<legacy-province-name>" --project TechStoreWebApi.csproj
dotnet user-secrets set "Ghn:CancelReasonCode" "<ghn-cancel-reason-code>" --project TechStoreWebApi.csproj
dotnet user-secrets set "Ghn:WebhookSecret" "<random-secret-at-least-32-bytes>" --project TechStoreWebApi.csproj
```

Environment variables tương ứng dùng dạng `Ghn__ApiToken`, `Ghn__ShopId`, `Ghn__PickupDistrictId`, `Ghn__FromAddress`, `Ghn__FromWardName`, `Ghn__FromDistrictName`, `Ghn__FromProvinceName`, `Ghn__CancelReasonCode` và `Ghn__WebhookSecret`. GHN cancel reason code được tài liệu hỗ trợ gồm `GHN-CO001`, `GHN-CO002`, `GHN-CO003` và `GHN-CANCEL-OTHER`.

Địa chỉ đơn hàng phải dùng mô hình legacy 3 cấp; `DistrictCode` phải là GHN DistrictID. Tạo shipment bằng provider `GHN` và chọn `requiredNote` theo chính sách giao hàng. Có thể nhập cả ba kích thước kiện trong request để override; nếu bỏ trống cả ba, API dùng heuristic đóng kiện nối tiếp theo một trục từ kích thước ProductVariant, chọn thể tích nhỏ nhất. Service type được chọn từ dịch vụ GHN khả dụng theo tuyến và trọng lượng.

Để nhận webhook, chạy API qua ngrok và đăng ký `https://<ngrok-domain>/api/v1/shipments/webhook/GHN` tại GHN Developer Portal: **Webhook configuration → Order**. Cấu hình custom header có tên khớp `Ghn:WebhookHeaderName` (mặc định `X-GHN-Webhook-Secret`) và giá trị khớp `Ghn:WebhookSecret`. Tạo đơn GHN Sandbox và kích hoạt các sự kiện Order cần theo dõi; GHN sẽ gửi JSON callbacks và retry khi API trả lỗi 5xx/timeout. Giữ tiến trình ngrok chạy và cập nhật URL trong GHN portal nếu domain thay đổi.

Contract được đối chiếu với [GHN Create Order](https://developer.ghn.vn/en/docs/order/create), [Available Services](https://developer.ghn.vn/en/docs/master-data/get-service), [Order Info](https://developer.ghn.vn/en/docs/order/info), [Cancel Order](https://developer.ghn.vn/en/docs/order/cancel), [Order Status Callback](https://developer.ghn.vn/en/docs/webhook/callback-order-status) và [Order Status Codes](https://developer.ghn.vn/en/docs/master-data/order-status).

## Chat Hybrid: SignalR, JWT và Gemini

Hub: `/hubs/chat`. REST: `/api/v1/chat/conversations`. Cả hai dùng access token hiện có của Auth API, quyền `CUSTOMER`, `OWNER`, `ADMIN`, `WAREHOUSE_STAFF`. Khách chỉ đọc/gửi vào hội thoại của mình; `OWNER`, `ADMIN` và `WAREHOUSE_STAFF` dùng chung hộp thư hỗ trợ. Server lấy người gửi từ JWT, kiểm tra tài khoản còn hoạt động và quyền hiện tại trong database; client không truyền `SenderId`, `SenderRole` hoặc `Mode`.

### Cấu hình và migration

`Gemini:ApiKey` và `Gemini:Model` để trống trong `appsettings.json`. Điền model ID hỗ trợ `generateContent` và structured JSON output (không điền URL hoặc tiền tố `models/`). Có thể cấu hình riêng máy bằng:

```powershell
dotnet user-secrets set "Gemini:ApiKey" "<your-api-key>" --project TechStoreWebApi.csproj
dotnet user-secrets set "Gemini:Model" "<your-model-id>" --project TechStoreWebApi.csproj
dotnet ef database update --project TechStoreWebApi.csproj
```

Biến môi trường tương ứng: `Gemini__ApiKey`, `Gemini__Model`, `Gemini__TimeoutSeconds`. Timeout mặc định 30 giây. Chỉ điền key thật vào cấu hình riêng máy/môi trường, không commit vào repository. Hai migration chat là `AddHybridChat` và `AddChatProcessingState`; ứng dụng không tự chạy migration khi khởi động.

Nếu thiếu cấu hình, Gemini lỗi/timeout, bị chặn hoặc trả sai schema, server lưu thông báo `System` cho khách và giữ nguyên `AI_AUTO`. Khách có thể gửi lại câu hỏi hoặc chủ động yêu cầu nhân viên. API key không xuất hiện trong URL gọi Google; provider gửi qua header `x-goog-api-key` và không ghi prompt/response body/key vào log.

### Trạng thái

| Thao tác | Kết quả |
| --- | --- |
| Khách tạo hội thoại | `AI_AUTO` |
| Khách gửi tin trong `AI_AUTO` | Lưu tin, đánh dấu chờ AI; worker xử lý nền |
| Khách bấm gặp tư vấn viên | `AI_AUTO` → `HUMAN_WAITING`, báo quản trị |
| Gemini trả lệnh nội bộ `HANDOFF` | `AI_AUTO` → `HUMAN_WAITING`, chỉ phát thông báo hệ thống cho khách |
| Nhân viên gọi `BeginHumanSupport` khi bắt đầu can thiệp | `AI_AUTO` → `HUMAN_WAITING`, dừng quyền trả lời của AI |
| Nhân viên gửi tin đầu tiên, kể cả khi chưa gọi Begin | Chuyển ngay sang `HUMAN_ACTIVE` cùng giao dịch lưu tin |
| Khách tiếp tục nhắn trong chế độ người hỗ trợ | Giữ nguyên trạng thái, AI không trả lời |
| Nhân viên gọi `EndHumanSupport` | Trở lại `AI_AUTO`; chỉ câu hỏi mới sau đó mới được AI xử lý |

Yêu cầu gặp tư vấn viên lặp lại không hạ `HUMAN_ACTIVE` xuống `HUMAN_WAITING`. Đóng kết nối hoặc tải lại trang không tự kết thúc phiên hỗ trợ. Backend không quan sát bàn phím: frontend gọi `BeginHumanSupport` khi nhân viên bắt đầu soạn câu trả lời.

### Contract REST và Hub

Các đường dẫn trong bảng tính từ `/api/v1/chat/conversations`. `conversationId` là `Guid`.

| REST | Hub method | Quyền |
| --- | --- | --- |
| `POST /` | `CreateConversation()` | Khách |
| `GET /` | `ListConversations(query)` | Khách xem của mình; nhân viên xem tất cả |
| `GET /{id}` | `GetConversation(conversationId)` | Chủ hội thoại/nhân viên |
| `GET /{id}/messages` | `GetMessages(conversationId, query)` | Chủ hội thoại/nhân viên |
| `POST /{id}/messages` | `SendMessage(conversationId, request)` | Chủ hội thoại/nhân viên |
| `POST /{id}/request-human` | `RequestHuman(conversationId)` | Chủ hội thoại/nhân viên |
| `POST /{id}/begin-human-support` | `BeginHumanSupport(conversationId)` | Nhân viên |
| `POST /{id}/end-human-support` | `EndHumanSupport(conversationId)` | Nhân viên |
| `POST /{id}/read` | `MarkRead(conversationId)` | Nhân viên |

`query`: `{ "pageNumber": 1, "pageSize": 20 }`, page size tối đa 100. Danh sách và lịch sử trả mới nhất trước; frontend đảo thứ tự trang tin nhắn khi hiển thị. Các trường search/sort chung của `PagedQuery` chưa áp dụng cho chat.

`request`: `{ "content": "Máy còn hàng không?", "productVariantId": "<guid>", "attachmentUrl": null }`. Nội dung tối đa 8000 ký tự; cho phép tin chỉ có ảnh. Ảnh là URL HTTPS `res.cloudinary.com` tối đa 1000 ký tự, lấy từ chức năng upload Cloudinary hiện có. Provider Gemini hiện chỉ xử lý văn bản và thông số; không tải ảnh từ URL. Giá, bảo hành tiêu chuẩn, tồn khả dụng (`OnHand - Reserved`) và thông số được lấy từ SQL Server; nếu tin mới không kèm biến thể thì dùng biến thể gần nhất khách đã gửi trong hội thoại.

Lỗi REST dùng ProblemDetails (400/401/403/404/409); lỗi nghiệp vụ qua Hub có dạng `HubException` chứa mã và nội dung lỗi. Không tự động gửi lại tin khi mất phản hồi mạng vì tin có thể đã lưu; tải lịch sử để đối chiếu trước.

### Sự kiện và kết nối frontend

Server gửi tới các kết nối của người dùng được phép; không có phương thức tham gia nhóm tùy ý.

- `ChatUpdated`: `{ conversation, message, supportReason }`. `message` có thể null khi chỉ đổi trạng thái. Khách nhận hội thoại của mình; nhân viên nhận cập nhật các hội thoại.
- `SupportRequested`: cùng payload, chỉ gửi cho nhân viên để frontend hiển thị toast. `supportReason`: `CUSTOMER_REQUEST`, `ADMIN_INTERVENTION`, `AI_OUT_OF_SCOPE`.

`conversation.mode` và `message.senderRole` là chuỗi; thời gian là UTC. Khử trùng tin theo `message.id`, sắp xếp theo `sentAt`. Chỉ cập nhật trạng thái/preview khi `conversation.revision` không nhỏ hơn phiên bản đang hiển thị, vì các thông báo đồng thời có thể đến khác thứ tự.

```javascript
import * as signalR from "@microsoft/signalr";

const connection = new signalR.HubConnectionBuilder()
  .withUrl(`${apiBaseUrl}/hubs/chat`, { accessTokenFactory: () => accessToken })
  .withAutomaticReconnect()
  .build();

connection.on("ChatUpdated", update => { /* cập nhật store theo revision và message.id */ });
connection.on("SupportRequested", update => { /* hiển thị toast ở màn hình quản trị */ });
connection.onreconnected(() => { /* tải lại danh sách/lịch sử để bù các sự kiện đã bỏ lỡ */ });
await connection.start();
const conversation = await connection.invoke("CreateConversation"); // chỉ gọi khi tạo hội thoại mới
await connection.invoke("SendMessage", conversation.id, {
  content: "Tư vấn giúp tôi", productVariantId: selectedVariantId, attachmentUrl: null
});
// Nút gặp tư vấn viên: connection.invoke("RequestHuman", conversation.id)
// Nhân viên bắt đầu soạn: connection.invoke("BeginHumanSupport", conversation.id)
// Nhân viên kết thúc phiên: connection.invoke("EndHumanSupport", conversation.id)
```

Cập nhật `accessToken` sau khi refresh bằng luồng Auth hiện có. Kết nối đóng khi JWT hết hạn. Query parameter `access_token` chỉ được đọc trong đường dẫn Hub; REST dùng `Authorization: Bearer ...`. CORS vẫn theo policy `Frontend` hiện có (`http://localhost:5173`).

### Xử lý đồng thời

Mọi thay đổi hội thoại khóa dòng bằng `UPDLOCK, HOLDLOCK` trong giao dịch SQL. `Revision` và `PendingAiMessageId` giữ dấu công việc trong database để worker có thể xử lý sau khi ứng dụng khởi động lại. Lời gọi Gemini nằm ngoài giao dịch; trước khi ghi câu trả lời phải kiểm tra lại cả mode, revision và tin đang chờ. Kết quả cũ bị bỏ khi có tin mới hoặc khi nhân viên đã can thiệp, kể cả khi phiên hỗ trợ đã kết thúc và mode trở lại `AI_AUTO`. Nếu giá/tồn kho đổi trong lúc gọi AI, worker lấy dữ liệu mới rồi tạo lại câu trả lời.

Realtime hiện dành cho một instance API. Nếu triển khai nhiều instance, cần cấu hình SignalR backplane/Azure SignalR để phát sự kiện giữa các instance; khóa SQL vẫn bảo vệ ghi dữ liệu. Các instance có thể cùng gọi Gemini cho một tin, nhưng chỉ một kết quả còn hợp lệ được lưu. Sự kiện không có outbox; client luôn tải lại dữ liệu khi reconnect.

Tài liệu tham chiếu: [SignalR JWT](https://learn.microsoft.com/en-us/aspnet/core/signalr/authn-and-authz?view=aspnetcore-8.0), [Gemini generateContent](https://ai.google.dev/api/generate-content), [Gemini structured output](https://ai.google.dev/gemini-api/docs/structured-output).

## Notifications: chuông quản trị

Migration `20261208081510_AddAdminNotifications` thêm `notifications` và `notification_recipients`. Áp dụng migration bằng `dotnet ef database update` trước khi chạy bản API này. Worker không tự migrate database. Sử dụng Swagger để kiểm tra các endpoint.

Phạm vi hiện tại:

- `ORDER_CREATED`: checkout thành công, nội dung ghi rõ đơn đang chờ thanh toán (`PendingPayment`). Không phát thêm thông báo khi webhook thanh toán chạy lại.
- `GOODS_RECEIPT_PENDING_APPROVAL` được tạo cùng giao dịch lưu phiếu nháp của nhân viên kho. Chuông mở `/admin/goods-receipts/{entityId}` để quản trị kiểm tra và xác nhận.
- `CHAT_SUPPORT_REQUESTED`: khách gọi request-human và hội thoại thực sự chuyển từ `AI_AUTO` sang `HUMAN_WAITING`. Bấm lặp trong cùng phiên chờ không sinh thêm; kết thúc hỗ trợ rồi yêu cầu mới sinh thông báo mới.
- AI handoff và admin tự tiếp quản vẫn phát sự kiện chat hiện có, chưa tạo thông báo chuông trong phiên bản này.

Chủ shop và quản trị viên đang hoạt động nhận cả ba loại thông báo. Nhân viên kho đang hoạt động nhận `CHAT_SUPPORT_REQUESTED`. Mỗi người có `readAt` riêng. Người được cấp quyền sau đó không tự nhận lịch sử cũ. Đánh dấu đọc không đổi trạng thái đơn hàng, trạng thái chat hoặc `isReadByAdmin` của chat.

Thông báo và hàng đợi gửi nằm trong cùng giao dịch với nghiệp vụ. `EventKey` có unique index; cặp notification/user cũng duy nhất. Worker lấy các hàng đã commit, gửi SignalR rồi đánh dấu đã phát. Nếu gửi lỗi, giữ hàng đợi và thử lại với thời gian chờ tăng dần (tối đa 5 phút). Kiểm tra lại tài khoản/quyền trước khi phát. `SentAt` chỉ có nghĩa đã gọi gửi thành công, không phải người dùng đã nhận hay đọc; admin offline vẫn lấy lại qua REST.

### API

Tất cả endpoint dưới đây yêu cầu access token ADMIN/OWNER/WAREHOUSE_STAFF và kiểm tra lại quyền/tình trạng tài khoản trong DB. Client không truyền userId người nhận.

| Method | Endpoint | Response |
| --- | --- | --- |
| GET | `/api/v1/notifications?pageNumber=1&pageSize=20&unreadOnly=false` | PagedResult, mới nhất trước, tối đa 100/trang |
| GET | `/api/v1/notifications/unread-count` | `{ "unreadCount": 3 }` |
| PATCH | `/api/v1/notifications/{id}/read` | 204; gọi lặp an toàn; 404 nếu không thuộc người dùng hoặc không tồn tại |
| POST | `/api/v1/notifications/read-all` | 204; đánh dấu các thông báo hiện có của người đang đăng nhập |

Lỗi dùng ProblemDetails: 400 phân trang không hợp lệ, 401 token không hợp lệ, 403 không còn quyền/tài khoản bị khóa, 404 không tìm thấy thông báo thuộc người nhận.

Một item REST và payload `NotificationCreated` có cùng dạng (thời gian UTC):

```json
{
  "id": "notification-guid",
  "type": "ORDER_CREATED",
  "title": "Có đơn hàng mới",
  "body": "Đơn TS... vừa được tạo — chờ thanh toán.",
  "entityType": "Order",
  "entityId": "order-guid",
  "createdAt": "2026-12-08T08:00:00Z",
  "readAt": null
}
```

`entityType` là `Order`, `Conversation` hoặc `GoodsReceipt`. FE tự ánh xạ tới route chi tiết của dự án; API thông báo không cấp thêm quyền truy cập tài nguyên đích.

### SignalR và tích hợp FE

Hub riêng `/hubs/notifications`, dành cho ADMIN/OWNER/WAREHOUSE_STAFF. REST dùng Bearer header, WebSocket/SSE chấp nhận access_token trong đúng đường dẫn hub. Không có phương thức join nhóm hoặc chọn người nhận từ client.

```javascript
const bell = new signalR.HubConnectionBuilder()
  .withUrl(`${apiBaseUrl}/hubs/notifications`, {
    accessTokenFactory: () => authStore.accessToken
  })
  .withAutomaticReconnect()
  .build();

bell.on("NotificationCreated", notification => {
  // Upsert theo id; toast chỉ khi id chưa từng được thông báo trong phiên.
  // Tải lại danh sách/số chưa đọc để lấy trạng thái chính xác.
  refreshNotifications();
});
bell.on("NotificationsChanged", () => refreshNotifications());
bell.onreconnected(() => refreshNotifications());
await bell.start(); // xử lý retry riêng nếu kết nối ban đầu thất bại
await refreshNotifications();
```

Đặt kết nối trong layout Admin. `NotificationsChanged` có payload `{ reason: "READ_STATE_CHANGED" }`, gửi tới các tab của chính người đánh dấu đọc; FE tải lại dữ liệu sau PATCH/POST kể cả khi bỏ lỡ sự kiện. Refresh khi tab trở lại foreground; debounce/coalesce refresh và tránh response cũ ghi đè response mới. Token hết hạn đóng kết nối; refresh token và khởi động lại theo luồng auth của FE. Logout dừng hub và xóa store.

Realtime có thể phát lặp khi worker dừng giữa gửi và đánh dấu SentAt hoặc khi chạy nhiều instance; FE khử trùng theo id, không cộng badge bằng số sự kiện nhận được. Payload đến muộn không được làm `readAt` đã có trở lại null. REST là nguồn xác nhận trạng thái đọc. Để tránh toast trùng với chat, dùng `NotificationCreated` cho chuông/toast yêu cầu hỗ trợ; `SupportRequested` giữ vai trò cập nhật màn hình chat.

Triển khai realtime hiện dành cho một instance API. Nhiều instance cần SignalR backplane/Azure SignalR để gửi tới kết nối ở instance khác. Lịch sử DB vẫn dùng chung. Bản này không tạo thông báo ngược cho đơn/yêu cầu hỗ trợ trước migration.

Sử dụng Swagger để kiểm tra API sau khi áp dụng migration. Kiểm tra luồng checkout, yêu cầu hỗ trợ, trạng thái đọc riêng của từng admin và tải lại lịch sử khi reconnect trên môi trường triển khai.


## Cây danh mục và quy tắc hiển thị catalog

Chạy `dotnet ef database update` rồi khởi động lại API để áp dụng migration `AddCategoryHierarchyVisibility` (thêm `categories.sort_order`, index theo cha/thứ tự, ràng buộc thứ tự không âm và cha khác chính nó). Dữ liệu cũ nhận `sortOrder = 0`. Migration không thay đổi trạng thái danh mục/sản phẩm hiện có.

### API cho storefront

| Endpoint | Kết quả |
| --- | --- |
| `GET /api/v1/categories/tree` | Mảng các danh mục gốc, lồng `children`, không phân trang |
| `GET /api/v1/categories` | Danh sách phẳng phân trang; `parentId` lọc con trực tiếp; bỏ `parentId` trả tất cả danh mục public |
| `GET /api/v1/categories/{id}` | Chi tiết danh mục public |
| `GET /api/v1/categories/{id}/breadcrumb` | Mảng `{ id, name, slug }` từ gốc tới chính danh mục này |
| `GET /api/v1/products?categoryId={id}&includeDescendants=true` | Sản phẩm thuộc danh mục và toàn bộ nhánh con public, phân trang sau khi lọc |
| `GET /api/v1/products/{id}` | Chi tiết sản phẩm public |

`includeDescendants` mặc định `false` để giữ cách lọc chính xác theo `categoryId` trước đây; bỏ `categoryId` thì tham số này không có tác dụng. Nhánh không tồn tại hoặc đã ẩn trả danh sách sản phẩm rỗng. Các bộ lọc `brandId`, `searchTerm`, sắp xếp, phân trang vẫn dùng kết hợp được.

Ví dụ một node cây (lá có `children: []`):

```json
{
  "id": "11111111-1111-1111-1111-111111111111",
  "name": "Laptop",
  "slug": "laptop",
  "parentId": null,
  "status": "ACTIVE",
  "sortOrder": 10,
  "isVisible": true,
  "children": []
}
```

FE dùng cây cho menu/sidebar, gọi danh sách sản phẩm theo danh mục được chọn và dùng breadcrumb cho trang danh mục/chi tiết sản phẩm (lấy `categoryId` từ sản phẩm). Cây không chứa sản phẩm; không cần gọi API cho từng node để ghép cây.

### API đọc cho Admin

Chỉ giữ hai endpoint Admin chuyên biệt cho cây danh mục, yêu cầu JWT có role `OWNER` hoặc `ADMIN`:

| Endpoint | Kết quả |
| --- | --- |
| `GET /api/v1/admin/categories/tree` | Toàn bộ cây, gồm danh mục đã ẩn; `isVisible` xét cả tổ tiên |
| `GET /api/v1/admin/categories/{id}/breadcrumb` | Breadcrumb kể cả tổ tiên đã ẩn |

Đã bỏ các endpoint danh sách/chi tiết Admin trùng với catalog. FE quản trị dùng lại các endpoint danh sách hiện có và gửi **`includeHidden=true` kèm Bearer token**:

- `GET /api/v1/categories?includeHidden=true`
- `GET /api/v1/products?includeHidden=true&status=ALL` (hoặc ACTIVE/INACTIVE)
- `GET /api/v1/product-variants?includeHidden=true&productId={id}`
- `GET /api/v1/product-images?includeHidden=true&productId={id}`
- `GET /api/v1/variant-specifications?includeHidden=true&variantId={id}`

`includeHidden` mặc định false. Khi true, chưa đăng nhập trả `401`, thiếu cả ba role OWNER/ADMIN/WAREHOUSE_STAFF trả `403`; chỉ sau khi kiểm tra quyền mới đọc cả bản ghi đã ẩn. Các bộ lọc, phân trang và `includeDescendants` của từng endpoint vẫn được giữ. Trang quản lý sản phẩm vẫn xem được INACTIVE để kích hoạt lại. Storefront không gửi `includeHidden=true` và tiếp tục chỉ thấy dữ liệu public, kể cả khi có token Admin.

FE không còn các nút/hộp xem chi tiết vừa bổ sung cho Admin. Các API ghi và hành vi tạo, sửa, ẩn, kích hoạt lại giữ nguyên. API chi tiết public có sẵn vẫn phục vụ cửa hàng.

Payload tạo/sửa danh mục thêm `sortOrder` (số nguyên >= 0, mặc định 0). `PUT` gửi đầy đủ `name`, `parentId`, `status`, `sortOrder`; `parentId: null` đưa về gốc. Cây sắp xếp từng nhóm anh em theo `sortOrder` tăng, rồi `name`, rồi `id`. Danh sách danh mục cũng mặc định `sortOrder`; `sortBy=name/slug/createdAt/updatedAt/sortOrder` và `isDescending` vẫn được hỗ trợ.

### Quy tắc ẩn và khôi phục

- Danh mục public khi chính nó **và tất cả tổ tiên** đều `ACTIVE`.
- Sản phẩm public khi bản thân `ACTIVE`, thương hiệu `ACTIVE`, và danh mục thuộc nhánh public. Điều kiện này áp dụng cả danh sách lẫn chi tiết.
- Biến thể public còn cần chính nó `ACTIVE`; ảnh gắn biến thể và thông số chỉ public khi biến thể tương ứng `ACTIVE`. Truyền `productId`, `variantId`, `status=ALL` hoặc chuỗi rỗng không bỏ qua điều kiện hiển thị.
- `status=INACTIVE` ở API public trả danh sách rỗng; giá trị trạng thái khác ACTIVE/INACTIVE/ALL trả `400`. Chi tiết/breadcrumb bị ẩn hoặc không tồn tại trả `404`.
- `DELETE` danh mục vẫn là chuyển `INACTIVE`, không xóa vật lý và không ghi đè trạng thái con/sản phẩm. Bật lại cha chỉ khôi phục các mục con đủ điều kiện; mục vốn `INACTIVE` vẫn ẩn. Không tự sửa dữ liệu đơn hàng/lịch sử.
- Admin vẫn có thể quản lý bản ghi dưới nhánh đã ẩn, kể cả sửa con của cha INACTIVE và gán sản phẩm vào danh mục tồn tại nhưng đang ẩn. Điều này không làm bản ghi xuất hiện ở storefront.
- Tạo/chuyển nhánh kiểm tra cha tồn tại, không tự làm cha, không tạo vòng lặp; giới hạn 16 cấp để giữ phản hồi JSON an toàn. Cha không tồn tại/tự làm cha trả `400`; vòng lặp hoặc vượt độ sâu trả `409`. Thay đổi cây được tuần tự hóa bằng transaction/khóa SQL Server để hai thao tác chuyển cha đồng thời không tạo vòng lặp.
- Không cache cây giữa các request; lần đọc sau khi thay đổi đã commit sẽ tính lại trạng thái hiển thị. FE nên tải lại cây sau thao tác quản trị danh mục.

### Kiểm tra bằng Swagger

1. Tạo cây `Laptop → Gaming → Premium`, một danh mục con INACTIVE và sản phẩm ACTIVE/INACTIVE ở các cấp; xác nhận `sortOrder`, breadcrumb và lọc `includeDescendants`.
2. Ẩn `Laptop`: cây/list/detail/breadcrumb public không còn nhánh này, sản phẩm/biến thể/ảnh/thông số cũng không xuất hiện dù truyền bộ lọc ID hoặc `status=ALL`.
3. Dùng các API Admin để xem/sửa nhánh ẩn; bật lại `Laptop` và kiểm tra mục con vốn INACTIVE vẫn ẩn.
4. Thử chuyển `Laptop` thành con của `Premium` và nhập `sortOrder=-1`: API phải từ chối, dữ liệu cũ được giữ nguyên.
