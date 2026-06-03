# Звіт до практичної роботи №2

**Тема:** Масиви. Одновимірні та двовимірні масиви в C#. Організація портів вводу/виводу. Рядки. StringBuilder  
**Проєкт:** Student Lab System (розширення Student Group Management)  
**Репозиторій GitHub:** https://github.com/papanej075-sudo/Praktichna_No2_EP

---

## 1. Різниця між одновимірними та двовимірними масивами

**Одновимірний масив** — послідовність елементів одного типу з одним індексом (`0..n-1`). У проєкті: `byte[] LabGrades` на 10 лабораторних робіт у класі `Student`. Доступ: `LabGrades[labNumber - 1]`.

**Двовимірний масив** — таблиця з двома індексами (ряд, стовпець). У проєкті: `Port[,] _matrix` розміром 16×16 у `PortMatrix` — кожна комірка є портом лабораторного місця.

| Критерій | Одновимірний | Двовимірний |
|----------|--------------|-------------|
| Індекси | `[i]` | `[row, col]` |
| Приклад | Оцінки ЛР 1–10 | 256 портів лабораторії |
| Операції | `Array.Sort`, середнє | Сканування, пошук по матриці |

---

## 2. Чому StringBuilder ефективніший за конкатенацію

Конкатенація `str = str + x` у циклі створює **новий рядок** на кожній ітерації (неізмінність `string` у .NET) — складність O(n²).

`StringBuilder` накопичує символи у внутрішньому буфері з амортизованою складністю O(n).

**Приклад з `PortLogger`:**

```csharp
_log.Append('[').Append(timestamp).Append("] ");
_log.Append("Порт #").Append(portNumber).Append(" | ");
_log.AppendLine(details);
```

Метод `GenerateLargeReport(120)` формує звіт із 120+ рядків без тисяч проміжних об'єктів `string`. У `ShowDetailedInfo`, `ShowMenu`, `ScanMatrix` також використано `StringBuilder`.

---

## 3. Симуляція портів вводу/виводу

Клас **`Port`** моделює апаратний порт:

- `byte[] DataBuffer` — 64 байти (буфер обміну);
- `IsOpen` — стан порту;
- `Write` / `Read` — запис і читання байтів.

Клас **`PortMatrix`** містить `Port[,]` 16×16 = 256 портів. Методи: `OpenPort`, `ClosePort`, `WriteToPort`, `ReadFromPort`, `ScanMatrix`, `FindOpenPortsByDevice`.

Лог операцій веде **`PortLogger`** (StringBuilder + файл `port_log.txt`).

---

## 4. Інтеграція масивів у систему з ПР №1

- Клас `Student` з ПР №1 розширено полем `LabGrades` та прив'язкою `PortRow` / `PortCol`.
- `StudentGroup` отримав `PortMatrix`, `AssignStudentToPort`, `GetStudentsByPortStatus`.
- Симуляція лабораторної (меню п. 9): `AddLabGrade` → запис у `byte[]` + `WriteToPort` на прив'язаний порт.
- JSON-збереження доповнено `LabGrades`, координатами порту та станом матриці.

Папка `Praktuchna_1_EP` збережена в репозиторії як базова версія ПР №1.

---

## 5. Логіка матриці 16×16

1. `Initialize()` — створює `Port(row*16+col, "LabDevice-RxxCyy")` для кожної комірки.
2. Координати валідуються `ValidateCoordinates` (виняток `IndexOutOfRangeException`).
3. `GetFullMatrixState()` — ASCII-сітка: `O` = відкритий, `.` = закритий.
4. `ScanMatrix()` — список усіх відкритих портів.
5. `FindOpenPortsByDevice` — пошук у 2D за підрядком у `DeviceName`.

---

## 6. Труднощі та рішення

| Проблема | Рішення |
|----------|---------|
| Індекс лабораторної 1–10 vs масив 0–9 | Метод `AddLabGrade(labNumber, grade)` з перевіркою діапазону |
| Закритий порт при записі | `PortException` + авто-відкриття при симуляції ЛР |
| Клонування стану порту | `ICloneable` + `RestoreState` для JSON |
| Конфлікт `switch` і `%` у StringBuilder | Дужки: `(i % 3) switch { ... }` |

---

## 7. Масиви vs List&lt;T&gt;

| Використано масив | Чому |
|-------------------|------|
| `byte[] LabGrades` | Фіксовано 10 ЛР за завданням |
| `byte[] DataBuffer` | Фіксований буфер 64 байти порту |
| `Port[,]` 16×16 | Фіксована топологія лабораторії |

`List<Student>` залишено для групи — кількість студентів динамічна. Масиви обрані свідомо там, де розмір заданий умовою задачі.

---

## 8. Що нового дізнався

- Практична різниця між 1D і 2D масивами при моделюванні «смуги» даних vs «сітки» пристроїв.
- `StringBuilder` критичний для логів і великих звітів.
- Інтеграція нових структур у існуючу ООП-систему через розширення, а не переписування з нуля.
- Git Flow з feature-гілками для поетапної здачі роботи.

---

## Git

**Репозиторій:** https://github.com/papanej075-sudo/Praktichna_No2_EP

### Граф комітів (`git log --oneline --graph --all`)

```
* 3f9a0a3 feat: JSON persistence for lab grades and port matrix state
* 0e8ab3a docs: add REPORT.md and finalize PR2 documentation
* f465105 feat: extended console menu and group-port integration
* f541566 feat: add PortLogger with StringBuilder accumulation
* f915e56 feat: implement 16x16 PortMatrix with 2D array
* a2dd022 feat: implement Port class with 64-byte buffer and ICloneable
* ca64c83 feat: add LabGrades byte array and lab methods to Student
* bd419f5 chore: initialize university repo with Praktuchna_1_EP
```

### Статистика гілок

| Показник | Значення |
|----------|----------|
| Feature-гілок | 7 |
| Основних гілок | main, develop |
| Усього комітів | 8 |
| Тег | v2.0 |

Коміти оформлені у форматі [Conventional Commits](https://www.conventionalcommits.org/): `feat:`, `docs:`, `refactor:`.

---

## Запуск

```bash
cd Praktuchna_2_EP/StudentLabSystem
dotnet run
```

Рекомендований порядок перевірки: п. 3 → 4 → 8 → 9 → 10 → 12 → 13.
