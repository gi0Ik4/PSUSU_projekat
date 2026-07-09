# SCADA Aplikacija — Beer Brewing Plant (.NET Framework 4.7.2 / EF6)

Ova verzija tacno prati tvoj originalni skeleton: .NET Framework 4.7.2, Entity Framework 6,
`ContextClass`/`PLC`/`PLCSimulatorManager` singleton pattern, nasledjivanje `Tag` klase
(`AnalogInput`, `AnalogOutput`, `DigitalInput`, `DigitalOutput`), i StartScan/StopScan
obrazac iz komentara u `MainWindow.xaml.cs`.

## Pokretanje

1. Otvoriti `PSUSUproject.sln` u Visual Studio 2022 (ili noviji sa podrskom za .NET Framework 4.7.2).
2. Desni klik na Solution → **Restore NuGet Packages** (EntityFramework 6.4.4, potrebna internet konekcija).
3. Postaviti **ScadaGUI** kao Startup Project (desni klik → Set as Startup Project).
4. F5. Baza se pravi automatski preko LocalDB konvencije EF6-a (`(localdb)\mssqllocaldb`),
   `system.log` u output folderu. Demo tagovi/alarmi za pivaru se seed-uju pri prvom pokretanju
   (App.xaml.cs, OnStartup).

Ako racunar nema LocalDB instaliran (retko na standardnoj VS instalaciji), potrebno je dodati
eksplicitan connection string u App.config.

## Struktura po projektima

### PLCSimulator
- `PLCSimulatorManager.cs` — dopunjen tvoj TODO placeholder (bilo je samo ADDR001/005/009/010).
  Sada ima svih 16 adresa: **ADDR001-004** (AI), **ADDR005-008** (AO), **ADDR009,011-013** (DI),
  **ADDR010,014-016** (DO), tacno po komentaru na vrhu klase.

### DataConcentrator
- `Model/Tag.cs` — tvoja bazna klasa, dodao sam samo `IOAddress` (zajednicko za sva 4 tipa).
- `Model/AnalogInput.cs`, `AnalogOutput.cs`, `DigitalInput.cs`, `DigitalOutput.cs` — nasledjuju
  `Tag`, tacno kako je naznaceno u komentaru originalnog fajla.
- `Model/Alarm.cs`, `ActivatedAlarm.cs`, `AlarmEnums.cs` — otkomentarisao sam i implementirao
  DbSet-ove iz `ContextClass.cs` (`Alarms`, `ActivatedAlarms`).
- `ContextClass.cs` — dodao `DbSet<Alarm>`, `DbSet<ActivatedAlarm>`, TPH registraciju izvedenih
  tipova, i pomocne `AnalogInputs`/`AnalogOutputs`/`DigitalInputs`/`DigitalOutputs` poglede.
- `PLC.cs` — nepromenjen (tvoj singleton wrapper).
- `Logging/Logger.cs` — upisuje svaku akciju u `system.log` sa vremenskim trenutkom.
- `Validation/TagValidator.cs` — obavezna polja, jedinstvenost imena, Low<High.
- `ValueHistory.cs` — in-memory istorija ocitavanja AI tagova (za Report).

**AnalogInput.StartScan()/StopScan()** pokrece/zaustavlja nit koja cita PLC preko `PLC.Instance`,
primenjuje Deadband, i poziva `EvaluateAlarms()` koja koristi Hysteresis da spreci treperenje
alarma. Kada se alarm aktivira: upisuje `ActivatedAlarm` u bazu i puca `AlarmActivated` event —
tacno onako kako je zamisljeno komentarom u tvom `MainWindow.xaml.cs`.

### ScadaGUI
- `MainWindow.xaml/.cs` — implementira komentarisani obrazac iz skeletona: u konstruktoru se
  cita `ContextClass.Instance.AnalogInputs`/`DigitalInputs`, kaci `AlarmActivated` handler,
  poziva `StartScan()`. `Window_Closing` zaustavlja skeniranje, gasi PLC simulator
  (`PLC.Instance.Abort()`), cuva i disposuje `ContextClass.Instance` — tacno kao u komentarima.
  Originalno "Add tag" dugme je zadrzano na istoj poziciji.
- `AddWindow.xaml/.cs` — dodavanje AI/AO/DI/DO taga ili alarma (combo box menja vidljiva polja).
- `AlarmDetailsWindow.xaml/.cs` — lista alarma za AI tag, Add/Remove/Acknowledge.
- `ValueEntryWindow.xaml/.cs` — upis vrednosti u AO/DO ("Write" dugme).
- `ReportGenerator.cs` — .txt izvestaj sa AI vrednostima u opsegu (High+Low)/2 ± 5.
- `Localization/`, `Settings/AppSettings.cs` — **moj deo (lokalizacija)**: promena jezika SR/EN
  u realnom vremenu (`LocExtension`, `{loc:Loc Key=...}`), vremenska zona i format datuma za sve
  prikazane vremenske oznake, tooltip na oba jezika.

## Vazne napomene / pretpostavke

- **PLC adrese su fiksne** (ADDR001-016), po tvom `PLCSimulatorManager`-u. Pri dodavanju novog
  taga preko "Add tag" prozora, unosi se ADDR* adresa koja odgovara tipu (AI→001-004,
  AO→005-008, DI→009/011-013, DO→010/014-016). Aplikacija ne proverava da li je adresa iz
  ispravnog opsega — to je na korisniku (moglo bi se dodati kao dalje unapredjenje).
- **Scan time** u sekundama.
- **StartScan/StopScan** koriste `volatile bool` flag + `Thread.Sleep` petlju (ne
  `Thread.Abort()`), za razliku od `PLCSimulatorManager.Abort()` koji koristi `Thread.Abort()`
  (zadrzano tvoje resenje tamo je nepromenjeno) — ovo je svesna, blaza razlika radi sigurnijeg
  gasenja niti u AnalogInput/DigitalInput klasama.
- Alarmi se, po specifikaciji, vezuju samo za AnalogInput.
- Report koristi istoriju ocitavanja koja se puni tokom rada aplikacije (`ValueHistory`, u
  memoriji) — treba pustiti aplikaciju da malo "skenira" pre generisanja izvestaja.

## Sta NIJE deo ovog zadatka

- Zvuk + dark/light tema (dodatna funkcionalnost #1) i export/import JSON (#6) — rade ostali
  clanovi tima, kod je strukturiran tako da se lako nadovezuju bez diranja postojece logike.
- Role-based access / login — nije izabrana dodatna funkcionalnost.

## Ako naletis na gresku pri build-u

Posalji mi screenshot poruke greske — najcesci uzrok bi bio nedostajuci NuGet paket (uradi
restore) ili LocalDB koji nije instaliran na masini.
