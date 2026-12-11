# Stadium Booking — Progetto di Studio Design Patterns (WPF + C# .NET 10)

Un'applicazione desktop reale in **C# e WPF puro (.NET 10, zero librerie "magiche")** pensata per essere letta, debuggata e studiata a fondo.

## Come avviarlo ed eseguire i test

```powershell
# Compila l'intera solution
dotnet build StadiumBookingWpf.sln

# Esegue tutti gli unit test sui 4 pattern e sui ViewModel Observer
dotnet test StadiumBookingWpf.sln

# Avvia l'app WPF con lo stadio 3D interattivo
dotnet run --project src/StadiumBooking.Wpf
```

---

## Ordine consigliato di lettura (Guida allo studio)

Segui questo percorso per leggere l'architettura dall'interno verso l'esterno:

### 1. Il Dominio (`src/StadiumBooking.Core/Domain/`)
* `SectorId.cs`, `EventType.cs`, `SectorState.cs`, `StadiumEvent.cs`
* Nota che **`StadiumBooking.Core` non ha alcun riferimento a WPF**: compila su `net10.0` puro!

### 2. Pattern #1 — Strategy (`src/StadiumBooking.Core/Patterns/Strategy/`)
* `IPricingStrategy.cs` (interfaccia)
* `ChampionshipMatchPricingStrategy.cs`, `LiveConcertPricingStrategy.cs`, `DerbyFinalPricingStrategy.cs`
* **Cosa osservare:** `StadiumEvent` delega il calcolo del prezzo a `IPricingStrategy` senza nessun `switch` sul tipo di evento. Nel *Derby* e nel *Concerto* scatta anche il surge pricing dinamico quando restano pochi posti.

### 3. Pattern #2 — Factory Method + Simple Factory (`src/StadiumBooking.Core/Patterns/Factory/`)
* `StadiumEventCreator.cs` (Creator astratto con i Factory Method `CreatePricingStrategy()` e `CreateSectors()`)
* `ChampionshipMatchCreator.cs`, `LiveConcertCreator.cs`, `DerbyFinalCreator.cs` (Concrete Creators)
* `EventCreatorFactory.cs` (Simple Factory usata dalla Composition Root / `BookingManager`)
* **Cosa osservare:** ogni creator costruisce un evento coerente (es. il *Concerto* apre il Parterre, la *Partita* lo chiude, il *Derby* parte già in prevendita).

### 4. Pattern #3 — Decorator (`src/StadiumBooking.Core/Patterns/Decorator/`)
* `ITicketOrder.cs` (interfaccia) + `BaseTicketOrder.cs` (cuore della matrioska)
* `CancellationInsuranceDecorator.cs`, `FastTrackDecorator.cs`, `VipLoungeDecorator.cs`
* **Dove vengono impilati:** guarda `BookingPanelViewModel.BuildCurrentOrder()` in `src/StadiumBooking.Wpf/ViewModels/BookingPanelViewModel.cs`. Spuntando le checkbox in UI vedi prezzo e descrizione aggiornarsi in tempo reale.

### 5. Pattern #4 — Observer (`src/StadiumBooking.Core/Services/BookingManager.cs`)
* `BookingManager` è il **servizio applicativo** (Subject) che gestisce Carrello, validazione anti-overbooking, Checkout ed espone gli eventi C# nativi `ActiveEventChanged`, `CartChanged`, `BookingConfirmed`.
* **I Subscriber (Observer):**
  * `StatsViewModel.cs` (KPI incasso/occupazione)
  * `ActivityLogViewModel.cs` (registro attività in basso)
  * `CartViewModel.cs` (carrello) e `MainViewModel.cs` (aggiorna i settori → colori 3D)
* **Anti-memory-leak:** guarda il metodo `Dispose()` su `StatsViewModel`, `ActivityLogViewModel` e `CartViewModel`, dove viene fatto `-=` su ogni evento!

### 6. Composition Root & MVVM Puro (`src/StadiumBooking.Wpf/`)
* `App.xaml.cs`: **Composition Root esplicita** — qui vedi tutti i `new` in 15 righe chiare e `Dispose()` su `OnExit`.
* `Infrastructure/ViewModelBase.cs` e `RelayCommand.cs`: implementazioni manuali di `INotifyPropertyChanged` e `ICommand` senza librerie esterne.
* `Rendering3D/StadiumMeshBuilder.cs` e `Stadium3DControl.xaml.cs`: motore 3D nativo WPF (`Viewport3D`) con `VisualTreeHelper.HitTest` per hover overlay e click, completamente separato dai pattern.

### 7. Unit Test (`tests/StadiumBooking.Tests/`)
* `PricingStrategyTests.cs` — verifica Strategy e protezione divisione per zero.
* `EventFactoryTests.cs` — verifica Factory Method e Simple Factory.
* `TicketDecoratorTests.cs` — verifica composizione multipla di Decorator.
* `BookingManagerTests.cs` — verifica Observer, Carrello, anti-overbooking aggregato e cambio evento.
* `ViewModelObserverTests.cs` — verifica l'aggiornamento live dei ViewModel e la reale disiscrizione (`-=`) su `Dispose()`.
