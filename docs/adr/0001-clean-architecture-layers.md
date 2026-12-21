# ADR 0001: Clean Architecture layers and dependency rule

- **Trạng thái:** Đề xuất trong PR của issue #153; có hiệu lực (**Accepted**) khi PR được merge vào `master`.
- **Ngày:** 2026-12-22
- **Issue:** #153 — Define Clean Architecture layers and dependency rule
- **Epic:** #1 — Bootstrap WinCareKit solution architecture
- **Issue liên quan:** #15 (solution/project skeleton), #154 (feature-module/folder conventions), #155 (MVVM base infrastructure)

## Bối cảnh

WinCareKit là ứng dụng desktop Windows để xem thông tin hệ thống, theo dõi và thực hiện các thao tác bảo trì có kiểm soát. Phần lớn tính năng phải chạm tới Win32, Registry, WMI/CIM, Task Scheduler, filesystem và process của Windows. Nếu UI gọi thẳng các API đó, business logic sẽ bị khóa vào Windows API và WPF, khó test, khó thay thế implementation, và mọi thao tác đặc quyền sẽ khó kiểm soát về bảo mật.

Repo hiện mới có tài liệu thiết kế, chưa có code. Vì vậy quyết định về layer và chiều phụ thuộc phải được chốt trước khi tạo solution, để skeleton ở #15 hiện thực đúng một quyết định đã duyệt thay vì tự định nghĩa lại kiến trúc. ADR này chỉ chốt quyết định kiến trúc; nó không tạo solution, project, CI, UI hay tính năng nào.

## Quyết định

### 1. Stack nền

WinCareKit dùng **C#/.NET + WPF + MVVM** cho ứng dụng và **native Windows adapters** cho truy cập hệ thống:

- WPF/MVVM là nền UI chính.
- Mọi truy cập Windows API đi qua adapter nhỏ theo từng capability, nằm sau contract.
- Native C++/Rust không phải nền chính và chỉ được cân nhắc khi profiler/benchmark chứng minh một hot path cụ thể là bottleneck (xem mục "Phương án đã cân nhắc").

### 2. Các project

Solution gồm sáu project sau (cấu trúc thư mục chi tiết do #15 tạo, convention module/folder do #154 chốt):

```text
src/
  WinCareKit.App
  WinCareKit.Application
  WinCareKit.Domain
  WinCareKit.Windows
  WinCareKit.Infrastructure
tests/
  WinCareKit.Tests
```

| Project | Trách nhiệm | Không được chứa |
|---|---|---|
| `WinCareKit.Domain` | Domain model, khái niệm và quy tắc thuần của bài toán (ví dụ mức rủi ro, trạng thái thao tác, mô hình kết quả miền), không phụ thuộc công nghệ. | WPF, Win32/P-Invoke, WMI/CIM, Registry, Task Scheduler, filesystem thật, process, logging framework, DI container. |
| `WinCareKit.Application` | Use case, orchestration của tính năng, contract theo capability mà use case cần (adapter/capability contract), mô hình dữ liệu ở biên use case. | WPF/View/ViewModel, Windows API, implementation của adapter, truy cập filesystem/process thật. |
| `WinCareKit.Windows` | Implementation của contract liên quan trực tiếp tới Windows: Win32/P-Invoke, Registry, WMI/CIM, Task Scheduler, process, filesystem theo ngữ nghĩa Windows, capability/OS detection, elevation theo từng hành động. Mỗi capability là một adapter nhỏ, có trách nhiệm hẹp. | View/ViewModel, business rule của tính năng, một `WindowsService` khổng lồ ôm mọi capability. |
| `WinCareKit.Infrastructure` | Implementation kỹ thuật thay thế được, không gắn với Windows API: persistence cho settings/history/cache, cấu hình, logging sink, serialization và các dịch vụ kỹ thuật tương tự, triển khai contract của Application/Domain. | View/ViewModel, Windows API đặc thù (thuộc `WinCareKit.Windows`), business rule của tính năng. |
| `WinCareKit.App` | WPF application: View, ViewModel, design system/resource, navigation và composition root (đăng ký DI). MVVM base infrastructure của #155 thuộc project này, trừ khi một ADR sau tách presentation project riêng. | Business logic trong code-behind, gọi thẳng Windows API/process/filesystem mutation từ View/ViewModel, dùng concrete adapter ngoài composition root. |
| `WinCareKit.Tests` | Unit test, architecture test và test double cho contract. Được tham chiếu các project production để kiểm chứng. | Code production; không project production nào được tham chiếu ngược vào Tests. |

Ranh giới giữa `Windows` và `Infrastructure`: nếu implementation gọi API/ngữ nghĩa đặc thù của Windows thì thuộc `WinCareKit.Windows`; nếu là dịch vụ kỹ thuật thay thế được mà không cần Windows API thì thuộc `WinCareKit.Infrastructure`. Hai project này không tham chiếu lẫn nhau; việc phối hợp giữa chúng diễn ra qua contract và composition root.

Không tạo project/folder `Shared`/`Common` làm nơi chứa code không rõ chủ. Code dùng chung phải thuộc layer sở hữu khái niệm đó: khái niệm thuần thuộc Domain, contract/use case thuộc Application, implementation thuộc Windows hoặc Infrastructure, thành phần trình bày thuộc App.

### 3. Chiều phụ thuộc

Chiều phụ thuộc compile-time duy nhất được phép:

```text
WinCareKit.App ───────────────► WinCareKit.Application ──► WinCareKit.Domain
        │                                  ▲                        ▲
        │ (chỉ composition root)           │                        │
        ├──────────────► WinCareKit.Windows ────────────────────────┤
        └──────────────► WinCareKit.Infrastructure ─────────────────┘

WinCareKit.Tests ──► các project production (chỉ để test)
```

Quy tắc cụ thể:

- `Domain` không tham chiếu project nào khác trong solution.
- `Application` chỉ tham chiếu `Domain`.
- `Windows` và `Infrastructure` tham chiếu `Application` (và `Domain` khi dùng trực tiếp domain type) để implement contract; chúng không tham chiếu `App` và không tham chiếu lẫn nhau.
- `App` tham chiếu `Application` cho ViewModel/use case. `App` cũng tham chiếu `Windows` và `Infrastructure` **chỉ** để composition root đăng ký implementation vào DI container; View, ViewModel và code-behind không được dùng concrete adapter, native type hay API của hai project đó. Đây là ngoại lệ có chủ đích duy nhất của chiều `App → Application`, và nó chỉ tồn tại ở điểm lắp ráp ứng dụng.
- `Tests` được tham chiếu mọi project production; chiều ngược lại bị cấm.
- Không có circular dependency dưới bất kỳ hình thức nào, kể cả qua project trung gian.

### 4. Forbidden references

- `Domain` và `Application` không được tham chiếu WPF, Win32/P-Invoke, WMI/CIM, Registry, Task Scheduler, filesystem thật hay process API.
- View/ViewModel không được gọi trực tiếp Win32/P-Invoke, WMI/CIM, Registry, Task Scheduler, filesystem mutation hoặc `Process.Start`.
- Native type không được rò qua contract: handle, `RegistryKey`, `ManagementObject`/CIM instance, COM object, struct P-Invoke và exception đặc thù của native API phải được adapter chuyển thành model/Result của Application hoặc Domain trước khi trả lên.
- Không business logic trong code-behind; code-behind chỉ xử lý hành vi thuần của View.
- Không service locator và không static mutable global state. Dependency được truyền qua constructor từ composition root.
- Không tạo interface cho mọi class. Abstraction chỉ đặt ở biên thật: capability/adapter, điểm thay thế implementation, hoặc điểm cần test double.

### 5. Contract và adapter theo capability

- Contract thuộc về phía sử dụng nó: contract phục vụ use case nằm ở `Application`; khái niệm thuần của bài toán nằm ở `Domain`. Contract không nằm trong `Windows`/`Infrastructure`, vì như vậy sẽ đảo chiều phụ thuộc.
- Mỗi Windows capability có adapter riêng, nhỏ và hẹp (ví dụ process runner, Registry, WMI/CIM query, filesystem, Task Scheduler, capability detection là các adapter tách biệt), thay vì một service Windows duy nhất. Thêm cleaner/repair/provider mới phải bằng cách thêm use case/adapter mới sau contract, không sửa core orchestrator thành điểm nghẽn.
- Adapter chịu trách nhiệm ở biên hệ thống: validate input/path/process argument, không nối chuỗi shell từ input thô, timeout, cancellation, dispose handle/tài nguyên native, và map lỗi native thành Result/Error có ngữ cảnh. Chi tiết từng adapter thuộc issue của phase tương ứng; ADR này chỉ chốt vị trí và trách nhiệm biên của chúng.
- Ứng dụng chạy bằng quyền người dùng thường; elevation chỉ theo từng hành động cần quyền, qua contract/adapter của phase bảo mật, không chạy toàn bộ app bằng Administrator.

### 6. Luồng chuẩn

```text
View
  -> ViewModel
  -> Application / Use Case
  -> Contract
  -> Windows hoặc Infrastructure Adapter
  -> Win32 / Registry / Task Scheduler / WMI-CIM / Filesystem / Process
  -> Result
  -> ViewModel
  -> View
```

ViewModel chỉ biết use case và trạng thái trình bày. Use case chỉ biết contract. Chỉ adapter biết Windows API thật. Nhờ đó core logic test được bằng test double mà không cần mutation trên máy Windows thật, và implementation của một capability thay thế được mà không đổi UI hay use case (LSP/DIP), với interface nhỏ theo capability (ISP) và trách nhiệm hẹp cho từng use case/adapter (SRP/OCP).

## Phương án đã cân nhắc

- **C thuần cho toàn bộ ứng dụng:** kiểm soát native tối đa, nhưng chi phí phát triển UI/MVVM, quản lý bộ nhớ thủ công và tốc độ phát triển tính năng không tương xứng với nhu cầu của một ứng dụng desktop quản trị hệ thống. Không chọn làm nền chính.
- **Electron:** UI web quen thuộc, nhưng đóng gói runtime trình duyệt làm tăng kích thước, RAM và bề mặt bảo mật; truy cập Windows API vẫn phải qua lớp native riêng. Không chọn.
- **Tauri:** nhẹ hơn Electron, nhưng UI vẫn là web và cầu nối Rust/webview làm tăng độ phức tạp cho các thao tác quản trị Windows sâu, trong khi design system và MVVM của dự án đã định hướng WPF. Không chọn làm nền chính.
- **WinUI 3:** framework Windows hiện đại, nhưng hệ sinh thái control, đóng gói/triển khai và độ trưởng thành cho loại ứng dụng tiện ích hệ thống này kém thuận lợi hơn WPF tại thời điểm quyết định; WPF đáp ứng đủ nhu cầu MVVM, virtualization và interop của dự án. Không chọn làm nền chính; nếu hoàn cảnh thay đổi, việc chuyển đổi phải qua ADR mới.
- **Một project duy nhất hoặc chia layer theo folder `Services`/`ViewModels`:** nhanh lúc đầu nhưng không có ranh giới compile-time nào ngăn UI gọi Windows API, và sẽ thành god service khi số tính năng tăng. Không chọn.
- **Native C++/Rust module:** chỉ được thêm khi profiler/benchmark trên bản build thật chứng minh một hot path cụ thể là bottleneck mà tối ưu trong C# không giải quyết được. Khi đó module native vẫn nằm sau contract hiện có, trong biên `Windows`, kèm số đo trước/sau; không viết lại nền ứng dụng bằng native theo cảm tính.

## Hệ quả

Tích cực:

- Native API bị cô lập sau contract; ViewModel và use case không biết chi tiết Windows.
- Domain/Application test được không cần máy Windows thật hay quyền Administrator.
- Thêm capability/tính năng mới bằng adapter/use case mới, không sửa lõi; mỗi phase triển khai độc lập trên cùng một ranh giới.
- Biên bảo mật rõ: validate, least privilege, elevation theo hành động và redaction khi log đều có một vị trí chịu trách nhiệm là adapter/composition root, thay vì rải khắp UI.
- Hiệu năng kiểm soát được ở biên adapter: bounded concurrency, cancellation, timeout, dispose và cache có giới hạn áp dụng tại nơi chạm hệ thống, không polling WMI ở tần suất cao từ UI.

Đánh đổi:

- Nhiều project và lớp mapping hơn một ứng dụng một project; thay đổi xuyên layer cần sửa contract có chủ đích.
- Kỷ luật DI/composition root là bắt buộc: nếu ViewModel tự tạo adapter hoặc dùng service locator, ranh giới sẽ bị phá dù project reference vẫn đúng.
- Một số tính năng cần thêm công sức thiết kế contract trước khi viết implementation.

## Thực thi và quan hệ với các issue tiếp theo

- **#15** hiện thực đúng ADR này: tạo solution/project skeleton theo danh sách và chiều phụ thuộc ở trên, kèm CI. #15 không định nghĩa lại layer; nếu skeleton cần khác ADR, phải sửa ADR trước.
- **#154** chỉ chốt convention module/folder/naming trên skeleton đã có; không đổi layer hay chiều phụ thuộc.
- **#155** chỉ tạo MVVM base infrastructure trong `App`; không đổi ranh giới UI/Application.
- Việc kiểm chứng tự động (project reference thực tế và/hoặc architecture test trong CI) thuộc #15 và các issue kiểm thử của Phase 0; ADR này là chuẩn để các kiểm chứng đó đối chiếu.
- Mọi ngoại lệ đối với ADR này phải được đề xuất bằng PR sửa ADR (hoặc ADR mới thay thế) **trước** khi implementation phá vỡ quy tắc; không tạo ngoại lệ cục bộ trong code của một tính năng.
- Ý tưởng mở rộng ngoài phạm vi phase hiện tại được ghi thành issue của phase sau, không implement lẫn vào PR đang làm.

## Ngoài phạm vi

ADR này không tạo solution/project, không dựng CI, không viết code, không dựng UI (kể cả UI giả) và không quyết định chi tiết contract của từng capability, framework Result/Error, DI container cụ thể hay convention folder. Các nội dung đó thuộc #15, #16, #17, #154, #155 và các issue phase sau theo thứ tự đã định.
