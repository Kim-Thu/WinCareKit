# WinCareKit

Ứng dụng desktop Windows (C#/.NET + WPF + MVVM) để xem thông tin hệ thống,
theo dõi và thực hiện các thao tác bảo trì có kiểm soát qua native Windows
adapters.

## Trạng thái

Đang ở Phase 0 — Engineering Foundation. Repo hiện có solution skeleton và
CI theo [ADR 0001](docs/adr/0001-clean-architecture-layers.md); chưa có
desktop shell hay tính năng nào. Design reference nằm ở `docs/design`.

## Cấu trúc

```text
src/
  WinCareKit.App             WPF: View, ViewModel, composition root
  WinCareKit.Application     Use case và contract theo capability
  WinCareKit.Domain          Domain model và quy tắc thuần
  WinCareKit.Windows         Adapter cho Windows API (Win32, Registry, WMI/CIM, ...)
  WinCareKit.Infrastructure  Persistence, cấu hình, logging và dịch vụ kỹ thuật
tests/
  WinCareKit.Tests           Unit test và architecture test
```

Chiều phụ thuộc và forbidden references: xem
[ADR 0001](docs/adr/0001-clean-architecture-layers.md). Convention tổ chức
feature/folder/naming: xem
[feature-module conventions](docs/architecture/feature-module-conventions.md).
Architecture test
trong `WinCareKit.Tests` kiểm chứng các quy tắc này trên project file thật,
nên reference sai chiều sẽ làm CI đỏ.

## Build và test

Yêu cầu: .NET 10 SDK trên Windows (WPF).

```powershell
dotnet restore WinCareKit.slnx
dotnet build WinCareKit.slnx --configuration Release --no-restore
dotnet test WinCareKit.slnx --configuration Release --no-build
```

CI (GitHub Actions, Windows runner) chạy restore, kiểm tra format, build
với warnings-as-errors và test trên mọi pull request.
