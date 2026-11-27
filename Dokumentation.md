# Arbetsorder & Struktur

1. Projekstuktur,NuGet-Packet och Github
2. Databasmodell,DbContext,DbContextFactory och Migrations
3. Filimport,Validering och Felloggning
4. Live API-intergration
5. Konsul-UI och Statistik
6. DevSecOps-granskning,Tester och README

Dokumentation – FailSafe WeatherMonitor

1. GitHub – .gitignore och .vs

Problem:
När vi skapade projektet på GitHub saknades en .gitignore-fil. Detta medförde problem med lokala Visual Studio-filer, exempelvis innehållet i .vs-mappen.

Lösning:
Vi tillämpade en .gitignore för att exkludera lokala och automatiskt genererade filer som inte behöver versionshanteras.

Motivering:
Detta ger ett renare repository, minskar risken för konflikter och underlättar samarbetet mellan gruppmedlemmarna.

2. SQL – Automatisk databasinitialisering

Problem:
Applikationen kunde inte köras korrekt om SQL-databasen saknades på en gruppmedlems dator.

Lösning:
Vi implementerade automatisk databasinitialisering med Entity Framework Core genom db.Database.Migrate().

Vid uppstart kontrollerar Entity Framework Core databasen och tillämpar eventuella migrationer som ännu inte har körts. Om databasen saknas skapas den, förutsatt att SQL Server är tillgänglig och användaren har nödvändiga behörigheter.

Motivering:
Detta minskar behovet av manuell databaskonfiguration, underlättar samarbetet och säkerställer att gruppmedlemmarna använder ett aktuellt databasschema.

3. Grafiska väderanimationer i Spectre.Console

Problem:
Vi ville utveckla det grafiska gränssnittet genom att implementera dynamiska väderanimationer på vänster och höger sida av FAILSAFE-rubriken. Animationerna skulle anpassas efter aktuella väderförhållanden, exempelvis regn, snö och värme.

Utmaning:
Under utvecklingen stötte vi på svårigheter med att kombinera kontinuerliga animationer med Spectre.Console, samtidigt som huvudmenyn och övriga grafiska komponenter skulle fungera korrekt. Konsolens begränsade möjligheter till oberoende rendering gjorde implementationen mer komplicerad än förväntat.

Lösning:
Efter flera försök valde vi att inte implementera väderanimationerna i slutversionen. Istället behöll vi en statisk rubrik och fokuserade på dashboardens funktionalitet, temperaturdiagram och presentation av väderdata.

Motivering:
Vi prioriterade stabilitet, användarvänlighet och uppgiftens funktionella krav framför visuella effekter som riskerade att påverka programmets funktionalitet.

Lärdom:
Vi fick en bättre förståelse för Spectre.Console, konsolbaserad rendering och utmaningarna med dynamiska grafiska komponenter. Vi lärde oss även vikten av att prioritera funktionalitet och stabilitet framför kosmetiska förbättringar.
