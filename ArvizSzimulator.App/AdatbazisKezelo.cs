using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data.SQLite; // A System.Data.SQLite.Core NuGet csomagból
using ArvizSzimulator.Core;

namespace ArvizSzimulator.App
{
    /// A helyi SQLite adatbázis létrehozásáért, írásáért és olvasásáért felelős osztály.
    public class AdatbazisKezelo
    {
        private readonly string _kapcsolatiSzoveg;

        public AdatbazisKezelo(string fajlNev = "arviz_adatok.db")
        {
            _kapcsolatiSzoveg = $"Data Source={fajlNev};Version=3;";
            TablaLetrehozasaHaNemLetezik();
        }

        /// Létrehozza a 'Meresek' táblát, ha még nem létezik.
        private void TablaLetrehozasaHaNemLetezik()
        {
            using (var kapcsolat = new SQLiteConnection(_kapcsolatiSzoveg))
            {
                kapcsolat.Open();

                string sql = @"
                    CREATE TABLE IF NOT EXISTS Meresek (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        AllomasNev TEXT NOT NULL,
                        FolyoNev TEXT NOT NULL,
                        Idopont TEXT NOT NULL,
                        VizallasCm REAL NOT NULL,
                        AramlasiSebessegMs REAL NOT NULL,
                        VizhomersekletC REAL NOT NULL,
                        KeszultsegiFokozat INTEGER NOT NULL
                    );";

                using (var parancs = new SQLiteCommand(sql, kapcsolat))
                {
                    parancs.ExecuteNonQuery();
                }
            }
        }

        /// Elment egyetlen MeresiAdat objektumot az adatbázisba.
        public void MeresMentese(MeresiAdat adat)
        {
            using (var kapcsolat = new SQLiteConnection(_kapcsolatiSzoveg))
            {
                kapcsolat.Open();

                string sql = @"
                    INSERT INTO Meresek (AllomasNev, FolyoNev, Idopont, VizallasCm, AramlasiSebessegMs, VizhomersekletC, KeszultsegiFokozat)
                    VALUES (@allomas, @folyo, @idopont, @vizallas, @sebesseg, @homerseklet, @fokozat);";

                using (var parancs = new SQLiteCommand(sql, kapcsolat))
                {
                    parancs.Parameters.AddWithValue("@allomas", adat.AllomasNev);
                    parancs.Parameters.AddWithValue("@folyo", adat.FolyoNev);
                    parancs.Parameters.AddWithValue("@idopont", adat.Idopont.ToString("O"));
                    parancs.Parameters.AddWithValue("@vizallas", adat.VizallasCm);
                    parancs.Parameters.AddWithValue("@sebesseg", adat.AramlasiSebessegMs);
                    parancs.Parameters.AddWithValue("@homerseklet", adat.VizhomersekletC);
                    parancs.Parameters.AddWithValue("@fokozat", adat.KeszultsegiFokozat);

                    parancs.ExecuteNonQuery();
                }
            }
        }

        /// Kiolvassa az összes mentett mérést az adatbázisból.
        public List<MeresiAdat> OsszesMeresLekerdezese()
        {
            var lista = new List<MeresiAdat>();

            using (var kapcsolat = new SQLiteConnection(_kapcsolatiSzoveg))
            {
                kapcsolat.Open();

                string sql = "SELECT Id, AllomasNev, FolyoNev, Idopont, VizallasCm, AramlasiSebessegMs, VizhomersekletC, KeszultsegiFokozat FROM Meresek;";

                using (var parancs = new SQLiteCommand(sql, kapcsolat))
                using (var olvaso = parancs.ExecuteReader())
                {
                    while (olvaso.Read())
                    {
                        lista.Add(new MeresiAdat
                        {
                            Id = olvaso.GetInt32(0),
                            AllomasNev = olvaso.GetString(1),
                            FolyoNev = olvaso.GetString(2),
                            Idopont = DateTime.Parse(olvaso.GetString(3)),
                            VizallasCm = olvaso.GetDouble(4),
                            AramlasiSebessegMs = olvaso.GetDouble(5),
                            VizhomersekletC = olvaso.GetDouble(6),
                            KeszultsegiFokozat = olvaso.GetInt32(7)
                        });
                    }
                }
            }

            return lista;
        }
    }
}