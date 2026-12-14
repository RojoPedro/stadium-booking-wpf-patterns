# 🏟️ Stadium Booking — Design Patterns Studio (WPF + C# .NET 10)

[![CI](https://github.com/RojoPedro/stadium-booking-wpf-patterns/actions/workflows/ci.yml/badge.svg)](https://github.com/RojoPedro/stadium-booking-wpf-patterns/actions/workflows/ci.yml)

Applicazione desktop in **C# e WPF puro (.NET 10)** pensata come **progetto di studio reale** sui Design Pattern della *Gang of Four*, senza librerie "magiche" o astrazioni nascoste: ogni meccanismo (`INotifyPropertyChanged`, `ICommand`, `event Action`, `Composition Root`, `Viewport3D`) è scritto esplicitamente per essere letto, debuggato e compreso riga per riga.

---

## ✨ Cosa fa l'applicazione

* **3 eventi configurati con regole diverse:** *Partita di Campionato*, *Concerto Live* e *Finale / Derby*.
* **Modello 3D modulare dello stadio (nativo WPF `Viewport3D`):** 6 blocchi cliccabili (*Curva Nord, Curva Sud, Tribuna Ovest, Tribuna Est, Tribuna VIP, Parterre/Campo*), colorati dinamicamente in base alla disponibilità, con **overlay flottante su hover** (nome settore, stato, posti residui, prezzo dinamico) e rotazione camera (slider + tasto destro).
* **Carrello multi-riga & Checkout:** validazione aggregata **anti-overbooking**, ricevuta riepilogativa, aggiornamento live di colori 3D, incassi, occupazione e registro attività.
* **Suite di 19 Unit Test (xUnit):** testa tutti i 4 pattern, il checkout e la disiscrizione anti-memory-leak (`Dispose`) senza dipendere dalla UI.

---

## 🧩 Architettura e Design Pattern inclusi

La solution è divisa in **3 progetti** per separare fisicamente dominio/pattern dalla UI WPF:

```mermaid
flowchart LR
    App["App.xaml.cs (Composition Root)"] --> Factory["EventCreatorFactory + StadiumEventCreator (Factory Method)"]
    App --> Manager["BookingManager (Service + Observer Subject)"]
    Factory --> Event["StadiumEvent"]
    Event --> Strategy["IPricingStrategy (Strategy)"]
    Panel["BookingPanelViewModel"] --> Decorator["ITicketOrder (Decorator Stack)"]
    Panel --> Manager
    Manager -- "event Action (Observer)" --> Stats["StatsViewModel (IDisposable)"]
    Manager -- "event Action (Observer)" --> Log["ActivityLogViewModel (IDisposable)"]
    Manager -- "event Action (Observer)" --> Cart["CartViewModel (IDisposable)"]
    Manager -- "event Action (Observer)" --> Main["MainViewModel → Stadium3DControl"]
```

| Pattern | Categoria | Dove si trova | Ruolo nel progetto |
| :--- | :--- | :--- | :--- |
| **Strategy** | Comportamentale | [`src/StadiumBooking.Core/Patterns/Strategy/`](src/StadiumBooking.Core/Patterns/Strategy/) | Calcola prezzi diversi per *Partita*, *Concerto* (+10% < 30% posti) e *Derby/Finale* (1.5× + surge +20% < 20% posti) senza `switch` in `StadiumEvent`. |
| **Factory Method** (+ Simple Factory) | Creazionale | [`src/StadiumBooking.Core/Patterns/Factory/`](src/StadiumBooking.Core/Patterns/Factory/) | `StadiumEventCreator` delega alle sottoclassi la configurazione coerente di settori aperti/capienze (es. *Parterre* aperto solo al Concerto) e `IPricingStrategy`. `EventCreatorFactory` mappa `EventType` → Creator. |
| **Decorator** | Strutturale | [`src/StadiumBooking.Core/Patterns/Decorator/`](src/StadiumBooking.Core/Patterns/Decorator/) | Impila dinamicamente extra opzionali su `BaseTicketOrder` (*Assicurazione +12€*, *Fast Track +8€*, *Lounge VIP +35€*) aggiornando prezzo e descrizione a runtime. |
| **Observer** | Comportamentale | [`src/StadiumBooking.Core/Services/BookingManager.cs`](src/StadiumBooking.Core/Services/BookingManager.cs) | `BookingManager` espone `event Action<...>` nativi C# a cui si iscrivono in modo disaccoppiato Vista 3D, Statistiche, Carrello e Registro Attività, con disiscrizione esplicita `-=` in `Dispose()`. |

---

## 📖 Ordine consigliato per studiare il codice

1. **Dominio puro (zero WPF):** [`src/StadiumBooking.Core/Domain/`](src/StadiumBooking.Core/Domain/) (`SectorState`, `StadiumEvent`, `CartItem`, `Booking`)
2. **Strategy:** [`IPricingStrategy.cs`](src/StadiumBooking.Core/Patterns/Strategy/IPricingStrategy.cs) → le 3 implementazioni concrete
3. **Factory Method + Simple Factory:** [`StadiumEventCreator.cs`](src/StadiumBooking.Core/Patterns/Factory/StadiumEventCreator.cs) → i 3 Creator → [`EventCreatorFactory.cs`](src/StadiumBooking.Core/Patterns/Factory/EventCreatorFactory.cs)
4. **Decorator:** [`ITicketOrder.cs`](src/StadiumBooking.Core/Patterns/Decorator/ITicketOrder.cs) → `BaseTicketOrder` e i 3 Decorator → guarda `BuildCurrentOrder()` in [`BookingPanelViewModel.cs`](src/StadiumBooking.Wpf/ViewModels/BookingPanelViewModel.cs)
5. **Observer + Carrello/Checkout:** [`BookingManager.cs`](src/StadiumBooking.Core/Services/BookingManager.cs) → poi i subscriber con `IDisposable` (`StatsViewModel`, `ActivityLogViewModel`, `CartViewModel`)
6. **Composition Root & MVVM esplicito:** [`App.xaml.cs`](src/StadiumBooking.Wpf/App.xaml.cs), [`ViewModelBase.cs`](src/StadiumBooking.Wpf/Infrastructure/ViewModelBase.cs), [`RelayCommand.cs`](src/StadiumBooking.Wpf/Infrastructure/RelayCommand.cs)
7. **3D nativo WPF isolato nella View:** [`StadiumMeshBuilder.cs`](src/StadiumBooking.Wpf/Rendering3D/StadiumMeshBuilder.cs) e [`Stadium3DControl.xaml.cs`](src/StadiumBooking.Wpf/Rendering3D/Stadium3DControl.xaml.cs)
8. **Unit Test:** [`tests/StadiumBooking.Tests/`](tests/StadiumBooking.Tests/)

In [`docs/`](docs/) trovi anche il [documento di design](docs/design.md) e il [piano di implementazione](docs/implementation-plan.md).

---

## 🚀 Come eseguire il progetto

### Prerequisiti
* **.NET 10 SDK**
* **Windows** per avviare l'interfaccia grafica WPF *(su macOS/Linux puoi comunque leggere il codice e compilare/studiare `StadiumBooking.Core`)*

### Comandi rapidi
```powershell
# 1. Compila tutta la solution
dotnet build StadiumBookingWpf.sln

# 2. Lancia tutti i 19 unit test
dotnet test StadiumBookingWpf.sln

# 3. Avvia l'applicazione desktop WPF (con stadio 3D interattivo)
dotnet run --project src/StadiumBooking.Wpf
```

---

## 📁 Struttura della Solution

```text
StadiumBookingWpf/
├── StadiumBookingWpf.sln
├── README.md
├── docs/
│   ├── design.md
│   └── implementation-plan.md
├── src/
│   ├── StadiumBooking.Core/     # net10.0 — Dominio, 4 Design Pattern, BookingManager (0 NuGet)
│   └── StadiumBooking.Wpf/      # net10.0-windows — MVVM puro, Composition Root, 3D nativo (0 NuGet)
└── tests/
    └── StadiumBooking.Tests/    # xUnit — 19 test su pattern, anti-overbooking e Dispose
```
