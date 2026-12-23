# Feature-module architecture and folder conventions

- **Issue:** #154 — Define feature-module architecture and folder conventions
- **Áp dụng trên:** skeleton #15, theo [ADR 0001](../adr/0001-clean-architecture-layers.md)
- **Phạm vi:** tài liệu này chỉ chốt convention tổ chức feature, folder và naming. Nó không đổi layer, chiều phụ thuộc hay forbidden references của ADR 0001, và không tạo tính năng nào.

## Nguyên tắc

1. **Feature là lát cắt dọc, layer vẫn là ranh giới cứng.** Một tính năng (ví dụ System Information, Junk Cleaner, Startup Manager) có phần của nó trong từng project liên quan, nhưng mọi quy tắc phụ thuộc của ADR 0001 vẫn áp dụng nguyên vẹn: View/ViewModel không gọi Windows API, Domain/Application không biết WPF hay Windows API, adapter nằm sau contract.
2. **Chỉ tạo folder khi có file thật đầu tiên.** Không tạo folder rỗng, file placeholder hay UI giả để "giữ chỗ" cho phase sau. Tính năng thuộc phase nào thì folder của nó xuất hiện cùng PR đầu tiên của phase đó.
3. **Không có folder `Shared`/`Common`/`Helpers`/`Utils` làm bãi chứa.** Code dùng chung phải thuộc layer và khái niệm sở hữu nó (xem mục "Code dùng chung").
4. **Namespace khớp folder.** Namespace của một file là `WinCareKit.<Project>` cộng với đường dẫn folder của nó, ví dụ `WinCareKit.Application.Features.SystemInformation.UseCases`.
5. **Một type chính cho một file**, tên file trùng tên type. Ngoại lệ duy nhất là cặp partial của XAML (`<TênView>.xaml` + `<TênView>.xaml.cs`).

## Cấu trúc theo project

### `WinCareKit.App` — View và ViewModel theo feature

```text
WinCareKit.App/
  Features/
    <Feature>/
      Views/          # XAML + code-behind thuần View
      ViewModels/     # ViewModel của feature
      Controls/       # control chỉ dùng trong feature này (khi thật sự cần)
  Controls/           # control dùng chung toàn app (design system, Phase 2)
  Resources/          # design token, theme, ResourceDictionary dùng chung
  Composition/        # composition root: đăng ký DI, lắp ráp ứng dụng
  Navigation/         # hạ tầng điều hướng dùng chung
```

- View chỉ bind vào ViewModel của chính feature; không gọi use case, adapter hay Windows API từ code-behind.
- ViewModel gọi use case của Application; không tự tạo adapter, không dùng service locator.
- Control/resource chỉ được đưa lên `Controls/`/`Resources/` gốc khi có từ hai feature trở lên dùng thật, và phải theo design system trong `docs/design`, không tự phát minh style theo trang.

### `WinCareKit.Application` — use case và contract theo feature

```text
WinCareKit.Application/
  Features/
    <Feature>/
      Contracts/      # contract theo capability mà use case của feature cần
      UseCases/       # use case / application service của feature
      Models/         # request/result/DTO ở biên use case
  Contracts/          # contract dùng chung bởi nhiều feature (khi thật sự có)
```

- Contract thuộc phía sử dụng: contract chỉ một feature dùng thì nằm trong `Features/<Feature>/Contracts`; chỉ đưa lên `Application/Contracts` khi có feature thứ hai dùng thật.
- "Service" của một feature là use case trong `UseCases/`, không phải một class tiện ích gom mọi việc. Mỗi use case một trách nhiệm hẹp, nhận dependency qua constructor.
- Model ở biên use case không chứa native type (handle, `RegistryKey`, CIM instance, COM object); adapter đã map chúng thành model của Application/Domain trước khi trả lên.

### `WinCareKit.Domain` — theo khái niệm miền, không theo trang UI

```text
WinCareKit.Domain/
  <Concept>/          # domain model và quy tắc thuần của một khái niệm
  Features/
    <Feature>/        # chỉ khi quy tắc thuần gắn riêng với một feature
```

- Domain tổ chức theo khái niệm của bài toán (ví dụ mức rủi ro, trạng thái thao tác), không sao chép cấu trúc trang UI. Chỉ dùng `Features/<Feature>` khi quy tắc thuần đó thật sự chỉ thuộc một feature.
- Domain không chứa DTO của UI, không chứa contract adapter, không tham chiếu project nào khác.

### `WinCareKit.Windows` — adapter theo capability

```text
WinCareKit.Windows/
  Adapters/
    <Capability>/     # một adapter nhỏ cho một capability Windows
      Interop/        # P/Invoke, struct native, COM — chỉ dùng nội bộ adapter
```

- Mỗi capability (process, Registry, WMI/CIM, filesystem, Task Scheduler, capability detection, ...) là một adapter riêng, implement contract của Application/Domain. Không tạo một `WindowsService` khổng lồ.
- Chi tiết native (`Interop/`) là `internal` trong adapter; không để native type rò qua contract.
- Adapter chịu trách nhiệm validate input/path/process argument, timeout, cancellation, dispose handle và map lỗi native thành Result/Error.

### `WinCareKit.Infrastructure` — theo năng lực kỹ thuật

```text
WinCareKit.Infrastructure/
  Persistence/        # settings, history, cache
  Configuration/      # đọc/ghi cấu hình, feature flag
  Logging/            # logging sink, redaction ở biên ghi log
```

- Tổ chức theo năng lực kỹ thuật thay thế được, không theo feature UI. Nếu implementation phải gọi API đặc thù của Windows thì nó thuộc `WinCareKit.Windows`, không thuộc Infrastructure.
- Infrastructure và Windows không tham chiếu lẫn nhau; phối hợp qua contract và composition root ở App.

### `WinCareKit.Tests` — soi gương cấu trúc production

```text
WinCareKit.Tests/
  Architecture/       # architecture test kiểm chứng ADR 0001
  Features/
    <Feature>/        # test của use case/ViewModel thuộc feature
  <Project>/          # test cho adapter/infrastructure theo project tương ứng
```

- Test đặt theo nơi chứa code được test, để tìm test của một feature không phải đoán.
- Test double cho contract đặt cạnh test dùng nó; chỉ tách folder riêng khi nhiều nhóm test dùng chung thật.

## Naming convention

| Loại | Quy tắc | Ví dụ |
|---|---|---|
| Interface (contract) | Tiền tố `I`, tên theo capability/trách nhiệm | `ISystemInformationReader`, `IProcessRunner` |
| Adapter Windows | `<Capability>Adapter` | `RegistryStartupAdapter`, `WmiSystemInformationAdapter` |
| Use case | `<Động từ><Danh từ>UseCase` | `GetSystemInformationUseCase`, `ScanCleanupCandidatesUseCase` |
| View | `<TênTrang>View` hoặc `<TênTrang>Page` theo shell Phase 2 | `SystemInformationView` |
| ViewModel | `<TênTrang>ViewModel` | `SystemInformationViewModel` |
| Model ở biên use case | Hậu tố `Request`/`Result` theo chiều dữ liệu; `Dto` chỉ cho dữ liệu tuần tự hóa/lưu trữ | `CleanupScanRequest`, `CleanupScanResult`, `SettingsDto` |
| Domain model | Tên khái niệm, không hậu tố kỹ thuật | `RiskLevel`, `OperationState` |
| Options/cấu hình | Hậu tố `Options` | `LoggingOptions` |
| Exception | Hậu tố `Exception`, chỉ ném ở biên thật sự cần; lỗi nghiệp vụ đi qua Result/Error | `AdapterUnavailableException` |
| Test | `<TypeĐượcTest>Tests`, method `<KịchBản>_<KỳVọng>` | `DependencyRuleTests`, `ProjectReferences_MatchAdr0001` |

- Tên feature dùng PascalCase, một khái niệm một tên duy nhất trên mọi project (ví dụ `SystemInformation` ở App, Application và Tests phải giống hệt nhau).
- Không dùng viết tắt tự chế; viết tắt chuẩn của nền tảng (WMI, CIM, DI) giữ nguyên dạng chuẩn.
- Không đặt tên file/class theo công nghệ ở tầng trên (ví dụ ViewModel không mang tên `Wmi...` hay `Registry...`).

## Code dùng chung

- **Quy tắc người dùng thứ hai:** code chỉ được nâng lên vị trí dùng chung khi có nơi dùng thật thứ hai. Trước đó nó ở trong feature/capability sở hữu nó.
- Khái niệm thuần dùng chung thuộc `Domain`; contract dùng chung thuộc `Application/Contracts`; control/resource dùng chung thuộc `App/Controls` và `App/Resources`; implementation kỹ thuật dùng chung thuộc đúng `Windows` hoặc `Infrastructure` theo ranh giới ADR 0001.
- **Không đưa vào vị trí dùng chung:** business logic của một feature, style/token tự chế của một trang, helper bọc Windows API để UI gọi tắt, và bất cứ thứ gì chỉ vì "sau này có thể cần". Ý tưởng mở rộng thuộc phase sau được ghi thành issue của phase đó, không implement tiện tay.
- Feature không tham chiếu trực tiếp feature khác: không ViewModel này gọi ViewModel kia, không use case này dùng model nội bộ của feature kia. Phối hợp giữa các feature đi qua contract của Application, khái niệm của Domain, hoặc navigation.

## Ví dụ minh họa (không phải code sẽ tạo ngay)

Lát cắt System Information (Phase 3) khi triển khai sẽ trông như sau; đây chỉ là minh họa convention, không tạo folder/file nào ở Phase 0:

```text
src/WinCareKit.App/Features/SystemInformation/Views/SystemInformationView.xaml
src/WinCareKit.App/Features/SystemInformation/ViewModels/SystemInformationViewModel.cs
src/WinCareKit.Application/Features/SystemInformation/Contracts/ISystemInformationReader.cs
src/WinCareKit.Application/Features/SystemInformation/UseCases/GetSystemInformationUseCase.cs
src/WinCareKit.Application/Features/SystemInformation/Models/SystemInformationResult.cs
src/WinCareKit.Windows/Adapters/SystemInformation/WmiSystemInformationAdapter.cs
tests/WinCareKit.Tests/Features/SystemInformation/GetSystemInformationUseCaseTests.cs
```

## Checklist khi thêm feature mới

1. Feature thuộc phase hiện tại và có issue của phase đó; không kéo việc phase sau vào.
2. Folder chỉ được tạo cùng file thật đầu tiên; không folder rỗng, không UI giả.
3. Contract nằm ở Application (trong feature, hoặc dùng chung khi có người dùng thứ hai), adapter nằm ở Windows/Infrastructure, View/ViewModel nằm ở App.
4. Namespace khớp folder; naming theo bảng trên; tên feature nhất quán giữa các project.
5. Không tham chiếu chéo feature, không thêm `Shared`/`Common`/`Helpers`, không phá forbidden references của ADR 0001.
6. Test đặt soi gương cấu trúc production và chạy xanh trong CI.
