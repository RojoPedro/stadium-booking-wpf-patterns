# Design Document — Stadium Booking (WPF + C# .NET 10)

> [!NOTE]
> Documento revisionato e pronto per la tua approvazione prima di passare al piano e alla creazione del progetto.

## 1. Intento e Contesto
Costruire un'applicazione desktop **reale ma accessibile** in **C# e WPF (.NET 10)** pensata principalmente come **progetto di studio da leggere e ispezionare a fondo** (non per essere scritta a mano dall'utente durante questa sessione).

L'obiettivo è toccare con mano come i 4 design pattern realmente utili al dominio (**Strategy, Factory Method, Decorator, Observer**) convivano in modo naturale con una struttura **MVVM pulita**, una **Composition Root esplicita** e un **modello 3D modulare interattivo dello stadio**, senza nascondere i meccanismi dietro librerie "magiche".

## 2. Obiettivi, Non-Obiettivi e Anti-Obiettivi

### Obiettivi (Goals)
* **Massima leggibilità didattica:** cartelle e nomi parlanti, flussi tracciabili facilmente col debugger di Visual Studio, nessuna scatola nera.
* **Solo pattern davvero utili:**
  1. **Strategy** per il calcolo dinamico dei prezzi per tipo di evento.
  2. **Factory Method (+ Simple Factory)** per costruire i diversi eventi con configurazione settori e pricing coerenti.
  3. **Decorator** per comporre a runtime gli extra opzionali del biglietto (prezzo + descrizione dettagliata).
  4. **Observer** (`event Action<...>`) nel servizio applicativo per aggiornare in modo disaccoppiato la vista 3D, le statistiche live e il registro attività, con regolare disiscrizione (`-=`) su `Dispose`.
* **Flusso completo di prenotazione:** selezione evento → esplorazione stadio 3D (hover overlay + click blocco) → configurazione quantità ed extra → **Carrello multi-riga** → **Checkout con validazione anti-overbooking** e ricevuta riepilogativa.
* **Modello 3D modulare nativo WPF (`Viewport3D`):** blocchi geometrici concettuali ben riconoscibili per ogni settore, colorati dinamicamente in base all'occupazione, con hover overlay e selezione al click, completamente isolati nello strato grafico.
* **Unit test inclusi:** una suite mirata per verificare tutti e 4 i pattern e la logica Carrello/Checkout senza dipendere dalla UI WPF.

### Non-Obiettivi (Non-Goals)
* Persistenza su database SQL / file esterni (stato in memoria con eventi realistici pre-inizializzati all'avvio).
* Gestione pagamenti reali, autenticazione utenti o selezione del singolo seggiolino numerato (la granularità è a livello di **blocco/settore**, con conteggio posti disponibili).
* Modello 3D fotorealistico con texture o importazione file `.obj`/`.fbx` (è sufficiente una geometria modulare pulita e chiara).

### Anti-Obiettivi (Anti-Goals)
* **Nessun Adapter forzato** (esplicitamente escluso dall'utente perché non esiste alcuna libreria legacy reale da adattare).
* **Nessuna libreria MVVM o DI "magica"** (niente `CommunityToolkit.Mvvm` con source generator `[ObservableProperty]`, niente container DI esterni che nascondono i collegamenti, niente `HelixToolkit`).
* **Nessun over-engineering** in parti banali del codice.

## 3. Vincoli Tecnici
* **Target Runtime:** `.NET 10` (`net10.0` per Core e Tests, `net10.0-windows` per WPF — SDK `10.0.301` già installato sulla macchina).
* **Zero dipendenze NuGet nell'app WPF:** tutto in C# / WPF standard di .NET 10 (`INotifyPropertyChanged`, `ICommand`, `Viewport3D`, `event Action`).
* **Posizione del progetto:** `C:\Users\pedro.rojo\.gemini\antigravity\scratch\StadiumBookingWpf`.
* **Test runner:** xUnit o MSTest standard su `StadiumBooking.Tests` *(scelta tecnica lasciata al builder in base al pacchetto più snello compatibile con `net10.0`)*.

## 4. Architettura della Solution *(proposta del designer)*

La solution è divisa in **3 progetti** per dimostrare fisicamente la separazione tra logica/pattern e UI:

```text
StadiumBookingWpf/
├── StadiumBookingWpf.sln
├── README.md                          # Guida alla lettura: dove trovare ogni pattern e in che ordine studiarli
├── src/
│   ├── StadiumBooking.Core/           # Class Library (net10.0) — ZERO dipendenze WPF!
│   │   ├── Domain/
│   │   │   ├── EventType.cs           # ChampionshipMatch, LiveConcert, DerbyFinal
│   │   │   ├── SectorId.cs            # CurvaNord, CurvaSud, TribunaOvest, TribunaEst, TribunaVip, Parterre
│   │   │   ├── SectorState.cs         # Id, Nome, CapienzaTotale, PostiVenduti, IsAperto, PostiDisponibili
│   │   │   ├── StadiumEvent.cs        # Id, Titolo, Tipo, Data, IPricingStrategy, IReadOnlyList<SectorState>
│   │   │   ├── CartItem.cs            # Id, SectorId, SectorName, Quantity, ITicketOrder Order
│   │   │   └── Booking.cs             # BookingId, Timestamp, EventTitle, Items, TotalAmount, Summary
│   │   ├── Patterns/
│   │   │   ├── Strategy/
│   │   │   │   ├── IPricingStrategy.cs
│   │   │   │   ├── ChampionshipMatchPricingStrategy.cs
│   │   │   │   ├── LiveConcertPricingStrategy.cs
│   │   │   │   └── DerbyFinalPricingStrategy.cs
│   │   │   ├── Factory/
│   │   │   │   ├── StadiumEventCreator.cs        # Abstract Creator (Factory Method)
│   │   │   │   ├── ChampionshipMatchCreator.cs
│   │   │   │   ├── LiveConcertCreator.cs
│   │   │   │   ├── DerbyFinalCreator.cs
│   │   │   │   └── EventCreatorFactory.cs        # Simple Factory per scegliere il Creator da EventType
│   │   │   └── Decorator/
│   │   │       ├── ITicketOrder.cs               # GetUnitPrice(), GetTotalPrice(), GetDescription()
│   │   │       ├── BaseTicketOrder.cs
│   │   │       ├── CancellationInsuranceDecorator.cs
│   │   │       ├── FastTrackDecorator.cs
│   │   │       └── VipLoungeDecorator.cs
│   │   └── Services/
│   │       ├── BookingResult.cs       # Esito tipizzato (Success, ErrorMessage, Booking?)
│   │       └── BookingManager.cs      # Servizio applicativo + Subject (Observer) + Carrello/Checkout
│   │
│   └── StadiumBooking.Wpf/            # WPF Application (net10.0-windows) — ZERO NuGet!
│       ├── App.xaml / App.xaml.cs     # Composition Root esplicita + gestione Dispose alla chiusura
│       ├── Infrastructure/
│       │   ├── ViewModelBase.cs       # Implementazione manuale chiara di INotifyPropertyChanged
│       │   └── RelayCommand.cs        # Implementazione manuale chiara di ICommand
│       ├── ViewModels/
│       │   ├── MainViewModel.cs
│       │   ├── SectorViewModel.cs
│       │   ├── BookingPanelViewModel.cs
│       │   ├── CartViewModel.cs
│       │   ├── StatsViewModel.cs      # Observer iscritto a BookingManager (implementa IDisposable)
│       │   └── ActivityLogViewModel.cs# Observer iscritto a BookingManager (implementa IDisposable)
│       ├── Rendering3D/
│       │   ├── Stadium3DControl.xaml / .cs  # Viewport3D modulare + HitTest hover/click + overlay dati
│       │   └── StadiumMeshBuilder.cs        # Costruisce i 6 blocchi 3D + campo da gioco in modo pulito
│       └── Views/
│           └── MainWindow.xaml / .cs
│
└── tests/
    └── StadiumBooking.Tests/          # Unit tests (net10.0) sui 4 pattern + Carrello/Checkout
```

## 5. Dettaglio dei 4 Design Pattern e delle Regole di Dominio

### 5.1 Strategy (`IPricingStrategy`)
Contratto: `decimal CalculateUnitPrice(SectorState sector)` e `string StrategyName { get; }`.
* **`ChampionshipMatchPricingStrategy`** (*Partita di Campionato*):
  * Tariffe base da stadio: Curva Nord/Sud `25 €`, Tribuna Est `45 €`, Tribuna Ovest `60 €`, Tribuna VIP `120 €`. (Parterre chiuso per questo evento.)
* **`LiveConcertPricingStrategy`** (*Concerto Live*):
  * Il Parterre/Campo è aperto e costa `85 €`; Tribuna VIP `140 €`, Tribuna Ovest/Est `70 €`, Curve `40 €` (più un piccolo sovrapprezzo del `+10%` se la capienza residua scende sotto il 30%).
* **`DerbyFinalPricingStrategy`** (*Finale / Derby*):
  * Tariffe maggiorate (`× 1.5` rispetto al campionato) + **dynamic surge pricing** (`+20%`) sul singolo settore quando i posti residui scendono sotto il 20% della capienza.

### 5.2 Factory Method (`StadiumEventCreator`) + Simple Factory (`EventCreatorFactory`)
* `StadiumEventCreator` (`abstract class`):
  * Factory Methods astratti: `protected abstract IPricingStrategy CreatePricingStrategy();` e `protected abstract List<SectorState> CreateSectors();` e `protected abstract string DefaultTitle { get; }`.
  * Metodo template concreto: `public StadiumEvent CreateEvent(DateTime date)` che assembla l'istanza `StadiumEvent` valida e pronta all'uso.
* **Concrete Creators:**
  * `ChampionshipMatchCreator`: Parterre `IsAperto = false` (`0` posti), 5 settori aperti con capienze realistiche (es. Curve 200, Tribune 120, VIP 40).
  * `LiveConcertCreator`: tutti e 6 i settori aperti, incluso Parterre (es. 300 posti), Curve con capienza ridotta (palco lato Curva Sud).
  * `DerbyFinalCreator`: Parterre chiuso, pre-vendita iniziale simulata (alcuni posti già venduti all'avvio così si vedono subito colori misti verde/giallo e si può testare il surge pricing!).
* **`EventCreatorFactory`** (*Simple Factory*): riceve `EventType` e restituisce il `StadiumEventCreator` corrispondente.

### 5.3 Decorator (`ITicketOrder`)
* Contratto `ITicketOrder`:
  * `int Quantity { get; }`
  * `decimal GetUnitPrice()`
  * `decimal GetTotalPrice()`
  * `string GetDescription()`
* **`BaseTicketOrder`**: riceve nome settore, quantità e prezzo unitario calcolato dalla `IPricingStrategy`.
* **Concrete Decorators** (applicabili in qualsiasi combinazione spuntando le checkbox in UI):
  * `CancellationInsuranceDecorator` (`+12 €` per biglietto) — *Assicurazione annullamento*
  * `FastTrackDecorator` (`+8 €` per biglietto) — *Ingresso prioritario Fast Track*
  * `VipLoungeDecorator` (`+35 €` per biglietto) — *Accesso Lounge VIP pre-evento*
* Ogni decorator riceve un `ITicketOrder` nel costruttore, aggiunge il proprio costo e arricchisce `GetDescription()` (es. `"Tribuna Ovest x2 + Assicurazione + Fast Track"`).

### 5.4 Observer (`BookingManager`) + Flusso Carrello/Checkout
* `BookingManager` mantiene:
  * L'elenco degli eventi disponibili (uno per ciascun `EventType`, generati all'avvio via Factory) e l'`ActiveEvent` corrente.
  * Il carrello corrente (`IReadOnlyList<CartItem> CartItems`) legato all'`ActiveEvent`.
  * Lo storico delle prenotazioni confermate per evento (`IReadOnlyList<Booking>`).
* **Eventi C# esposti (Subject):**
  * `public event Action<StadiumEvent>? ActiveEventChanged;`
  * `public event Action? CartChanged;`
  * `public event Action<Booking>? BookingConfirmed;`
* **Regole di business Carrello & Checkout:**
  * **Aggiunta al carrello (`AddToCart`):** verifica che il settore sia aperto, che `quantity > 0`, e che la somma `(già nel carrello per quel settore + quantity)` non superi `sector.PostiDisponibili`.
  * **Rimozione dal carrello (`RemoveFromCart`):** rimuove una singola riga per `CartItem.Id` e notifica `CartChanged`.
  * **Cambio evento (`SelectEvent`):** cambia `ActiveEvent`, svuota il carrello corrente (per evitare ordini misti tra eventi diversi) e notifica `ActiveEventChanged` e `CartChanged`.
  * **Checkout (`Checkout`):** valida nuovamente la disponibilità aggregata per ogni settore presente nel carrello (anti-overbooking), scala i `PostiVenduti` su ciascun `SectorState`, crea un `Booking` immutabile con ricevuta riepilogativa, svuota il carrello, e invoca `BookingConfirmed?.Invoke(booking)` e `CartChanged?.Invoke()`.
* **Subscribers (Observers):**
  * `StatsViewModel` (aggiorna incasso totale, biglietti venduti, occupazione % dell'evento attivo) — implementa `IDisposable` con `-=` su `Dispose()`.
  * `ActivityLogViewModel` (aggiunge righe con timestamp di cambio evento e prenotazioni confermate) — implementa `IDisposable` con `-=` su `Dispose()`.
  * `MainViewModel` / `Stadium3DControl` (ricalcola i prezzi dinamici e aggiorna in tempo reale i colori dei 6 blocchi 3D).

## 6. Interfaccia Grafica e Stadio 3D Modulare *(dettagli visivi lasciati al builder entro questi vincoli)*
* **Layout principale (`MainWindow`):**
  * **Barra superiore:** selettore evento (3 pulsanti/tab o ComboBox per *Partita*, *Concerto*, *Finale*), data/titolo evento, nome della `IPricingStrategy` attiva e barra KPI sintetica (Incasso, Posti venduti, Occupazione %).
  * **Area centrale (protagonista):** `Stadium3DControl` (`Viewport3D` nativo WPF) con i 6 blocchi geometrici modulari disposti a ferro di cavallo/anello attorno al campo centrale, illuminazione direzionale + ambientale pulita, e controllo leggero di rotazione camera (slider o drag destro del mouse) per ispezionare lo stadio.
    * **Hover:** `VisualTreeHelper.HitTest` sul `Viewport3D` evidenzia il blocco sotto il cursore e mostra un **overlay flottante** (card semitrasparente vicino al cursore o in angolo) con: Nome settore, Stato (*Aperto / Quasi esaurito / Esaurito / Chiuso*), Posti disponibili / totali, e Prezzo unitario calcolato dalla Strategy.
    * **Click:** seleziona il blocco e lo carica nel pannello prenotazione a destra.
    * **Legenda colori:** Verde (`> 50%` liberi), Giallo/Ambra (`15%–50%` liberi), Rosso (`< 15%` o Esaurito), Grigio scuro (`Chiuso` per l'evento).
  * **Colonna destra:**
    1. **Pannello Prenotazione settore selezionato:** riepilogo settore, quantità (1–10), 3 checkbox per i **Decorator** con anteprima prezzo unitario/totale e descrizione live, pulsante **"Aggiungi al carrello"**.
    2. **Pannello Carrello & Checkout:** lista righe aggiunte con pulsante rimuovi, totale carrello, pulsante **"Conferma e Paga"**, messaggio di conferma/ricevuta o errore validazione.
  * **Barra/pannello inferiore:** **Registro Attività live** (Observer) che mostra gli eventi ricevuti in tempo reale.

## 7. Suite di Unit Test (`StadiumBooking.Tests`)
Test mirati e leggibili che verificano:
1. **Strategy:** differenze di prezzo tra *Partita*, *Concerto* e *Finale*, incluso lo scatto del surge pricing sotto soglia di disponibilità.
2. **Factory Method + Simple Factory:** `ChampionshipMatchCreator` chiude il Parterre, `LiveConcertCreator` lo apre, `DerbyFinalCreator` imposta prevendita iniziale e strategy corretta.
3. **Decorator:** composizione multipla di `CancellationInsuranceDecorator`, `FastTrackDecorator`, `VipLoungeDecorator` su `BaseTicketOrder` (prezzo unitario, prezzo totale moltiplicato per quantità, descrizione cumulativa).
4. **Observer + Carrello/Checkout:** `BookingConfirmed` invocato con il totale corretto, decremento posti disponibili, blocco anti-overbooking quando si superano i posti residui sommando più righe dello stesso settore, svuotamento carrello al cambio evento, e corretta disiscrizione (`-=`) su `Dispose` dei ViewModel observer (o verifica tramite subscriber di test).

## 8. Decisioni Lasciate al Builder
* Scelta del framework di test (`xUnit` vs `MSTest`) compatibile con `net10.0` (e fallback a runner console/test nativo solo se l'ambiente fosse offline senza cache NuGet).
* Palette colori, spaziatura XAML, coordinate esatte delle mesh 3D e angoli iniziali della camera purché i 6 blocchi siano ben distinguibili, cliccabili e leggibili.
* Eventuali brevi commenti didattici nel codice per segnalare il ruolo di ciascun attore dei pattern senza appesantire la lettura.
