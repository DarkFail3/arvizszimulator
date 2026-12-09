using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using ArvizSzimulator.Core; // A saját DLL névtere

namespace ArvizSzimulator.App
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("=== ÁRVÍZVÉDELMI ÉS FOLYÓVÍZSZINT-FIGYELŐ SZIMULÁTOR ===\n");

            // 1. Adatbázis inicializálása
            var db = new AdatbazisKezelo("arviz_adatok.db");

            // 2. Szenzorállomások létrehozása a DLL-ből
            var allomasok = new List<SzenzorAllomas>
            {
                new SzenzorAllomas("Budapest - Vigadó", "Duna", 580, 620, 700, 800),
                new SzenzorAllomas("Győr - Rába torkolat", "Duna", 450, 500, 580, 650),
                new SzenzorAllomas("Szeged - Belváros", "Tisza", 610, 650, 750, 850),
                new SzenzorAllomas("Szolnok - Tisza-híd", "Tisza", 590, 650, 750, 850)
            };

            // 3. ESEMÉNYRE FELIRATKOZÁS: Minden állomás riasztási eseményét bekötjük
            foreach (var allomas in allomasok)
            {
                allomas.RiasztasTortent += RiasztasKezelo;
            }

            // 4. SZIMULÁCIÓ FUTTATÁSA (5 mérési ciklus minden állomáson = 20 mérés)
            Console.WriteLine("Szimuláció indítása (5 ciklus)...\n");
            int ciklusokSzama = 5;

            for (int i = 1; i <= ciklusokSzama; i++)
            {
                Console.WriteLine($"--- {i}. mérési ciklus ---");
                foreach (var allomas in allomasok)
                {
                    // Mérés elvégzése a DLL segítségével
                    MeresiAdat ujMeres = allomas.MeresVegzese();

                    // Eredmény kiírása a konzolra
                    Console.WriteLine($"[{ujMeres.Idopont:HH:mm:ss}] {ujMeres.AllomasNev} ({ujMeres.FolyoNev}): " +
                                      $"{ujMeres.VizallasCm} cm | {ujMeres.AramlasiSebessegMs} m/s | {ujMeres.VizhomersekletC} °C");

                    // Azonnali mentés az SQLite adatbázisba
                    db.MeresMentese(ujMeres);
                }

                Thread.Sleep(500);
                Console.WriteLine();
            }

            // 5. Összes adat visszaolvasása az adatbázisból
            List<MeresiAdat> osszesAdat = db.OsszesMeresLekerdezese();

            // 6. Exportálás JSON fájlba
            string jsonFajl = "arviz_meresek.json";
            JsonKezelo.MentesJsonFajlba(osszesAdat, jsonFajl);
            Console.WriteLine($"Összesen {osszesAdat.Count} mérési rekord mentve az adatbázisba és a '{jsonFajl}' fájlba.\n");

            // 7. LINQ LEKÉRDEZÉSEK FUTTATÁSA (4 db)
            Console.WriteLine("=== LINQ ELEMZÉSEK AZ ÖSSZEGYŰJTÖTT ADATOKON ===\n");

            // 1. LINQ: Folyónkénti átlagos és maximális vízállás (GroupBy + Select)
            Console.WriteLine("1. Folyónkénti statisztika (Átlag és Maximum vízállás):");
            var folyoStatisztika = osszesAdat
                .GroupBy(m => m.FolyoNev)
                .Select(csoport => new
                {
                    Folyo = csoport.Key,
                    AtlagVizallas = Math.Round(csoport.Average(x => x.VizallasCm), 1),
                    MaxVizallas = csoport.Max(x => x.VizallasCm),
                    MeresekSzama = csoport.Count()
                });

            foreach (var item in folyoStatisztika)
            {
                Console.WriteLine($"   - {item.Folyo}: Átlag = {item.AtlagVizallas} cm, Max = {item.MaxVizallas} cm ({item.MeresekSzama} mérés)");
            }

            // 2. LINQ: Kritikus (legalább II. fokú) riasztások csökkenő sorrendben (Where + OrderByDescending)
            Console.WriteLine("\n2. Magas kockázatú (II. vagy III. fokú) mérések (Top 5):");
            var kritikusMeresek = osszesAdat
                .Where(m => m.KeszultsegiFokozat >= 2)
                .OrderByDescending(m => m.VizallasCm)
                .Take(5)
                .ToList();

            if (kritikusMeresek.Any())
            {
                foreach (var m in kritikusMeresek)
                {
                    Console.WriteLine($"   - [{m.Idopont:HH:mm:ss}] {m.AllomasNev}: {m.VizallasCm} cm ({m.KeszultsegiFokozat}. fokú készültség)");
                }
            }
            else
            {
                Console.WriteLine("   - Nem történt II. vagy III. fokú riasztás.");
            }

            // 3. LINQ: A leggyorsabb áramlási sebességű mérés megkeresése (OrderByDescending + FirstOrDefault)
            Console.WriteLine("\n3. Legnagyobb mért áramlási sebesség:");
            var leggyorsabb = osszesAdat
                .OrderByDescending(m => m.AramlasiSebessegMs)
                .FirstOrDefault();

            if (leggyorsabb != null)
            {
                Console.WriteLine($"   - {leggyorsabb.AllomasNev} ({leggyorsabb.FolyoNev}): {leggyorsabb.AramlasiSebessegMs} m/s ({leggyorsabb.VizallasCm} cm vízállásnál)");
            }

            // 4. LINQ: Állomásonként hány riasztás történt összesen (Where + GroupBy)
            Console.WriteLine("\n4. Riasztások száma állomásonként (legalább I. fok):");
            var riasztasokAllomasonkent = osszesAdat
                .Where(m => m.KeszultsegiFokozat > 0)
                .GroupBy(m => m.AllomasNev)
                .Select(g => new { Allomas = g.Key, Darab = g.Count() });

            foreach (var r in riasztasokAllomasonkent)
            {
                Console.WriteLine($"   - {r.Allomas}: {r.Darab} db riasztás");
            }

            Console.WriteLine("\nA kilépéshez nyomj meg egy gombot...");
            Console.ReadKey();
        }

        /// ESEMÉNYKEZELŐ METÓDUS: Ez fut le automatikusan, amikor bármelyik állomás riasztást küld.
        private static void RiasztasKezelo(MeresiAdat adat, string riasztasiUzenet)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"   [!!! RIASZTÁS !!!] {riasztasiUzenet}");
            Console.ResetColor();
        }
    }
}