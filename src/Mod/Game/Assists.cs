using System;
using HarmonyLib;
using UnityEngine;

namespace HKAccess
{
    /// <summary>
    /// Erleichterung "Mehr Schaden an Gegnern" (aus RCGAccess übernommen: Boss-Schaden, dort mit einem Treffer pro Phase).
    /// Haken an HealthManager.TakeDamage: der Schaden eines Treffers wird vervielfacht. Gilt für alle Gegner und Bosse.
    /// </summary>
    public static class Assists
    {
        static readonly int[] factors = { 1, 2, 3, 4 };

        public static void Init()
        {
            try
            {
                Harmony harmony = new Harmony("de.hkaccess.mod.damage");
                System.Reflection.MethodInfo orig = AccessTools.Method(typeof(HealthManager), "TakeDamage", new Type[] { typeof(HitInstance) });
                System.Reflection.MethodInfo pre = typeof(Assists).GetMethod("DamagePrefix", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (orig != null && pre != null) { harmony.Patch(orig, new HarmonyMethod(pre)); Log.Info("Haken an HealthManager.TakeDamage gesetzt (Schaden an Gegnern)."); }
                else Log.Err("HealthManager.TakeDamage nicht gefunden, Erleichterung Schaden nicht verfügbar.");
            }
            catch (Exception e) { Log.Err("Harmony TakeDamage: " + e.Message); }
        }

        public static void DamagePrefix(ref HitInstance __0)
        {
            try
            {
                int v = Settings.EnemyDamage != null ? Settings.EnemyDamage.Value : 0;
                if (v <= 0 || v >= factors.Length) return;
                __0.DamageDealt *= factors[v];
            }
            catch { }
        }
    }
}
