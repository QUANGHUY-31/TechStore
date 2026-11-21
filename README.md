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
