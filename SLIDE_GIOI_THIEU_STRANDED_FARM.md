# STRANDED FARM

> Prototype game 3D góc nhìn thứ nhất kết hợp **mô phỏng nông trại**, **sinh tồn** và **phòng thủ căn cứ**.
>
> Tài liệu được tổ chức theo dạng slide; mỗi mục lớn có thể dùng cho một slide thuyết trình.
> Nội dung bám theo định hướng của báo cáo và chỉ giới thiệu những hệ thống đã có trong prototype ở mức sản phẩm.

---

# Cấu trúc nội dung

1. **Tổng quan đề tài** — Giới thiệu, bài toán và vòng lặp gameplay.
2. **Gameplay nền tảng** — Người chơi, sinh tồn, trồng trọt và kinh tế vật phẩm.
3. **Xây dựng và vận hành căn cứ** — Xây dựng, tự động hóa, logistics và năng lượng.
4. **Thử thách và tiến trình** — Phòng thủ ban đêm, khám phá, nâng cấp và sửa động cơ.
5. **Giải pháp kỹ thuật** — UI, lưu dữ liệu, công nghệ và kiến trúc.
6. **Kết quả và hướng phát triển** — Giá trị đạt được, điểm nổi bật và khả năng mở rộng.

---

# Phần I — Tổng quan đề tài

## Slide 1 — Giới thiệu đề tài

**Stranded Farm** là game 3D chơi đơn trên PC, được phát triển bằng **Unity 6** và **C#** theo phong cách đồ họa **low-poly**.

Người chơi vào vai một người vận chuyển hàng hóa không gian bị mắc kẹt trên hành tinh xa lạ. Từ con tàu hư hỏng, một chiếc rover và số hạt giống còn sót lại, người chơi phải xây dựng nông trại, duy trì sự sống, bảo vệ căn cứ và thu thập linh kiện để sửa động cơ.

![Khung cảnh trồng trọt trong game](<BÁO CÁO DA/Hinhve/RealUI/Game_Farming.png>)

---

## Slide 2 — Bài toán và mục tiêu

Nhiều game kết hợp đa thể loại có các cơ chế phong phú nhưng dễ bị rời rạc. Đề tài giải quyết bài toán liên kết ba nhóm gameplay khác nhau thành một chu trình thống nhất:

- **Farming:** tạo lương thực và tài nguyên.
- **Survival:** tạo áp lực duy trì máu và độ đói.
- **Tower Defense:** tạo mục tiêu chuẩn bị và bảo vệ thành quả.

Mục tiêu của đồ án là xây dựng một prototype thể hiện được vòng lặp gameplay cốt lõi, trong đó các nhóm tài nguyên được liên kết với quá trình sinh tồn, sản xuất và phát triển căn cứ.

---

## Slide 3 — Vòng lặp gameplay cốt lõi

```mermaid
flowchart LR
    A[Trồng trọt] --> B[Thu hoạch tài nguyên]
    B --> C[Sinh tồn / Giao dịch / Chế tạo]
    C --> D[Xây dựng và tạo năng lượng]
    D --> E[Phòng thủ ban đêm]
    E --> F[Sửa chữa và nâng cấp]
    F --> A
```

- **Ban ngày:** trồng cây, thu hoạch, chế tạo, giao dịch, khám phá và chuẩn bị phòng thủ.
- **Ban đêm:** quái vật tấn công cây trồng; hệ thống phòng thủ tự động bảo vệ khu sản xuất.
- **Sau mỗi đêm:** đánh giá thiệt hại, sửa chữa và điều chỉnh chiến lược cho chu kỳ tiếp theo.

Điểm cốt lõi là sự đánh đổi tài nguyên: nông sản có thể dùng để ăn, trao đổi, chế tạo hoặc chuyển hóa thành năng lượng.

---

# Phần II — Gameplay nền tảng

## Slide 4 — Hệ thống người chơi và sinh tồn

Người chơi điều khiển nhân vật ở góc nhìn thứ nhất với các chức năng di chuyển, quan sát, tương tác, nhặt/thả vật phẩm và sử dụng công cụ.

Hệ thống sinh tồn quản lý hai chỉ số chính:

- **Máu:** giảm khi bị tấn công hoặc chịu đói; có thể hồi phục khi đủ điều kiện.
- **Độ đói:** giảm theo thời gian; thức ăn thu hoạch từ nông trại giúp duy trì chỉ số này.

Khi thất bại, hệ thống hiển thị màn hình hồi sinh và đưa người chơi trở lại vòng lặp chuẩn bị. HUD phản hồi liên tục máu, độ đói, thời gian, ngày hiện tại và trạng thái năng lượng.

---

## Slide 5 — Hệ thống trồng trọt

Từ nhu cầu duy trì độ đói, người chơi bắt đầu tạo nguồn thực phẩm bằng hoạt động nông nghiệp:

1. Sử dụng cuốc để tạo ô đất tại vị trí phù hợp.
2. Chọn hạt giống và gieo trên ô đất trống.
3. Cây thay đổi mô hình theo từng giai đoạn sinh trưởng.
4. Khi trưởng thành, cây có thể được thu hoạch để đưa nông sản vào túi đồ.

Cây trồng có trạng thái tăng trưởng và độ bền riêng. Đây vừa là nguồn tài nguyên lâu dài, vừa là mục tiêu bị quái vật tấn công vào ban đêm.

![Hệ thống trồng trọt](<BÁO CÁO DA/Hinhve/RealUI/Game_Farming.png>)

---

## Slide 6 — Túi đồ và chế tạo

Sau khi có nông sản và nguyên liệu, người chơi quản lý chúng qua các hệ thống liên kết:

- **Inventory:** lưu vật phẩm theo ô, hỗ trợ xếp chồng, kéo thả, thanh truy cập nhanh và sử dụng vật phẩm.
- **Chest:** mở rộng không gian lưu trữ và cho phép chuyển vật phẩm hai chiều với túi đồ.
- **Crafting Station:** kiểm tra công thức, tiêu thụ nguyên liệu, xử lý tiến trình chế tạo và tạo vật phẩm mới.

Dữ liệu vật phẩm và công thức được cấu hình bằng **ScriptableObject**, thuận tiện cho việc cân bằng và bổ sung nội dung.

![Giao diện chế tạo](<BÁO CÁO DA/Hinhve/RealUI/Game_Crafting_Station.png>)

---

## Slide 7 — Hệ thống trao đổi với Merchant

Merchant cho phép người chơi chuyển nông sản hoặc vật phẩm đang sở hữu thành những nguyên liệu cần thiết cho chế tạo, xây dựng và nâng cấp.

### Quy trình trao đổi

1. Người chơi tương tác với Merchant để mở danh sách đề nghị trao đổi.
2. Mỗi đề nghị thể hiện rõ **vật phẩm nhận được**, **vật phẩm cần trả** và tỷ lệ tương ứng.
3. Người chơi chọn đề nghị và điều chỉnh số lượt trao đổi; giao diện tự tính tổng đầu vào và đầu ra.
4. Hệ thống kiểm tra số vật phẩm đang sở hữu và chỗ trống trong túi đồ trước khi xác nhận.
5. Khi hợp lệ, vật phẩm dùng làm giá được trừ và phần thưởng được thêm vào inventory; kết quả được phản hồi ngay trên giao diện.

Hệ thống sử dụng mô hình **đổi vật phẩm lấy vật phẩm** thay vì phụ thuộc vào một loại tiền tệ cố định. Mỗi Merchant có thể sở hữu tên và danh sách đề nghị riêng, nhờ đó giao dịch trở thành cầu nối giữa sản xuất nông nghiệp và tiến trình phát triển căn cứ.

![Giao diện trao đổi với Merchant](<BÁO CÁO DA/Hinhve/RealUI/Game_Trading.png>)

---

# Phần III — Xây dựng và vận hành căn cứ

## Slide 8 — Xây dựng và tự động hóa nông trại

Tài nguyên và vật phẩm chế tạo được sử dụng để mở rộng căn cứ. Quy trình xây dựng gồm: **chọn công trình → xem trước vị trí → kiểm tra va chạm → xác nhận đặt**. Người chơi có thể xoay công trình, quan sát phạm vi hoạt động, kết nối hoặc tháo dỡ khi cần.

Các công trình tự động hóa chính:

- **Pump:** lấy nước, sử dụng điện và cấp nước cho tối đa hai Sprinkler.
- **Sprinkler:** tưới các ô đất trong phạm vi và tăng tốc độ sinh trưởng.
- **Harvester:** điều drone tới cây trưởng thành, thu hoạch và đưa nông sản về kho nội bộ.

![Mô hình xem trước khi xây dựng](<BÁO CÁO DA/Hinhve/RealUI/Game_Building_Preview.png>)

---

## Slide 9 — Transfer Node và mạng lưới logistics

Khi quy mô sản xuất tăng, **Transfer Node** giúp tự động luân chuyển vật phẩm thay cho thao tác thủ công.

- Mỗi node có một kho đệm và bốn cổng theo các hướng trái, phải, trước, sau.
- Cổng có ba chế độ `Import`, `Export` và `Off` để xác định chiều vận chuyển với rương liền kề.
- Hai Transfer Node có thể tạo liên kết một chiều; drone vận chuyển vật phẩm từ node nguồn đến node đích.
- Trạng thái kho, cấu hình cổng và liên kết drone được lưu cùng trạng thái thế giới.

```mermaid
flowchart LR
    A[Harvester / Rương nguồn] -->|Import| B[Transfer Node]
    B -->|Export cục bộ| C[Công trình liền kề]
    B -->|Drone| D[Transfer Node từ xa]
    D --> E[Kho hoặc công trình đích]
```

---

## Slide 10 — Hệ thống năng lượng: cầu nối trung tâm

Tự động hóa và phòng thủ tạo ra nhu cầu về điện, từ đó hình thành bài toán cân bằng năng lượng:

- **Bioreactor** và **Crystal Reactor** sử dụng kho nhiên liệu để tham gia phát điện.
- Pump, Harvester và các trụ phòng thủ là những thiết bị tiêu thụ điện.
- Hệ thống theo dõi lượng điện dự trữ, tốc độ phát và tổng tải tiêu thụ theo thời gian.
- Khi nguồn điện không đáp ứng được tải, lưới điện ngắt và các thiết bị phải chờ được cấp điện trở lại.

Năng lượng vì vậy trở thành cầu nối giữa sản xuất nông nghiệp, tự động hóa và khả năng phòng thủ căn cứ.

![Lò phản ứng sinh học](<BÁO CÁO DA/Hinhve/RealUI/Game_Bioreactor.png>)

---

# Phần IV — Thử thách và tiến trình

## Slide 11 — Chu kỳ ngày đêm và hệ thống quái vật

Chu kỳ ngày–đêm điều khiển ánh sáng, bầu trời, hiệu ứng môi trường và thời điểm phát sinh thử thách:

- **Ban ngày:** người chơi tập trung sản xuất, xây dựng và chuẩn bị năng lượng.
- **Ban đêm:** hệ thống tạo một đợt quái vật quanh ranh giới nông trại khi đang có cây trồng cần bảo vệ.
- Quy mô đợt tấn công phụ thuộc vào số ngày đã trôi qua và số lượng cây đang được trồng.
- Vị trí xuất hiện được kiểm tra trên **NavMesh**, bảo đảm quái vật có đường đi hợp lệ tới nông trại.
- Các loại quái vật mạnh hơn có thể xuất hiện khi cấp độ đợt tấn công tăng.

AI quái vật sử dụng **Finite State Machine** gồm bốn trạng thái chính:

```mermaid
flowchart LR
    A[Walk] -->|Đến gần cây| B[Attack]
    B -->|Mục tiêu di chuyển / ngoài tầm| A
    A -->|Không còn cây| C[Retreat]
    B -->|Không còn cây| C
    A -->|Hết máu| D[Dead]
    B -->|Hết máu| D
```

Quái vật tìm ô đất có cây gần nhất, di chuyển bằng NavMesh và gây sát thương theo chu kỳ. Máu, sát thương và tốc độ được tăng theo cấp độ, tạo áp lực lớn dần qua từng giai đoạn.

---

## Slide 12 — Hệ thống phòng thủ căn cứ

Để đối phó với các đợt tấn công, người chơi xây dựng trụ phòng thủ quanh khu vực sản xuất. Các trụ dùng chung một quy trình vận hành:

1. Đăng ký mức điện tiêu thụ với hệ thống năng lượng.
2. Quét các quái vật nằm trong phạm vi hoạt động.
3. Chọn mục tiêu gần nhất và xoay bộ phận ngắm về phía mục tiêu.
4. Chỉ khai hỏa khi đã ngắm đúng, đủ thời gian hồi và đang được cấp điện.

Hai loại vũ khí tiêu biểu:

- **Canon:** bắn đạn theo mục tiêu, gây sát thương đơn và có hiệu ứng âm thanh, đầu nòng, va chạm.
- **Rocket Launcher:** phóng lần lượt bốn tên lửa tự dẫn; tên lửa gây sát thương vùng trước khi hệ thống nạp lại loạt mới.

Sự phụ thuộc vào điện khiến người chơi phải cân bằng giữa số lượng trụ, năng lực phát điện và quy mô nông trại cần bảo vệ.

![Phòng thủ nông trại vào ban đêm](<BÁO CÁO DA/Hinhve/RealUI/Game_Night_Defense.png>)

---

## Slide 13 — Khám phá, nâng cấp và mục tiêu dài hạn

Sau khi căn cứ vận hành ổn định, Rover mở rộng tiến trình ra ngoài khu nông trại:

- Quét các điểm đến nằm trong phạm vi radar.
- Hiển thị vị trí, khoảng cách và cho phép di chuyển giữa các khu vực.
- Nâng cấp radar để mở rộng phạm vi khám phá.

Hoạt động khám phá và giao dịch cung cấp thêm nguyên liệu cho chuỗi chế tạo linh kiện. Về định hướng gameplay, mục tiêu dài hạn là hoàn thiện bộ phận cần thiết và sửa động cơ bị hỏng; prototype đã có chuỗi vật phẩm cùng giao diện sửa chữa để thể hiện tiến trình này.

![Giao diện di chuyển bằng rover](<BÁO CÁO DA/Hinhve/RealUI/Game_Rover_Travel.png>)

---

# Phần V — Giải pháp kỹ thuật

## Slide 14 — Giao diện và lưu tiến trình

UI được điều phối tập trung và chia thành các màn hình theo từng hoạt động:

- HUD hiển thị máu, độ đói, ngày–giờ và thông số điện.
- Inventory, Chest, Crafting, Trading, Reactor, Transfer Node, Rover và Engine Repair phục vụ các tương tác chuyên biệt.
- Player Assistant đưa ra gợi ý theo trạng thái hiện tại; màn hình respawn xử lý khi người chơi thất bại.

Tiến trình được lưu cục bộ bằng **JSON** theo ba nhóm: dữ liệu người chơi, túi đồ và trạng thái thế giới. Hệ thống có thể phục hồi vị trí, chỉ số sinh tồn, vật phẩm, thời gian, cây trồng, rương, công trình và các liên kết logistics.

---

## Slide 15 — Công nghệ và kiến trúc kỹ thuật

| Thành phần | Công nghệ | Vai trò |
|---|---|---|
| Nền tảng | Unity 6000.3.11f1, C# | Scene, prefab, vật lý, UI và gameplay |
| Đồ họa | Universal Render Pipeline | Môi trường low-poly 3D, ánh sáng và hậu kỳ |
| Điều khiển và AI | Input System, AI Navigation | Điều khiển nhân vật và tìm đường cho quái vật |
| Dữ liệu | ScriptableObject, Addressables, JSON | Cấu hình nội dung, nạp tài nguyên và lưu tiến trình |
| Triển khai | Windows PC | Chạy cục bộ, không yêu cầu máy chủ |

Mã nguồn được tổ chức theo mô-đun; các interface tương tác, sát thương và năng lượng giúp chuẩn hóa giao tiếp giữa đối tượng. Observer/Event giảm phụ thuộc giữa hệ thống, còn Object Pooling tái sử dụng các đối tượng xuất hiện thường xuyên như công trình xem trước và drone.

---

# Phần VI — Kết quả và hướng phát triển

## Slide 16 — Kết quả, điểm nổi bật và hướng phát triển

### Kết quả

Prototype đã hiện thực các mắt xích chính của vòng lặp: **trồng trọt → sinh tồn → chế tạo/giao dịch → tạo năng lượng → xây dựng → phòng thủ ban đêm → nâng cấp và sửa chữa**.

### Điểm nổi bật

- Kết hợp ba thể loại trong một vòng lặp có quan hệ nhân–quả rõ ràng.
- Dùng năng lượng làm cầu nối giữa kinh tế nông trại và phòng thủ căn cứ.
- Kiến trúc mô-đun giúp các hệ thống hoạt động độc lập nhưng vẫn trao đổi dữ liệu thống nhất.

### Hướng phát triển

- Mở rộng multiplayer co-op và đồng bộ trạng thái thế giới.
- Bổ sung cây trồng, công trình, công thức, khu vực và loại quái vật.
- Nâng cấp AI, cân bằng độ khó, nhiệm vụ, cốt truyện, âm thanh và hiệu ứng.

---

## Lời giới thiệu ngắn khi bắt đầu thuyết trình

> “Stranded Farm là prototype game 3D góc nhìn thứ nhất kết hợp mô phỏng nông trại, sinh tồn và phòng thủ căn cứ. Điểm chính của đồ án không nằm ở việc đặt nhiều cơ chế cạnh nhau, mà là liên kết chúng thành một vòng lặp thống nhất: người chơi trồng trọt để sinh tồn và tạo tài nguyên, chuyển tài nguyên thành vật phẩm hoặc năng lượng, rồi dùng chúng để bảo vệ nông trại trước các đợt tấn công ban đêm. Qua đó, mỗi quyết định sản xuất vào ban ngày đều ảnh hưởng trực tiếp đến khả năng tồn tại của người chơi vào ban đêm.”
