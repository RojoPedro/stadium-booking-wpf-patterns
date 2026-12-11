# Stadium Booking WPF Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a clean, study-grade WPF + C# (.NET 10) Stadium Ticket Booking desktop application featuring Strategy, Factory Method (+ Simple Factory), Decorator, and Observer patterns, pure MVVM with an explicit Composition Root, a native 3D modular stadium (`Viewport3D`), cart/checkout with anti-overbooking, and an xUnit test suite.

**Architecture:** Three-project `.NET 10` solution (`StadiumBooking.Core` on `net10.0`, `StadiumBooking.Wpf` on `net10.0-windows` with zero NuGet packages, and `StadiumBooking.Tests` on `net10.0-windows` with xUnit). Domain models, the 4 design patterns, and `BookingManager` live in `Core` with zero UI references; `Wpf` provides explicit `ViewModelBase`/`RelayCommand`, disposable Observer ViewModels, `App.xaml.cs` as Composition Root, and a native `Viewport3D` modular stadium isolated under `Rendering3D/`.

**Tech Stack:** C# / .NET 10 (`10.0.301`), WPF (`net10.0-windows`, `Viewport3D`), xUnit (`StadiumBooking.Tests`), Git.

**Spec:** [stadium-booking-design.md](file:///C:/Users/pedro.rojo/.gemini/antigravity/brain/bed4b560-f4af-49c9-9b48-a0e33ed32884/stadium-booking-design.md)

## Global Constraints
- Target project root: `C:\Users\pedro.rojo\.gemini\antigravity\scratch\StadiumBookingWpf`.
- `StadiumBooking.Core` targets `net10.0` with **zero** NuGet packages and **zero** WPF references.
- `StadiumBooking.Wpf` targets `net10.0-windows` (`<UseWPF>true</UseWPF>`) with **zero** external NuGet packages (no CommunityToolkit.Mvvm, no external DI container, no HelixToolkit).
- No Adapter pattern anywhere (explicitly excluded by the user).
- Explicit `INotifyPropertyChanged` (`ViewModelBase`), explicit `ICommand` (`RelayCommand`), explicit Composition Root (`App.xaml.cs`), and explicit `-=` unsubscription via `IDisposable` on Observer ViewModels.
- UI copy and `README.md` study guide in Italian; C# types/members in clean English/consistent naming.

## Review Focus
1. **Aggregate overbooking across multiple cart lines for the same sector:** Adding 2 separate cart lines for the same sector whose sum exceeds `AvailableSeats` must be rejected by `AddToCart` and guarded again inside `Checkout`. (Pinned in Task 4)
2. **Zero-capacity sector division guard:** A closed sector with `TotalCapacity == 0` (Parterre in Championship/Derby) must return `AvailabilityRatio == 0m` and never divide by zero in pricing strategies or occupancy calculations. (Pinned in Task 1 & Task 4)
3. **Switching events while cart has items:** Calling `SelectEvent` must clear the cart and raise both `ActiveEventChanged` and `CartChanged` so tickets from one event can never be checked out against another. (Pinned in Task 4)
4. **Decorator per-ticket multiplication & invalid input:** Stacked decorators on `Quantity > 1` must add each extra per ticket (`GetTotalPrice() == GetUnitPrice() * Quantity`), and `BaseTicketOrder` must reject `quantity <= 0` or `baseUnitPrice < 0`. (Pinned in Task 3)
5. **Memory leak prevention on `Dispose()`:** After `Dispose()` on `StatsViewModel` and `ActivityLogViewModel`, subsequent `BookingConfirmed` / `ActiveEventChanged` events must not mutate disposed ViewModels. (Pinned in Task 5)

---

### Task 1: Solution Scaffolding, Domain Models & Strategy Pattern

**Files:**
- Create: `StadiumBookingWpf.sln`
- Create: `src/StadiumBooking.Core/StadiumBooking.Core.csproj`
- Create: `src/StadiumBooking.Core/Domain/EventType.cs`
- Create: `src/StadiumBooking.Core/Domain/SectorId.cs`
- Create: `src/StadiumBooking.Core/Domain/SectorState.cs`
- Create: `src/StadiumBooking.Core/Domain/StadiumEvent.cs`
- Create: `src/StadiumBooking.Core/Patterns/Strategy/IPricingStrategy.cs`
- Create: `src/StadiumBooking.Core/Patterns/Strategy/ChampionshipMatchPricingStrategy.cs`
- Create: `src/StadiumBooking.Core/Patterns/Strategy/LiveConcertPricingStrategy.cs`
- Create: `src/StadiumBooking.Core/Patterns/Strategy/DerbyFinalPricingStrategy.cs`
- Create: `tests/StadiumBooking.Tests/StadiumBooking.Tests.csproj`
- Test: `tests/StadiumBooking.Tests/PricingStrategyTests.cs`

**Interfaces:**
- Consumes: None
- Produces:
  - `enum EventType { ChampionshipMatch, LiveConcert, DerbyFinal }`
  - `enum SectorId { CurvaNord, CurvaSud, TribunaOvest, TribunaEst, TribunaVip, Parterre }`
  - `class SectorState(SectorId id, string name, int totalCapacity, bool isOpen, int initialSoldSeats = 0)` with properties `Id`, `Name`, `TotalCapacity`, `SoldSeats`, `IsOpen`, `AvailableSeats`, `AvailabilityRatio` (`0m` when `TotalCapacity == 0`), and `void RegisterSoldSeats(int quantity)`
  - `interface IPricingStrategy { string StrategyName { get; } decimal CalculateUnitPrice(SectorState sector); }`
  - `class StadiumEvent(Guid id, string title, EventType type, DateTime date, IPricingStrategy pricingStrategy, IEnumerable<SectorState> sectors)` with `GetSector(SectorId)`, `GetUnitPrice(SectorId)`
  - `record CartItem(Guid Id, SectorId SectorId, string SectorName, ITicketOrder Order)` *(note: `ITicketOrder` minimal interface added in Task 3 or declared cleanly — declare `ITicketOrder` in Task 1 or create `CartItem`/`Booking` in Task 3/4 so every task compiles independently! Decision: create `CartItem`, `Booking`, `BookingResult` in Task 4 when `ITicketOrder` exists so Task 1 compiles cleanly without forward references.)*

- [ ] **Step 1: Initialize repo & scaffold `StadiumBookingWpf.sln`, `StadiumBooking.Core`, and `StadiumBooking.Tests`**

Create `C:\Users\pedro.rojo\.gemini\antigravity\scratch\StadiumBookingWpf`, run `git init`, create `StadiumBooking.Core` (`classlib`, `net10.0`), `StadiumBooking.Tests` (`xunit`, `net10.0-windows` with `<UseWPF>true</UseWPF>` so Task 5 can also test WPF ViewModels), add project reference `Tests -> Core`, and wire both into `StadiumBookingWpf.sln`. Remove default `Class1.cs` and `UnitTest1.cs`.

- [ ] **Step 2: Write failing tests in `tests/StadiumBooking.Tests/PricingStrategyTests.cs`**

```csharp
[Fact]
public void ChampionshipStrategy_ReturnsExpectedBasePrices_AndZeroForClosedParterre()
{
    var strategy = new ChampionshipMatchPricingStrategy();
    Assert.Equal(25m, strategy.CalculateUnitPrice(new SectorState(SectorId.CurvaNord, "Curva Nord", 200, true)));
    Assert.Equal(45m, strategy.CalculateUnitPrice(new SectorState(SectorId.TribunaEst, "Tribuna Est", 120, true)));
    Assert.Equal(60m, strategy.CalculateUnitPrice(new SectorState(SectorId.TribunaOvest, "Tribuna Ovest", 120, true)));
    Assert.Equal(120m, strategy.CalculateUnitPrice(new SectorState(SectorId.TribunaVip, "Tribuna VIP", 40, true)));
    Assert.Equal(0m, strategy.CalculateUnitPrice(new SectorState(SectorId.Parterre, "Parterre", 0, false)));
}

[Fact]
public void LiveConcertStrategy_AppliesSurge_WhenAvailabilityBelow30Percent()
{
    var strategy = new LiveConcertPricingStrategy();
    var plenty = new SectorState(SectorId.Parterre, "Parterre", 100, true, initialSoldSeats: 20);
    var scarce = new SectorState(SectorId.Parterre, "Parterre", 100, true, initialSoldSeats: 75);
    Assert.Equal(85m, strategy.CalculateUnitPrice(plenty));
    Assert.Equal(93.50m, strategy.CalculateUnitPrice(scarce)); // +10%
}

[Fact]
public void DerbyFinalStrategy_Applies150PercentBase_And20PercentSurgeBelow20PercentAvailability()
{
    var strategy = new DerbyFinalPricingStrategy();
    var normal = new SectorState(SectorId.TribunaOvest, "Tribuna Ovest", 100, true, initialSoldSeats: 50);
    var almostSoldOut = new SectorState(SectorId.TribunaOvest, "Tribuna Ovest", 100, true, initialSoldSeats: 85);
    Assert.Equal(90m, strategy.CalculateUnitPrice(normal));        // 60 * 1.5
    Assert.Equal(108m, strategy.CalculateUnitPrice(almostSoldOut)); // 90 * 1.2
}

[Fact]
public void ZeroCapacitySector_DoesNotThrowDivideByZero()
{
    var closed = new SectorState(SectorId.Parterre, "Parterre", 0, false);
    Assert.Equal(0m, closed.AvailabilityRatio);
    Assert.Equal(0m, new DerbyFinalPricingStrategy().CalculateUnitPrice(closed));
}
```

- [ ] **Step 3: Run tests to verify failure**

Run: `dotnet test`
Expected: FAIL (compile error — types do not exist yet).

- [ ] **Step 4: Implement Domain models (`EventType`, `SectorId`, `SectorState`, `StadiumEvent`) and Strategy classes**

Pin exact pricing values from spec:
- `ChampionshipMatchPricingStrategy` (`"Tariffa Campionato"`): CurvaNord/CurvaSud `25m`, TribunaEst `45m`, TribunaOvest `60m`, TribunaVip `120m`, Parterre `0m` (returns `0m` if `!sector.IsOpen`).
- `LiveConcertPricingStrategy` (`"Tariffa Concerto Live"`): Parterre `85m`, TribunaVip `140m`, TribunaOvest/TribunaEst `70m`, CurvaNord/CurvaSud `40m`; if `sector.IsOpen && sector.AvailabilityRatio < 0.30m` multiply by `1.10m` (rounded to 2 decimals).
- `DerbyFinalPricingStrategy` (`"Tariffa Finale / Derby"`): `1.5m` × Championship base prices; if `sector.IsOpen && sector.AvailabilityRatio < 0.20m` multiply by `1.20m` (rounded to 2 decimals).

- [ ] **Step 5: Run tests to verify pass**

Run: `dotnet test --filter PricingStrategyTests`
Expected: PASS (4/4).

- [ ] **Step 6: Commit**

```powershell
git add .
git commit -m "feat: scaffold solution with core domain models and pricing strategies"
```

---

### Task 2: Factory Method (`StadiumEventCreator`) & Simple Factory (`EventCreatorFactory`)

**Files:**
- Create: `src/StadiumBooking.Core/Patterns/Factory/StadiumEventCreator.cs`
- Create: `src/StadiumBooking.Core/Patterns/Factory/ChampionshipMatchCreator.cs`
- Create: `src/StadiumBooking.Core/Patterns/Factory/LiveConcertCreator.cs`
- Create: `src/StadiumBooking.Core/Patterns/Factory/DerbyFinalCreator.cs`
- Create: `src/StadiumBooking.Core/Patterns/Factory/EventCreatorFactory.cs`
- Test: `tests/StadiumBooking.Tests/EventFactoryTests.cs`

**Interfaces:**
- Consumes: `EventType`, `SectorId`, `SectorState`, `StadiumEvent`, `IPricingStrategy` + concrete strategies from Task 1.
- Produces:
  - `abstract class StadiumEventCreator` with `public abstract EventType EventType { get; }`, `protected abstract string DefaultTitle { get; }`, `protected abstract IPricingStrategy CreatePricingStrategy();`, `protected abstract List<SectorState> CreateSectors();`, and `public StadiumEvent CreateEvent(DateTime date)`
  - `ChampionshipMatchCreator`, `LiveConcertCreator`, `DerbyFinalCreator`
  - `class EventCreatorFactory` with `public StadiumEventCreator GetCreator(EventType eventType)`

- [ ] **Step 1: Write failing tests in `tests/StadiumBooking.Tests/EventFactoryTests.cs`**

```csharp
[Fact]
public void ChampionshipCreator_ClosesParterre_AndUsesChampionshipStrategy()
{
    var ev = new ChampionshipMatchCreator().CreateEvent(new DateTime(2026, 5, 10));
    Assert.Equal(EventType.ChampionshipMatch, ev.Type);
    Assert.IsType<ChampionshipMatchPricingStrategy>(ev.PricingStrategy);
    Assert.Equal(6, ev.Sectors.Count);
    Assert.False(ev.GetSector(SectorId.Parterre).IsOpen);
    Assert.True(ev.GetSector(SectorId.CurvaNord).IsOpen);
}

[Fact]
public void LiveConcertCreator_OpensParterre_AndUsesConcertStrategy()
{
    var ev = new LiveConcertCreator().CreateEvent(new DateTime(2026, 6, 20));
    Assert.IsType<LiveConcertPricingStrategy>(ev.PricingStrategy);
    Assert.True(ev.GetSector(SectorId.Parterre).IsOpen);
    Assert.True(ev.GetSector(SectorId.Parterre).AvailableSeats > 0);
}

[Fact]
public void DerbyFinalCreator_SeedsPresoldSeats_AndClosesParterre()
{
    var ev = new DerbyFinalCreator().CreateEvent(new DateTime(2026, 7, 1));
    Assert.IsType<DerbyFinalPricingStrategy>(ev.PricingStrategy);
    Assert.False(ev.GetSector(SectorId.Parterre).IsOpen);
    Assert.Contains(ev.Sectors, s => s.IsOpen && s.SoldSeats > 0);
}

[Fact]
public void EventCreatorFactory_MapsAllEventTypes_AndThrowsOnUnknown()
{
    var factory = new EventCreatorFactory();
    Assert.IsType<ChampionshipMatchCreator>(factory.GetCreator(EventType.ChampionshipMatch));
    Assert.IsType<LiveConcertCreator>(factory.GetCreator(EventType.LiveConcert));
    Assert.IsType<DerbyFinalCreator>(factory.GetCreator(EventType.DerbyFinal));
    Assert.Throws<ArgumentOutOfRangeException>(() => factory.GetCreator((EventType)999));
}
```

- [ ] **Step 2: Run tests to verify failure**

Run: `dotnet test --filter EventFactoryTests`
Expected: FAIL (compile error).

- [ ] **Step 3: Implement `StadiumEventCreator`, the 3 Concrete Creators, and `EventCreatorFactory`**

Pin exact capacities per spec:
- `ChampionshipMatchCreator`: CurvaNord `200`, CurvaSud `200`, TribunaEst `120`, TribunaOvest `120`, TribunaVip `40`, Parterre `0` (`isOpen: false`). Seed modest initial sold seats (e.g., 15–30) or `0`? Seed `0` for Championship so it starts all green; seed mixed presold seats in `DerbyFinalCreator` (e.g., TribunaVip `35/40` sold → `<15%` red & surge active; TribunaOvest `75/120` sold → amber; CurvaNord `80/200` sold → green) so switching to Derby immediately showcases all color states + surge pricing!
- `LiveConcertCreator`: Parterre `300` (`isOpen: true`, `60` presold), CurvaNord `140`, CurvaSud `80` (reduced for stage), TribunaEst `120`, TribunaOvest `120`, TribunaVip `40`.

- [ ] **Step 4: Run tests to verify pass**

Run: `dotnet test --filter EventFactoryTests`
Expected: PASS (4/4).

- [ ] **Step 5: Commit**

```powershell
git add src/StadiumBooking.Core/Patterns/Factory tests/StadiumBooking.Tests/EventFactoryTests.cs
git commit -m "feat: add Factory Method event creators and EventCreatorFactory"
```

---

### Task 3: Decorator Pattern (`ITicketOrder`)

**Files:**
- Create: `src/StadiumBooking.Core/Patterns/Decorator/ITicketOrder.cs`
- Create: `src/StadiumBooking.Core/Patterns/Decorator/BaseTicketOrder.cs`
- Create: `src/StadiumBooking.Core/Patterns/Decorator/CancellationInsuranceDecorator.cs`
- Create: `src/StadiumBooking.Core/Patterns/Decorator/FastTrackDecorator.cs`
- Create: `src/StadiumBooking.Core/Patterns/Decorator/VipLoungeDecorator.cs`
- Test: `tests/StadiumBooking.Tests/TicketDecoratorTests.cs`

**Interfaces:**
- Consumes: None
- Produces:
  - `interface ITicketOrder { int Quantity { get; } decimal GetUnitPrice(); decimal GetTotalPrice(); string GetDescription(); }`
  - `class BaseTicketOrder(string sectorName, decimal baseUnitPrice, int quantity)`
  - `class CancellationInsuranceDecorator(ITicketOrder inner)` (`+12m` per ticket, `"+ Assicurazione annullamento"`)
  - `class FastTrackDecorator(ITicketOrder inner)` (`+8m` per ticket, `"+ Fast Track"`)
  - `class VipLoungeDecorator(ITicketOrder inner)` (`+35m` per ticket, `"+ Lounge VIP"`)

- [ ] **Step 1: Write failing tests in `tests/StadiumBooking.Tests/TicketDecoratorTests.cs`**

```csharp
[Fact]
public void BaseTicketOrder_ComputesTotalAndDescription()
{
    ITicketOrder order = new BaseTicketOrder("Tribuna Ovest", 60m, 2);
    Assert.Equal(2, order.Quantity);
    Assert.Equal(60m, order.GetUnitPrice());
    Assert.Equal(120m, order.GetTotalPrice());
    Assert.Equal("Tribuna Ovest x2", order.GetDescription());
}

[Fact]
public void StackedDecorators_AddPerTicketExtras_AndComposeDescription()
{
    ITicketOrder order = new BaseTicketOrder("Tribuna Ovest", 60m, 3);
    order = new CancellationInsuranceDecorator(order); // +12
    order = new FastTrackDecorator(order);             // +8
    order = new VipLoungeDecorator(order);             // +35

    Assert.Equal(115m, order.GetUnitPrice());
    Assert.Equal(345m, order.GetTotalPrice());
    Assert.Equal("Tribuna Ovest x3 + Assicurazione annullamento + Fast Track + Lounge VIP", order.GetDescription());
}

[Fact]
public void BaseTicketOrder_RejectsInvalidQuantityOrNegativePrice()
{
    Assert.Throws<ArgumentOutOfRangeException>(() => new BaseTicketOrder("Curva", 25m, 0));
    Assert.Throws<ArgumentOutOfRangeException>(() => new BaseTicketOrder("Curva", -1m, 1));
}
```

- [ ] **Step 2: Run tests to verify failure**

Run: `dotnet test --filter TicketDecoratorTests`
Expected: FAIL (compile error).

- [ ] **Step 3: Implement `ITicketOrder`, `BaseTicketOrder`, and the 3 Concrete Decorators**

Each decorator validates `inner ?? throw new ArgumentNullException(nameof(inner))`, forwards `Quantity => _inner.Quantity`, adds its fixed per-ticket surcharge in `GetUnitPrice()`, computes `GetTotalPrice() => GetUnitPrice() * Quantity`, and appends its label to `_inner.GetDescription()`.

- [ ] **Step 4: Run tests to verify pass**

Run: `dotnet test --filter TicketDecoratorTests`
Expected: PASS (3/3).

- [ ] **Step 5: Commit**

```powershell
git add src/StadiumBooking.Core/Patterns/Decorator tests/StadiumBooking.Tests/TicketDecoratorTests.cs
git commit -m "feat: add ITicketOrder and composable ticket extra decorators"
```

---

### Task 4: Observer Pattern & Cart/Checkout Service (`BookingManager`)

**Files:**
- Create: `src/StadiumBooking.Core/Domain/CartItem.cs`
- Create: `src/StadiumBooking.Core/Domain/Booking.cs`
- Create: `src/StadiumBooking.Core/Services/BookingResult.cs`
- Create: `src/StadiumBooking.Core/Services/BookingManager.cs`
- Test: `tests/StadiumBooking.Tests/BookingManagerTests.cs`

**Interfaces:**
- Consumes: `EventType`, `SectorId`, `SectorState`, `StadiumEvent`, `EventCreatorFactory`, `ITicketOrder`.
- Produces:
  - `record CartItem(Guid Id, SectorId SectorId, string SectorName, ITicketOrder Order)`
  - `record Booking(Guid Id, DateTime Timestamp, EventType EventType, string EventTitle, IReadOnlyList<CartItem> Items, decimal TotalAmount, int TotalTickets)`
  - `record BookingResult(bool Success, string? ErrorMessage, Booking? Booking)` with static helpers `Ok(Booking?)` and `Fail(string)`
  - `class BookingManager(EventCreatorFactory creatorFactory)`:
    - Properties: `IReadOnlyList<StadiumEvent> Events`, `StadiumEvent ActiveEvent`, `IReadOnlyList<CartItem> CartItems`, `decimal CartTotal`
    - Events: `event Action<StadiumEvent>? ActiveEventChanged`, `event Action? CartChanged`, `event Action<Booking>? BookingConfirmed`
    - Methods: `void SelectEvent(EventType eventType)`, `BookingResult AddToCart(SectorId sectorId, ITicketOrder order)`, `bool RemoveFromCart(Guid cartItemId)`, `BookingResult Checkout()`, `IReadOnlyList<Booking> GetBookingsForActiveEvent()`, `decimal GetTotalRevenueForActiveEvent()`, `int GetTotalSoldSeatsForActiveEvent()`, `double GetOccupancyPercentageForActiveEvent()`

- [ ] **Step 1: Write failing tests in `tests/StadiumBooking.Tests/BookingManagerTests.cs`**

Cover:
1. `InitializesThreeEvents_WithChampionshipAsDefault`
2. `AddToCart_RejectsClosedSector_AndAggregateOverbookingAcrossLines` (e.g., Derby TribunaVip has 5 free seats: adding 3 succeeds, adding 3 more fails with descriptive error)
3. `Checkout_DecrementsSeats_ClearsCart_AndNotifiesObservers` (verifies `BookingConfirmed` receives exact total & ticket count, `CartChanged` fires, and `GetTotalRevenueForActiveEvent()` updates)
4. `Checkout_EmptyCart_ReturnsFailure_WithoutFiringEvent`
5. `SelectEvent_ClearsCart_AndRaisesActiveEventChangedAndCartChanged`
6. `ObserverUnsubscription_StopsReceivingBookingConfirmed`

- [ ] **Step 2: Run tests to verify failure**

Run: `dotnet test --filter BookingManagerTests`
Expected: FAIL (compile error).

- [ ] **Step 3: Implement `CartItem`, `Booking`, `BookingResult`, and `BookingManager`**

Validate aggregate reserved seats per `SectorId` (`existingInCartForSector + order.Quantity <= sector.AvailableSeats`) both in `AddToCart` and in `Checkout` (group by `SectorId` before mutating any sector so a failed checkout never partially mutates state). Compute `GetOccupancyPercentageForActiveEvent()` safely (`0.0` if total open capacity is `0`).

- [ ] **Step 4: Run tests to verify pass**

Run: `dotnet test --filter BookingManagerTests`
Expected: PASS (6/6).

- [ ] **Step 5: Commit**

```powershell
git add src/StadiumBooking.Core/Domain src/StadiumBooking.Core/Services tests/StadiumBooking.Tests/BookingManagerTests.cs
git commit -m "feat: add BookingManager application service with Observer events and cart checkout"
```

---

### Task 5: WPF Project, Pure MVVM Infrastructure, ViewModels & Composition Root

**Files:**
- Create: `src/StadiumBooking.Wpf/StadiumBooking.Wpf.csproj` (`net10.0-windows`, `UseWPF`, zero NuGet packages, references `StadiumBooking.Core`)
- Modify: `StadiumBookingWpf.sln` (add `StadiumBooking.Wpf`)
- Create: `src/StadiumBooking.Wpf/Infrastructure/ViewModelBase.cs`
- Create: `src/StadiumBooking.Wpf/Infrastructure/RelayCommand.cs`
- Create: `src/StadiumBooking.Wpf/ViewModels/SectorViewModel.cs`
- Create: `src/StadiumBooking.Wpf/ViewModels/BookingPanelViewModel.cs`
- Create: `src/StadiumBooking.Wpf/ViewModels/CartViewModel.cs`
- Create: `src/StadiumBooking.Wpf/ViewModels/StatsViewModel.cs`
- Create: `src/StadiumBooking.Wpf/ViewModels/ActivityLogViewModel.cs`
- Create: `src/StadiumBooking.Wpf/ViewModels/MainViewModel.cs`
- Create: `src/StadiumBooking.Wpf/App.xaml`
- Create: `src/StadiumBooking.Wpf/App.xaml.cs`
- Modify: `tests/StadiumBooking.Tests/StadiumBooking.Tests.csproj` (add reference to `StadiumBooking.Wpf`)
- Test: `tests/StadiumBooking.Tests/ViewModelObserverTests.cs`

**Interfaces:**
- Consumes: `BookingManager`, `StadiumEvent`, `SectorState`, `ITicketOrder` + decorators from `Core`.
- Produces:
  - `ViewModelBase : INotifyPropertyChanged` (`SetProperty<T>`, `OnPropertyChanged`)
  - `RelayCommand : ICommand` (`RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)`, `RaiseCanExecuteChanged()`)
  - `SectorViewModel`: `SectorId`, `Name`, `TotalCapacity`, `AvailableSeats`, `IsOpen`, `UnitPrice`, `StatusLabel`, `OccupancyBand` (`enum SectorOccupancyBand { Closed, HighAvailability, MediumAvailability, LowOrSoldOut }`), `IsSelected`, `Refresh(SectorState, decimal)`
  - `BookingPanelViewModel`: `SelectedSector`, `Quantity` (1..10), `IncludeInsurance`, `IncludeFastTrack`, `IncludeVipLounge`, `PreviewUnitPrice`, `PreviewTotalPrice`, `PreviewDescription`, `FeedbackMessage`, `IsFeedbackError`, `AddToCartCommand`, `BuildCurrentOrder()`
  - `CartViewModel : IDisposable`: `ObservableCollection<CartItem> Items`, `TotalAmount`, `CanCheckout`, `LastReceiptMessage`, `RemoveItemCommand`, `CheckoutCommand`
  - `StatsViewModel : IDisposable`: `TotalRevenue`, `TotalTicketsSold`, `OccupancyPercentage`, `ActiveStrategyName`
  - `ActivityLogViewModel : IDisposable`: `ObservableCollection<string> Entries`
  - `MainViewModel : IDisposable`: `Events`, `SelectedEvent`, `Sectors`, `BookingPanel`, `Cart`, `Stats`, `ActivityLog`, `SelectEventCommand`, `SelectSector(SectorId)`

- [ ] **Step 1: Scaffold `StadiumBooking.Wpf.csproj` and add references to solution and tests**

Ensure `StadiumBooking.Wpf.csproj` has `<OutputType>WinExe</OutputType>`, `<TargetFramework>net10.0-windows</TargetFramework>`, `<UseWPF>true</UseWPF>`, `<Nullable>enable</Nullable>`, and zero `<PackageReference>` entries.

- [ ] **Step 2: Write failing tests in `tests/StadiumBooking.Tests/ViewModelObserverTests.cs`**

```csharp
[Fact]
public void StatsAndActivityLog_UpdateOnBookingConfirmed_AndStopUpdatingAfterDispose()
{
    var manager = new BookingManager(new EventCreatorFactory());
    var stats = new StatsViewModel(manager);
    var log = new ActivityLogViewModel(manager);

    int initialLogCount = log.Entries.Count;
    var order = new BaseTicketOrder("Curva Nord", 25m, 2);
    Assert.True(manager.AddToCart(SectorId.CurvaNord, order).Success);
    Assert.True(manager.Checkout().Success);

    Assert.Equal(50m, stats.TotalRevenue);
    Assert.True(log.Entries.Count > initialLogCount);

    // Unsubscribe via Dispose (-=)
    stats.Dispose();
    log.Dispose();
    int logCountAfterDispose = log.Entries.Count;

    Assert.True(manager.AddToCart(SectorId.CurvaNord, new BaseTicketOrder("Curva Nord", 25m, 2)).Success);
    Assert.True(manager.Checkout().Success);

    Assert.Equal(50m, stats.TotalRevenue);            // unchanged after Dispose!
    Assert.Equal(logCountAfterDispose, log.Entries.Count); // unchanged after Dispose!
}

[Fact]
public void BookingPanelViewModel_ComposesDecoratorsLive_FromCheckboxes()
{
    var manager = new BookingManager(new EventCreatorFactory());
    var panel = new BookingPanelViewModel(manager);
    var sectorVm = new SectorViewModel(manager.ActiveEvent.GetSector(SectorId.TribunaOvest), 60m);

    panel.SelectedSector = sectorVm;
    panel.Quantity = 2;
    panel.IncludeInsurance = true;
    panel.IncludeFastTrack = true;

    Assert.Equal(80m, panel.PreviewUnitPrice);
    Assert.Equal(160m, panel.PreviewTotalPrice);
    Assert.Contains("Assicurazione", panel.PreviewDescription);
    Assert.Contains("Fast Track", panel.PreviewDescription);
}
```

- [ ] **Step 3: Run tests to verify failure**

Run: `dotnet test --filter ViewModelObserverTests`
Expected: FAIL (compile error).

- [ ] **Step 4: Implement `ViewModelBase`, `RelayCommand`, all ViewModels, and `App.xaml` / `App.xaml.cs` (Composition Root)**

Keep a minimal temporary `Views/MainWindow.xaml` stub only if needed for `App.xaml.cs` compilation, or implement `App.xaml.cs` + `MainWindow` stub cleanly so Task 5 compiles and passes all unit tests. Ensure `App.xaml` omits `StartupUri` and `App.xaml.cs` overrides `OnStartup` (explicit Composition Root!) and `OnExit` (`_mainViewModel?.Dispose()`).

- [ ] **Step 5: Run all tests to verify pass**

Run: `dotnet test`
Expected: PASS (all Core + ViewModel tests green).

- [ ] **Step 6: Commit**

```powershell
git add src/StadiumBooking.Wpf tests/StadiumBooking.Tests StadiumBookingWpf.sln
git commit -m "feat: add pure MVVM infrastructure, disposable Observer ViewModels, and Composition Root"
```

---

### Task 6: Modular 3D Stadium (`Viewport3D`), `MainWindow.xaml` & Study Guide `README.md`

**Files:**
- Create: `src/StadiumBooking.Wpf/Rendering3D/StadiumMeshBuilder.cs`
- Create: `src/StadiumBooking.Wpf/Rendering3D/Stadium3DControl.xaml`
- Create: `src/StadiumBooking.Wpf/Rendering3D/Stadium3DControl.xaml.cs`
- Create: `src/StadiumBooking.Wpf/Views/MainWindow.xaml`
- Create: `src/StadiumBooking.Wpf/Views/MainWindow.xaml.cs`
- Create: `README.md`

**Interfaces:**
- Consumes: `MainViewModel`, `SectorViewModel`, `SectorOccupancyBand`, `SectorId` from Task 5.
- Produces: Complete runnable WPF desktop application with interactive modular 3D stadium + hover overlay + click selection + full booking/cart/checkout UI + Italian study guide `README.md`.

- [ ] **Step 1: Implement `StadiumMeshBuilder.cs`**

Pure `System.Windows.Media.Media3D` geometry helper that builds:
- A dark stadium base + green pitch rectangle (with subtle white center line/field trim)
- 6 distinct, well-proportioned modular tiered stadium blocks (`MeshGeometry3D` boxes/stepped tiers) positioned around the pitch:
  - `CurvaNord` (north end)
  - `CurvaSud` (south end)
  - `TribunaOvest` (west sideline)
  - `TribunaEst` (east sideline)
  - `TribunaVip` (elevated upper tier above Tribuna Ovest)
  - `Parterre` (central field-level block, subtly raised over the pitch when open or flat dark gray when closed)

- [ ] **Step 2: Implement `Stadium3DControl.xaml` and `Stadium3DControl.xaml.cs`**

Expose DependencyProperty `Sectors` (`IEnumerable<SectorViewModel>`) and `SelectedSectorId` (`SectorId?`) plus event/command `SectorClicked` (or bind directly to `MainViewModel.SelectSector`).
- Renders a `Viewport3D` with `PerspectiveCamera` orbiting around `(0, 0, 0)` driven by an azimuth slider + right-mouse drag, plus `AmbientLight` and two `DirectionalLight`s so 3D depth is super readable.
- Maps each `GeometryModel3D` to its `SectorId` in a dictionary.
- Updates `DiffuseMaterial` color dynamically whenever sector state changes:
  - `HighAvailability` (`> 50%`): Emerald Green
  - `MediumAvailability` (`15%–50%`): Amber
  - `LowOrSoldOut` (`< 15%` or `0`): Coral Red
  - `Closed`: Dark Slate Gray
  - Hovered / Selected: brighter emissive highlight (`MaterialGroup` with subtle `EmissiveMaterial`).
- `MouseMove` calls `VisualTreeHelper.HitTest(StadiumViewport, pos)`: when hitting a sector block, positions and shows a floating dark glass overlay card showing **Sector Name**, **Status**, **Available / Total seats**, and **Dynamic Unit Price (€)**.
- `MouseLeftButtonDown` hit-test selects the clicked sector and notifies the ViewModel.
- Subscribes cleanly to `PropertyChanged` on each `SectorViewModel` and unsubscribes on `Unloaded` (no leaks!).

- [ ] **Step 3: Implement `Views/MainWindow.xaml` and `Views/MainWindow.xaml.cs`**

Clean modern dark theme (using pure WPF `ResourceDictionary` styles, no external UI kits):
- **Top bar:** App title, 3 event switcher buttons (*Partita*, *Concerto*, *Finale*), active `IPricingStrategy` badge, and live KPI pills from `StatsViewModel` (Incasso, Posti venduti, Occupazione %).
- **Center area:** `Stadium3DControl` + compact color legend + camera rotation slider + hint *"Passa il mouse sui blocchi 3D per i dettagli · Clicca per selezionare · Trascina col tasto destro per ruotare"*.
- **Right panel:**
  1. Selected sector details + quantity selector (`1..10`) + 3 Decorator checkboxes (*Assicurazione +12€*, *Fast Track +8€*, *Lounge VIP +35€*) + live decorated description & price preview + **"Aggiungi al carrello"** button.
  2. **Carrello & Checkout** list with per-item remove button, cart total, **"Conferma e Paga"** button, and validation/receipt banner.
- **Bottom panel:** **Registro Attività (Observer live)** displaying `ActivityLogViewModel.Entries`.

- [ ] **Step 4: Write study guide `README.md` in Italian**

Include:
- Recommended reading order for the codebase (from `Domain` → `Strategy` → `Factory` → `Decorator` → `Observer`/`BookingManager` → `App.xaml.cs` Composition Root → `ViewModels` → `Rendering3D`).
- Exact file map showing where each of the 4 patterns lives and why it is used there.
- Quick commands (`dotnet build`, `dotnet test`, `dotnet run --project src/StadiumBooking.Wpf`).

- [ ] **Step 5: Verify full build, all tests, and app launch smoke test**

Run:
1. `dotnet build StadiumBookingWpf.sln` → Expected: 0 errors, 0 warnings.
2. `dotnet test StadiumBookingWpf.sln --verbosity normal` → Expected: 100% PASS.
3. Smoke-launch `StadiumBooking.Wpf.exe` briefly in background to verify no XAML parse exception or startup crash (verify process starts cleanly and stays alive for 3 seconds, then stop it cleanly).

- [ ] **Step 6: Commit**

```powershell
git add src/StadiumBooking.Wpf README.md
git commit -m "feat: add native 3D modular stadium control, MainWindow UI, and study guide"
```
