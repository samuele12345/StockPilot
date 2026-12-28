# StockPilot

StockPilot è un’applicazione web per la gestione personale di articoli e inventario. Gli utenti registrati possono creare, visualizzare, cercare, modificare ed eliminare i propri articoli, associando a ciascun elemento una categoria, un’immagine e un numero seriale generato automaticamente.

Il progetto utilizza ASP.NET Core MVC con viste Razor, Entity Framework Core, ASP.NET Core Identity e SQL Server. Il database può essere eseguito in locale tramite SQL Server LocalDB oppure su Azure SQL.

> Questo README descrive il codice presente nel repository. Le attività non ancora implementate sono indicate separatamente nella roadmap.

## Funzionalità attuali

### Gestione degli articoli

- Creazione di articoli con nome, prezzo, categoria e immagine.
- Visualizzazione dell’elenco degli articoli dell’utente autenticato.
- Modifica e cancellazione degli articoli propri.
- Isolamento dei dati tramite `UserId`: un utente non può modificare o cancellare gli articoli di un altro utente.
- Controllo dei duplicati per nome e prezzo dello stesso utente.
- Ricerca asincrona per nome articolo, categoria o numero seriale.
- Interfaccia responsive basata su Bootstrap e JavaScript.
- Conferma della cancellazione tramite finestra modale.

### Numeri seriali e barcode

- Generazione automatica di numeri seriali con formato simile a:

  ```text
  SKP-2026-XXXXXXXXXXXX
  ```

- Verifica dell’unicità del numero seriale nel database.
- Relazione uno-a-uno tra articolo e numero seriale.
- Generazione di barcode Code 128 in formato PNG tramite ZXing.Net e SkiaSharp.

### Account e autenticazione

ASP.NET Core Identity gestisce registrazione, login, logout, recupero password tramite token di reset e associazione degli articoli all’utente autenticato. Il collegamento inviato via e-mail apre il modulo di cambio password; il POST verifica i dati richiesti prima di cercare l’utente e usa `ResetPasswordAsync` per convalidare il token e aggiornare la password.

### Categorie

Gli articoli sono associati a una categoria. Il `DbContext` configura la relazione tra `Category` e `Items` e l’eliminazione a cascata secondo il modello corrente.

## Stack tecnologico

| Componente | Tecnologia |
|---|---|
| Framework | .NET 10 |
| Web framework | ASP.NET Core MVC |
| UI | Viste Razor, HTML, CSS, Bootstrap, JavaScript |
| ORM | Entity Framework Core 10.0.15 |
| Database | SQL Server, Azure SQL o LocalDB |
| Autenticazione | ASP.NET Core Identity |
| Barcode | ZXing.Net Code 128 |
| Immagini | SkiaSharp |
| Schema database | EF Core Migrations |

Il progetto usa il Web SDK:

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
```

Il progetto è MVC con viste Razor. Non è un progetto Blazor e non utilizza Razor Pages come modello principale.

## Prerequisiti

- .NET SDK 10;
- Visual Studio 2026 con il workload ASP.NET e sviluppo web, oppure .NET CLI;
- SQL Server, SQL Server LocalDB o accesso a Azure SQL;
- facoltativamente SQL Server Management Studio o Azure Data Studio.

Verifica del SDK:

```powershell
dotnet --version
```

## Struttura del progetto

```text
StockPilot/
├── MyApp1/
│   ├── Controllers/       # Controller MVC
│   ├── Data/              # DbContext Identity/EF Core
│   ├── Migrations/        # Migration e ModelSnapshot
│   ├── Models/            # Entità del dominio
│   ├── Services/          # Servizi applicativi, incluso barcode
│   ├── ViewModels/        # Modelli per login e account
│   ├── Views/             # Viste Razor MVC
│   ├── wwwroot/           # CSS, JavaScript, immagini e librerie client
│   ├── MyApp1.csproj
│   └── Program.cs
└── README.md
```

## Modello dati

- `UserM` estende `IdentityUser` e contiene una collezione di articoli.
- `Items` rappresenta un articolo con nome, prezzo, immagine, categoria, utente e numero seriale.
- `Category` rappresenta una categoria e può contenere più articoli.
- `SerialNumber` rappresenta il seriale associato a un articolo.
- `MyApp1Context` eredita da `IdentityDbContext<UserM>` e configura relazioni e indici.

Relazioni principali:

```text
UserM 1 ─── N Items
Category 1 ─── N Items
Items 1 ─── 1 SerialNumber
```

`SerialNumber.Name` è configurato come univoco. Anche `SerialNumber.ItemId` è configurato con indice univoco per mantenere la relazione uno-a-uno.

## Avvio in locale

1. Clona il repository:

   ```powershell
   git clone https://github.com/samuele12345/StockPilot.git
   cd StockPilot
   ```

2. Configura una connection string SQL Server valida tramite User Secrets, variabili d’ambiente o un file locale non committato.

3. Ripristina le dipendenze:

   ```powershell
   dotnet restore .\MyApp1\MyApp1.csproj
   ```

4. Applica le migration al database configurato:

   ```powershell
   dotnet ef database update --project .\MyApp1\MyApp1.csproj
   ```

5. Avvia l’applicazione:

   ```powershell
   dotnet run --project .\MyApp1\MyApp1.csproj
   ```

In Visual Studio è possibile impostare `MyApp1` come progetto di avvio e usare IIS Express o il profilo del progetto.

## Configurazione del database

`Program.cs` carica opzionalmente `appsettings.Local.json` e utilizza la chiave:

```text
ConnectionStrings:AzureDBConnectionString
```

Esempio sicuro di configurazione locale:

```json
{
  "ConnectionStrings": {
    "AzureDBConnectionString": "Server=localhost;Database=StockPilot;Trusted_Connection=True;TrustServerCertificate=True"
  }
}
```

Non inserire nel repository password, token o connection string reali. Usare invece:

- User Secrets durante lo sviluppo;
- variabili d’ambiente;
- impostazioni protette di Azure;
- Azure Key Vault o un secret manager.

## Entity Framework Core e migration

Le migration descrivono le trasformazioni dello schema del database:

```powershell
# Package Manager Console
Add-Migration NomeMigration -Project MyApp1
Update-Database -Project MyApp1
Remove-Migration -Project MyApp1
```

Oppure tramite .NET CLI:

```powershell
dotnet ef migrations add NomeMigration --project .\MyApp1\MyApp1.csproj
dotnet ef database update --project .\MyApp1\MyApp1.csproj
dotnet ef migrations list --project .\MyApp1\MyApp1.csproj
```

### `Up()`, `Down()` e rollback

- `Up()` contiene le operazioni per applicare una migration.
- `Down()` contiene le operazioni inverse.
- `Update-Database NomeMigrationPrecedente` esegue i `Down()` delle migration successive in ordine inverso.
- `Remove-Migration` rimuove l’ultima migration dai file locali; non esegue il rollback di un database già aggiornato.

Controlla lo stato reale del database con:

```sql
SELECT *
FROM __EFMigrationsHistory
ORDER BY MigrationId;
```

Una migration già applicata a un ambiente condiviso non dovrebbe essere riscritta. In quel caso è preferibile creare una nuova migration correttiva.

La cronologia del progetto contiene modifiche storiche alla relazione tra `Item` e `SerialNumber`; prima di aggiornare Azure SQL verificare migration applicate, tabelle, colonne, indici e foreign key effettivamente presenti.

Per produrre uno script revisionabile:

```powershell
dotnet ef migrations script --project .\MyApp1\MyApp1.csproj --idempotent
```

Non usare `Update-Database 0` su un database con dati importanti senza backup e conferma esplicita.

## Barcode

`BarcodeService` implementa `IBarcodeService` e genera barcode Code 128 in PNG. Il controller espone l’immagine tramite l’action `GetImage`; il valore codificato è il nome del seriale associato all’articolo.

## Sicurezza

Aspetti presenti:

- gestione utenti con ASP.NET Core Identity;
- password gestite da `UserManager` e `SignInManager`;
- filtraggio degli articoli per utente autenticato;
- anti-forgery token sulle operazioni POST protette, incluso il cambio password;
- token di reset password generato e verificato da ASP.NET Core Identity;
- model binding limitato con `[Bind(...)]` nelle operazioni principali;
- configurazione dei segreti separata dal codice applicativo.

Aspetti da migliorare prima della produzione:

- ruotare immediatamente eventuali credenziali esposte o committate;
- spostare tutte le password in User Secrets, variabili d’ambiente o Azure Key Vault;
- aggiungere autorizzazione esplicita alle action che richiedono login;
- abilitare la conferma e-mail quando il processo utenti sarà pronto;
- aggiungere logging strutturato, audit e gestione centralizzata degli errori.

## Test e qualità

Il repository non documenta ancora una suite automatizzata completa. Eseguire almeno:

```powershell
dotnet build .\MyApp1\MyApp1.csproj
dotnet ef migrations list --project .\MyApp1\MyApp1.csproj
```

Prima di applicare migration ad Azure SQL, generare e revisionare lo script SQL idempotente e confrontarlo con lo schema reale.

## Problemi noti e limitazioni

- La cronologia delle migration è articolata e database locali e Azure possono non essere sincronizzati.
- La relazione `Items`–`SerialNumber` ha avuto più rappresentazioni nella storia delle migration; va verificata prima di modificare uno schema esistente.
- Il caricamento e la validazione delle immagini richiedono ulteriore consolidamento.
- Mancano test automatici documentati per controller, servizio barcode, autorizzazione e migration.
- Alcune impostazioni sono ancora orientate allo sviluppo.

## Roadmap futura

### Priorità alta

- Allineare definitivamente schema locale, Azure SQL, migration e `ModelSnapshot`.
- Verificare la relazione uno-a-uno `Items`–`SerialNumber` in tutti gli ambienti.
- Gestire i segreti in modo sicuro e ruotare quelli eventualmente esposti.
- Applicare autorizzazione esplicita alle action protette.
- Aggiungere test automatici per autenticazione, reset password, CRUD, isolamento per utente e barcode.

### Priorità media

- Aggiungere paginazione, ordinamento e filtri avanzati.
- Migliorare la gestione degli errori nelle pagine Create ed Edit.
- Validare immagini per dimensione, estensione e nome file sicuro.
- Aggiungere logging e diagnostica per SQL/Azure.
- Migliorare accessibilità, localizzazione e stati di caricamento AJAX.
- Aggiungere gestione amministrativa delle categorie.

### Evoluzioni funzionali

- Scansione barcode tramite fotocamera del dispositivo.
- Esportazione e importazione CSV o Excel.
- Storico delle modifiche agli articoli.
- Soglie di disponibilità e notifiche di riordino.
- Dashboard con statistiche su categorie, prezzi e inventario.
- Supporto a più immagini per articolo.
- Ruoli e permessi distinti, ad esempio utente e amministratore.
- Deployment automatizzato su Azure App Service e Azure SQL.
- Pipeline CI/CD con build, test e applicazione controllata delle migration.

## Contributi

1. Crea un branch descrittivo:

   ```powershell
   git checkout -b feature/nome-funzionalita
   ```

2. Mantieni separati codice applicativo, migration e configurazione.
3. Non committare segreti o connection string con password.
4. Esegui build e verifiche EF Core prima della pull request.
5. Descrivi nel commit eventuali modifiche allo schema e la strategia di rollback.

## Licenza

Nel repository non è presente una licenza esplicita. Prima di distribuire il progetto, aggiungere un file `LICENSE` con la licenza scelta.

