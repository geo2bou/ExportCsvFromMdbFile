# ExportCsvFromMdbFile

Κονσόλα .NET εργαλείο που διαβάζει τον πίνακα `VISITS_and_SERVICES_OFFERED_TO_PATIENTS` από ένα αρχείο Microsoft Access (`.mdb`) και τον εξάγει σε CSV.

Δουλεύει και στα δύο λειτουργικά, με διαφορετικό μηχανισμό ανάγνωσης του `.mdb` σε κάθε περίπτωση:

- **Windows** → OLE DB / Microsoft Access Database Engine (ACE), μέσω `System.Data.OleDb`.
- **macOS / Linux** → [mdbtools](https://github.com/mdbtools/mdbtools) (εργαλείο ανοιχτού κώδικα), καλείται ως εξωτερική διεργασία (`mdb-export`).

Η επιλογή γίνεται αυτόματα κατά το build, ανάλογα με το OS που τρέχει το build (`ExportCsvFromMdbFile.csproj`).

---

## 1. Προαπαιτούμενα

### Και στα δύο OS

- [.NET SDK 10](https://dotnet.microsoft.com/download) (`dotnet --version` πρέπει να δείχνει `10.x`).

### Windows

- **Microsoft Access Database Engine (ACE) redistributable** — απαιτείται ώστε να υπάρχει ο OLE DB provider `Microsoft.ACE.OLEDB.12.0`.
  Κατέβασέ το από τη Microsoft: [Microsoft Access Database Engine 2016 Redistributable](https://www.microsoft.com/en-us/download/details.aspx?id=54920).
  - Πρόσεξε το **bitness**: αν το .NET build σου είναι x64, χρειάζεσαι την x64 έκδοση του ACE (και το αντίστροφο). Δεν μπορείς να έχεις ταυτόχρονα εγκατεστημένο και x86 Office/Access, γιατί συγκρούονται.
- Αν το `.mdb` έχει database password, αυτό περνάει ήδη μέσα στο connection string (`Jet OLEDB:Database Password=...`).

### macOS (Apple Silicon / Intel)

- **mdbtools**, μέσω Homebrew:
  ```bash
  brew install mdbtools
  ```
  Μετά την εγκατάσταση, επιβεβαίωσε ότι υπάρχει το εργαλείο:
  ```bash
  mdb-export --version
  ```
  Αν δεν βρίσκεται στο PATH, ο κώδικας ψάχνει επιπλέον και στα `/opt/homebrew/bin` και `/usr/local/bin` (τυπικές τοποθεσίες Homebrew), οπότε συνήθως δεν χρειάζεται καμία επιπλέον ρύθμιση.

### Linux

- Ίδια λογική με macOS: εγκατάστησε `mdbtools` από τον package manager της διανομής σου (π.χ. `apt install mdbtools`). Δεν έχει δοκιμαστεί ρητά, αλλά ο κώδικας δεν κάνει καμία διάκριση macOS/Linux — απλά ψάχνει το `mdb-export` στο PATH.

---

## 2. Build & Run

Από τον φάκελο `ExportCsvFromMdbFile/` (εκεί όπου είναι το `.csproj`):

```bash
dotnet build
dotnet run
```

Ή απευθείας:

```bash
dotnet run --project ExportCsvFromMdbFile/ExportCsvFromMdbFile.csproj
```

### Debug με breakpoints στο VS Code

Υπάρχουν ήδη `.vscode/launch.json` και `.vscode/tasks.json` στη ρίζα του repo. Απαιτείται το extension **C# Dev Kit** (ή έστω **C#**) εγκατεστημένο.

1. Άνοιξε το panel **Run and Debug** (⇧⌘D).
2. Διάλεξε **"Debug ExportCsvFromMdbFile"**.
3. Βάλε breakpoints στο `Program.cs` και πάτα ▶️ — κάνει build αυτόματα πριν ξεκινήσει.

---

## 3. Ρύθμιση των paths (πηγή/έξοδος)

Τα paths του `.mdb` αρχείου και του φακέλου εξόδου είναι **hardcoded** μέσα στο `Program.cs`, στη μέθοδο `ConnectToAccessAndExportCSV()`:

```csharp
#if WINDOWS
    string strAccessConnection = @"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=/path/to/Medical.mdb;Jet OLEDB:Database Password=your-password;";
    string directory = @"/path/to/output";
#else
    string mdbPath = "/Users/georgebourazanis/Projects/ExportCsvFromMdbFile/ExportCsvFromMdbFile/bin/Medical.mdb";
    string directory = "/Users/georgebourazanis/Projects/ExportCsvFromMdbFile/ExportCsvFromMdbFile/bin";
#endif
```

Πριν τρέξεις το πρόγραμμα σε νέο μηχάνημα, άλλαξε:

- **Windows**: το `Data Source=` και το `Jet OLEDB:Database Password=` στο connection string, και το `directory`.
- **macOS/Linux**: το `mdbPath` (πλήρες path προς το `.mdb` σου) και το `directory` (φάκελος όπου θα γραφτεί το CSV — πρέπει να υπάρχει ήδη, δεν δημιουργείται αυτόματα).

Το output αρχείο ονομάζεται πάντα `visits.csv` μέσα στον `directory` που όρισες (το όνομα προκύπτει από την παράμετρο `tablename = "visits"` στην κλήση `DoSQLToFile(...)` / `DoSQLToFileMac(...)`).

---

## 4. Τι κάνει ακριβώς

Διαβάζει τον πίνακα **`VISITS_and_SERVICES_OFFERED_TO_PATIENTS`** και παράγει CSV με τις εξής 10 στήλες, με αυτή τη σειρά:

| # | Στήλη εξόδου | Πηγή |
|---|---|---|
| 1 | `treatment_id` | `treatment_id` |
| 2 | `patient_treatment_id` | `patient_treatment_id` |
| 3 | `visit_date` | `date_time_record_registered`, μορφοποιημένο ως `dd/mm/yyyy hh:mm` |
| 4 | *(κενή)* | — |
| 5 | *(κενή)* | — |
| 6 | `parousa_nosos` | `parousa_nosos` |
| 7 | `treatment_description` | `treatment_description` |
| 8 | `diagnosis_description` | `diagnosis_description` |
| 9 | *(κενή)* | — |
| 10 | `prescription_info` | `prescription_medication_1_comments` + `", "` + `prescription_medication_1_daily_dose` |

Τα αποτελέσματα ταξινομούνται κατά `patient_treatment_id` (αύξουσα, αριθμητικά).

**Σημείωση για τη στήλη 10**: αν λείπει το ένα από τα δύο πεδία (comments ή dose), βγαίνει κενό αντί για μισή τιμή — αναπαράγει τη συμπεριφορά του τελεστή `+` στο Access SQL (Null propagation), σε αντίθεση με το `&` που θα έβαζε το ένα μόνο του.

### Μορφή του CSV

- Διαχωριστικό πεδίων: **`;`** (semicolon), όχι κόμμα.
- Encoding: **UTF-8 χωρίς BOM**.
- Δεν γίνεται quoting/escaping στο τελικό CSV αυτή τη στιγμή (οι μέθοδοι `CsvField`/`Quote` υπάρχουν στο [Helpers.cs](ExportCsvFromMdbFile/Helpers.cs) αλλά δεν καλούνται αυτή τη στιγμή στο write path) — αν κάποιο πεδίο περιέχει `;` ή newline, θα «σπάσει» τις στήλες στο CSV. Αν χρειαστεί, μπορούν να ενεργοποιηθούν εύκολα.

---

## 5. Γνωστοί περιορισμοί

- **mdbtools δεν υποστηρίζει `.accdb`** (το νεότερο format Access 2007+), μόνο το παλιό `.mdb` (Jet 3.x/4.x). Αν η βάση σου είναι `.accdb`, το mac path δεν θα δουλέψει.
- **Password-protected βάσεις**: το mdbtools υποστηρίζει το παλιό, αναστρέψιμο "database password" scheme του Jet 4.0 format, **όχι** πραγματική κρυπτογράφηση / user-level security. Αν η βάση σου χρησιμοποιεί κάτι πιο σύγχρονο (π.χ. Access 2007+ encryption), το `mdb-export` πιθανότατα θα αποτύχει.
- Οι ονομασίες στηλών στον πίνακα πρέπει να ταιριάζουν ακριβώς (case-insensitive) με αυτές που αναζητά ο κώδικας (`treatment_id`, `patient_treatment_id`, κ.λπ.) — αν λείπει κάποια, το πρόγραμμα σταματά με σαφές μήνυμα σφάλματος αντί να παράγει ελλιπές CSV.
- Ο πίνακας **`PATIENTS_PERSONAL_DATA`** (υπάρχει σαν σχολιασμένο SQL μέσα στο [Program.cs](ExportCsvFromMdbFile/Program.cs)) δεν εξάγεται αυτή τη στιγμή — μόνο ο πίνακας visits.

---

## 6. Troubleshooting

| Μήνυμα | Αιτία / Λύση |
|---|---|
| `'mdb-export' was not found. Install mdbtools first...` | Δεν είναι εγκατεστημένο το mdbtools. Τρέξε `brew install mdbtools` (macOS). |
| `mdb-export failed (exit code ...)` | Συνήθως λάθος path στο `.mdb`, ή format/encryption που δεν υποστηρίζει το mdbtools. Το μήνυμα περιλαμβάνει και το stderr του εργαλείου. |
| `Column 'X' not found in table '...'` | Ο πίνακας στο δικό σου `.mdb` δεν έχει την αναμενόμενη στήλη — έλεγξε τα ονόματα στηλών με `mdb-schema <file> VISITS_and_SERVICES_OFFERED_TO_PATIENTS`. |
| `Error: Failed to create a database connection...` (Windows) | Λείπει το ACE OLE DB provider, ή mismatch σε bitness (x86/x64). Ξαναδές το βήμα εγκατάστασης ACE παραπάνω. |
| Άδειο CSV / `No data returned` | Ο πίνακας δεν επέστρεψε γραμμές — έλεγξε ότι το path στο `.mdb` είναι σωστό και ότι ο πίνακας έχει δεδομένα. |