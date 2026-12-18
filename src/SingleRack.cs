using System.Linq;
using UnityEngine;

// The game has no single Eyeball rack, so build one: the AGM-48 single bay rack,
// carrying an Eyeball instead.
internal static class SingleRack
{
    private const string Name = "AGM_scanner1_single_internal";

    internal static void Register(Encyclopedia encyclopedia)
    {
        if (encyclopedia.weaponMounts.Any(m => m != null && m.name == Name)) return;

        WeaponMount agm = encyclopedia.weaponMounts.FirstOrDefault(m => m != null && m.name == "AGM1_single_internal");
        WeaponMount pair = encyclopedia.weaponMounts.FirstOrDefault(m => m != null && m.name == "AGM_scanner1_double_line");
        if (agm == null || pair == null)
        {
            HammerheadEyeballPlugin.Log.LogWarning("Source racks not found, no single Eyeball rack");
            return;
        }

        // Copies kept under an inactive parent don't run until the game spawns them.
        GameObject holder = new GameObject("HammerheadEyeballPrefabs");
        holder.SetActive(false);
        Object.DontDestroyOnLoad(holder);
        GameObject prefab = Object.Instantiate(agm.prefab, holder.transform);
        prefab.name = Name;

        MountedMissile target = prefab.GetComponentInChildren<MountedMissile>(true);
        MountedMissile source = pair.prefab.GetComponentInChildren<MountedMissile>(true);
        target.info = source.info;

        // Give it the Eyeball's model too.
        target.GetComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
        target.GetComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
        target.transform.localScale = source.transform.localScale;

        WeaponMount mount = Object.Instantiate(agm);
        mount.name = Name;
        mount.jsonKey = Name;
        mount.prefab = prefab;
        mount.info = source.info;
        mount.Initialize();

        // Append after everything the game numbered, so no existing network ID moves.
        ((INetworkDefinition)mount).LookupIndex = encyclopedia.IndexLookup.Count;
        encyclopedia.IndexLookup.Add(mount);
        encyclopedia.weaponMounts.Add(mount);
        Encyclopedia.WeaponLookup.Add(mount.jsonKey, mount);
        HammerheadEyeballPlugin.Log.LogInfo("Registered " + Name + " [" + mount.mountName + ", ammo " + mount.ammo + "]");
    }
}
