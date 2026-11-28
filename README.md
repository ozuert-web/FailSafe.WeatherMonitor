FailSafe WeatherMonitor

En C#-konsolapplikation för import, lagring och visning av väderdata. Projektet använder Entity Framework Core, SQL Server LocalDB och Spectre.Console.

Utvecklad av Talha. Inlämningen är inriktad på kraven för Godkänt och körs mot en lokal databas.

Funktioner

- Import av historiska vädermätningar från fil.
- Validering med `TryParse`, obligatoriska fält och rimlighetskontroller.
- Loggning av förkastade originalrader till `bad_data.log`.
- Hämtning av aktuellt väder för Göteborg från Open-Meteo.
- Dubblettkontroll för kombinationen `StationName` och `Timestamp`.
- Ett unikt databasindex som ytterligare skyddar mot dubbletter.
- Stationsval, tidsorterade mätningar och temperaturstatistik.
- Interaktiv meny med piltangenter och Enter.
- Asynkrona fil-, HTTP- och databasanrop.

Förutsättningar

- Windows.
- .NET 10 SDK.
- Visual Studio med stöd för .NET 10.
- SQL Server Express LocalDB med instansen `(localdb)\MSSQLLocalDB`.
- Internetanslutning för återställning av NuGet-paket och API-hämtning.

Installation och databas

1. Klona eller ladda ner repositoryt. Packa upp det om det hämtas som ZIP.
2. Öppna `FailSafe.WeatherMonitor.slnx` i Visual Studio.
3. Återställ NuGet-paketen och bygg lösningen.
4. Kontrollera projektets `appsettings.json`. Den lokala anslutningen ska vara:

```json
{
  "ConnectionStrings": {
    "WeatherDatabase": "Server=(localdb)\\MSSQLLocalDB;Database=FailSafeWeatherMonitor;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

5. Öppna **Tools → NuGet Package Manager → Package Manager Console**.
6. Välj `FailSafe.WeatherMonitor` som **Default project** och kör:

```powershell
Update-Database
```

Det skapar databasen och applicerar de migrations som redan ingår i projektet. Ingen ny initial migration behöver skapas.

7. Starta programmet med **Ctrl + F5**.

Användning

Navigera med upp-/nedpil och bekräfta med Enter.

importera historisk data från fil

Programmet läser:

```text
ImportedFiles/weather_data.csv
```

Filen innehåller 200 datarader utöver rubrikraden. Trots filändelsen `.csv` är kolumnerna separerade med tabbar.

Kolumnerna är:

```text
StationName    Timestamp    Temperature    Humidity
```

Filen ska kopieras till utdatakatalogen vid bygge. Detta ställs in med **Copy to Output Directory → Copy always** i filens egenskaper.

Importen visar totalt lästa rader, importerade mätningar, överhoppade dubbletter och förkastade rader. Summan av importerade, dubbletter och förkastade ska motsvara totalt lästa rader.

Validering och fellogg

Valideringen kräver:

- Exakt fyra fält.
- Stationsnamn som inte är tomt och är högst 100 tecken.
- Datum och tid i formatet `yyyy-MM-dd HH:mm:ss`.
- Temperatur mellan −100 och +60 °C.
- Luftfuktighet mellan 0 och 100 procent.

Temperaturintervallet är projektets valda rimlighetsgräns.

G-versionen kräver punkt som decimalseparator. Rader med decimalkomma förkastas i stället för att korrigeras.

Vid kontroll av den medföljande filen lästes 200 datarader och 14 förkastades. De 14 förkastade originalraderna skrivs till `bad_data.log` i programmets körmapp, normalt:

```text
bin/Debug/net10.0/bad_data.log
```

Loggfilen skrivs över vid varje genomförd validering. Dubbletter räknas separat och loggas inte som valideringsfel. Vid återimport av samma fil till en databas som redan innehåller dess godkända mätningar verifierades 0 importerade, 186 dubbletter och 14 förkastade.

Hämta väderdata från API

Programmet hämtar aktuell temperatur och relativ luftfuktighet för Göteborg från Open-Meteo:

```text
https://api.open-meteo.com/v1/forecast?latitude=57.6832&longitude=11.9511&current=temperature_2m,relative_humidity_2m&timezone=GMT
```

Datakällan sparas som `API`. API:ets tidstämpel används och visas i UTC. Nätverksfel, timeout och ogiltiga svar hanteras med felmeddelanden.

Visa väderstatistik

Välj en lagrad mätstation för att visa:

- Mätningar sorterade efter tidstämpel.
- Temperatur, luftfuktighet och datakälla.
- Antal mätningar.
- Lägsta, högsta och genomsnittliga temperatur.

API-tider visas i UTC. Filens tider visas som de står i underlaget, eftersom filen inte anger tidszon.

Projektstruktur

| Mapp eller fil | Ansvar |
|---|---|
| `Models` | Databasmodell och modeller för API-svar |
| `Data` | DbContext, databasregler och migrationsfabrik |
| `Services` | Filinläsning, validering, API och databasåtkomst |
| `UI` | Meny, tabeller och användarmeddelanden |
| `Migrations` | Versionshantering av databasschemat |
| `ImportedFiles` | Medföljande datafil |
| `Program.cs` | Konfiguration och uppstart |
| `appsettings.json` | Lokal databasanslutning |

Konfiguration och avgränsning

Lokal `appsettings.json` ingår enligt kursens instruktion. Den använder Windows-autentisering och innehåller inget databaslösenord.

Molndriftsättning är inte färdigställd och ingår inte som genomfört VG-krav. Försök med Azure SQL:s gratiserbjudande blockerades av regionåtkomst och felet `ProvisioningDisabled`. Den dokumenterade körvägen för denna inlämning är LocalDB.