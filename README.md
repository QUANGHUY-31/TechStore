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
