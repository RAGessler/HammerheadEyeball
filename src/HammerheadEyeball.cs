using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

[BepInPlugin("local.hammerhead.eyeball", "Hammerhead Eyeball", "1.0.0")]
public class HammerheadEyeballPlugin : BaseUnityPlugin
{
    internal static ManualLogSource Log;

    private void Awake()
    {
        Log = Logger;
        Harmony harmony = new Harmony("local.hammerhead.eyeball");
        harmony.PatchAll(typeof(EncyclopediaPatch));
        harmony.PatchAll(typeof(BayStatsPatch));
        Log.LogInfo("Waiting for the encyclopedia to load");
    }
}

[HarmonyPatch(typeof(Encyclopedia), "AfterLoad", new Type[0])]
internal static class EncyclopediaPatch
{
    private static void Postfix(Encyclopedia __instance)
    {
        try { AddEyeball(__instance); }
        catch (Exception e) { HammerheadEyeballPlugin.Log.LogError(e); }
    }

    private static void AddEyeball(Encyclopedia encyclopedia)
    {
        ManualLogSource log = HammerheadEyeballPlugin.Log;

        AircraftDefinition drone = encyclopedia.aircraft.FirstOrDefault(
            a => a != null && (Has(a.unitName, "Hammerhead") || Has(a.code, "Q-4D")));
        if (drone == null) { log.LogError("Q-4D Hammerhead not found"); return; }

        WeaponManager manager = drone.unitPrefab.GetComponentInChildren<WeaponManager>(true);
        if (manager == null) { log.LogError("Hammerhead has no WeaponManager"); return; }

        SingleRack.Register(encyclopedia);

        List<WeaponMount> eyeballs = encyclopedia.weaponMounts
            .Where(m => m != null && IsWeapon(m, "Eyeball")).ToList();

        int added = 0;
        foreach (HardpointSet set in manager.hardpointSets)
        {
            // The Eyeball is a converted AGM-48, so it goes wherever an AGM-48 does.
            foreach (WeaponMount agm in set.weaponOptions.Where(m => m != null && IsWeapon(m, "AGM-48")).ToList())
            {
                WeaponMount eyeball = eyeballs.Where(m => m.ammo == agm.ammo)
                    .OrderByDescending(m => Has(m.name, "line") == Has(agm.name, "line")).FirstOrDefault();
                if (eyeball == null)
                {
                    log.LogWarning("No Eyeball mount holds " + agm.ammo + " for station '" + set.name + "'");
                    continue;
                }
                if (set.weaponOptions.Contains(eyeball)) continue;
                set.weaponOptions.Add(eyeball);
                added++;
                log.LogInfo("Added " + eyeball.name + " to station '" + set.name + "'");
            }
        }
        log.LogInfo("Done, added " + added + " option(s) to the Hammerhead");
    }

    private static bool Has(string text, string part)
    {
        return text != null && text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool IsWeapon(WeaponMount mount, string name)
    {
        return Has(mount.mountName, name)
            || (mount.info != null && (Has(mount.info.weaponName, name) || Has(mount.info.shortName, name)));
    }
}

// The only Eyeball racks are external ones. Inside a weapon bay they should add
// no drag or radar signature, the same as the AGM-48 bay racks.
[HarmonyPatch]
internal static class BayStatsPatch
{
    private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(Hardpoint), "ModifyRCS");
        yield return AccessTools.Method(typeof(Hardpoint), "ModifyDrag");
    }

    private static void Prefix(Hardpoint __instance, ref float __0)
    {
        if (__instance.bayDoors == null || __instance.bayDoors.Length == 0) return;
        WeaponMount mount = __instance.GetMount().WeaponMount;
        if (mount != null && mount.name.StartsWith("AGM_scanner", StringComparison.Ordinal)) __0 = 0f;
    }
}
