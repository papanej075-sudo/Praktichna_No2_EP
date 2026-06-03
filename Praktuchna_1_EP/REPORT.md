# Звіт до практичної роботи №1

**Тема:** Найпростіші класи. Інкапсуляція та властивості в C#  
**Проєкт:** Student Group Management System  
**Репозиторій GitHub:** https://github.com/papanej075-sudo/Praktichna_No1_EP

---

## 1. Що таке інкапсуляція? П'ять прикладів з коду

**Інкапсуляція** — принцип ООП, за яким внутрішній стан об'єкта приховується від зовнішнього світу через модифікатори доступу (`private`, `protected`), а взаємодія відбувається через контрольований публічний інтерфейс (властивості, методи). Це захищає дані від некоректних змін і дозволяє зосередити бізнес-логіку всередині класу.

### Приклад 1 — приватні поля класу `Student`

```csharp
private string _fullName = string.Empty;
private DateTime _dateOfBirth;
private double _averageGrade;
```

Прямий доступ до полів ззовні неможливий; зміни проходять через властивості з валідацією.

### Приклад 2 — валідація в setter властивості `FullName`

```csharp
public string FullName
{
    get => _fullName;
    set
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("ПІБ не може бути порожнім.");
        if (value.Trim().Length < 5)
            throw new ArgumentException("ПІБ має містити щонайменше 5 символів.");
        _fullName = value.Trim();
    }
}
```

Зовнішній код не може записати некоректне ПІБ — перевірка виконується всередині класу.

### Приклад 3 — приватний setter для `AverageGrade`

```csharp
public double AverageGrade
{
    get => _averageGrade;
    private set { /* валідація 0–100 */ _averageGrade = Math.Round(value, 2); }
}
```

Середній бал змінюється лише через методи `UpdateAverageGrade()` та `SyncAverageFromJournal()`, а не довільно ззовні.

### Приклад 4 — приватна колекція в `StudentGroup`

```csharp
private readonly List<Student> _students = [];
public IReadOnlyList<Student> Students => _students.AsReadOnly();
```

Список студентів не можна напряму модифікувати ззовні; додавання/видалення — через `AddStudent()` та `RemoveStudent()` з перевіркою унікальності залікової.

### Приклад 5 — інкапсуляція журналу оцінок у `GradeJournal`

```csharp
private readonly Dictionary<string, double> _grades = new();
public IReadOnlyDictionary<string, double> Grades => _grades;
```

Словник оцінок захищений; зміни — через `SetGrade()` та `RemoveGrade()` з валідацією діапазону 0–100.

---

## 2. Авто-властивості vs властивості з повною реалізацією

| Критерій | Auto-property | Full property |
|----------|---------------|---------------|
| Синтаксис | `public string Notes { get; set; }` | Окремі `get`/`set` з логікою |
| Валідація | Немає | Так, у setter |
| Коли використовувати | Прості дані без правил | Дані з бізнес-обмеженнями |

**Auto-property** застосовано для `Notes` — довільні нотатки без форматних обмежень.

**Full property** — для `FullName`, `DateOfBirth`, `PersonalEmail`, `AverageGrade`, а також для `Name`, `Specialty`, `Course` у `StudentGroup`, бо потрібна валідація або перетворення (trim, округлення, перевірка діапазону).

**Read-only обчислювані** (`Age`, `GroupSize`, `AverageGroupGrade`) — окремий підвид full property: лише `get` з логікою обчислення.

---

## 3. Для яких даних застосовано валідацію?

| Дані | Вид валідації |
|------|----------------|
| `FullName` | Непорожнє, мін. 5 символів, trim |
| `RecordBookNumber` | Рівно 8 цифр, унікальність у групі |
| `DateOfBirth` | Не в майбутньому, вік ≤ 100 |
| `AverageGrade` / оцінки в журналі | Діапазон 0–100, округлення до 2 знаків |
| `PersonalEmail` | Regex формату email, nullable |
| `Course` | Ціле число 1–6 |
| Введення в меню | Перевірка порожніх полів, формату дати `dd.MM.yyyy`, числових діапазонів |

Використовувались: перевірка на `null`/whitespace, довжина рядка, regex, діапазони чисел, бізнес-правила (унікальність залікової).

---

## 4. Read-only та init-only властивості

### Read-only (`get` без `set`)

- **`Age`** — обчислюється з `DateOfBirth`; не зберігається окремо, щоб уникнути розбіжностей.
- **`Journal`** — посилання на журнал створюється один раз: `public GradeJournal Journal { get; } = new();`
- **`GroupSize`**, **`AverageGroupGrade`** — похідні від колекції студентів.

*Навіщо:* гарантують, що значення не можна «зламати» зовнішнім присвоєнням; для обчислюваних даних — єдине джерело правди.

### Init-only (`init`)

- **`RecordBookNumber`** — `required` + `init`: обов'язковий унікальний ідентифікатор, задається лише при створенні об'єкта.
- **`EnrollmentDate`** — дата зарахування не повинна змінюватись після enrollment.

*Навіщо:* C# 9+ дозволяє ініціалізувати властивість лише в конструкторі/object initializer, що підходить для незмінних після створення атрибутів.

### Required (C# 11+)

```csharp
public required string RecordBookNumber { get; init; }
```

Компілятор вимагає вказати значення при створенні `Student`, що запобігає «безіменним» студентам без залікової.

---

## 5. Робота властивості `Age`. Чому вона обчислювана?

```csharp
public int Age => CalculateAge();

public int CalculateAge() => CalculateAgeFrom(_dateOfBirth);
```

**Age** не зберігається в полі, бо:

1. **Актуальність** — вік змінюється з часом; збережене значення застаріло б на наступний день після дня народження.
2. **DRY** — єдине джерело — `DateOfBirth`; немає ризику розсинхронізації `_age` і `_dateOfBirth`.
3. **Інкапсуляція** — зовнішній код не може підмінити вік, не змінивши дату народження.

Алгоритм враховує, чи вже минув день народження в поточному році.

---

## 6. Принцип єдиної відповідальності (SRP)

| Клас | Відповідальність |
|------|------------------|
| `Student` | Дані одного студента, валідація полів, академічна логіка (відмінник, заборгованість, вік) |
| `GradeJournal` | Зберігання оцінок за предметами та перерахунок середнього |
| `StudentGroup` | Управління колекцією студентів, пошук, статистика, серіалізація |
| `Program` | Консольне меню та взаємодія з користувачем |

Кожен клас має одну причину для змін: наприклад, зміна формату JSON стосується `StudentGroup`, а не `Student`.

---

## 7. Труднощі під час проєктування та рішення

1. **Серіалізація `Student` з `init`/`required` властивостями** — `System.Text.Json` не завжди зручно десеріалізує такі об'єкти. *Рішення:* DTO-класи `StudentData` та `StudentGroupData` для файлового збереження.

2. **Синхронізація `AverageGrade` і `GradeJournal`** — два джерела середнього балу. *Рішення:* явні методи `UpdateAverageGrade()` (ручне) та `SyncAverageFromJournal()` (з предметів).

3. **Унікальність `RecordBookNumber`** — валідація формату в `Student`, унікальність — в `StudentGroup.AddStudent()`.

4. **Пагінація в консолі** — реалізовано навігацією n/p/q по сторінках по 10 записів.

---

## 8. Що нового дізнались

- Практичне поєднання **required**, **init**, **private set** та **read-only** в одному класі.
- Проєктування **DTO** для JSON збереження окремо від доменної моделі.
- **`IReadOnlyList` / `IReadOnlyDictionary`** для безпечного надання доступу до колекцій без копіювання.
- Робота з **Git branches** для поетапної розробки (`feature/student-class`, `feature/group-management`, `feature/file-storage`).
- Важливість **розділення UI (Program)** і бізнес-логіки (Models).

---

## Структура репозиторію

```
pr1_EP/
├── .gitignore
├── REPORT.md
├── StudentGroupManagement.sln
└── StudentGroupManagement/
    ├── Program.cs              — консольне меню
    └── Models/
        ├── Student.cs
        ├── StudentStatus.cs
        ├── StudentGroup.cs
        └── GradeJournal.cs
```

## Git-гілки

| Гілка | Зміст |
|-------|--------|
| `main` | Стабільна повна версія |
| `feature/student-class` | Класи Student, StudentStatus, GradeJournal |
| `feature/group-management` | StudentGroup + меню Program |
| `feature/file-storage` | SaveToFile / LoadFromFile (JSON) |

## Запуск

```bash
cd StudentGroupManagement
dotnet run
```
