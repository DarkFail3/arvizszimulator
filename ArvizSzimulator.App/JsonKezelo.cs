using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json; // A Newtonsoft.Json NuGet csomagból
using ArvizSzimulator.Core;

namespace ArvizSzimulator.App
{
    /// A mérési adatok JSON fájlba történő kiírásáért felelős osztály.
    public static class JsonKezelo
    {
        public static void MentesJsonFajlba(List<MeresiAdat> adatok, string fajlNev = "arviz_meresek.json")
        {
            // Objektumlista átalakítása szépen formázott (behúzott) JSON szöveggé
            string jsonSzoveg = JsonConvert.SerializeObject(adatok, Formatting.Indented);

            // Kiírás a lemezre
            File.WriteAllText(fajlNev, jsonSzoveg);
        }
    }
}