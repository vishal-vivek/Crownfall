using UnityEngine;
using System;
using System.Collections.Generic;
namespace Crownfall.Presentation {
public sealed class MedievalAssetCatalog : ScriptableObject {
 [Serializable] public class Entry {
  public string id;
  public GameObject prefab;
  public string category;
  public string finishedBuildingId;
  public string[] animationStates = Array.Empty<string>();
  public float previewGroundHeight;
  public string attackState;
  public float attackReleaseSeconds;
 }
 public List<Entry> entries = new List<Entry>();
 public Material[] factionMaterials = Array.Empty<Material>();
 public string[] mixedArmyIds = Array.Empty<string>();
 public bool firstRelease;
 public string[] deferredAssetIds = Array.Empty<string>();
 public const string FirstReleaseLivestock = "ANI_005_Sheep_Idle";
 public bool WildAnimalCombatEnabled => !firstRelease;
 public bool PredatorEncountersEnabled => !firstRelease;
 public bool IsAvailable(string id) => !firstRelease || Array.IndexOf(deferredAssetIds,id)<0;
 public GameObject Find(string id) {
  if (!IsAvailable(id)) return null;
  var e=entries.Find(x=>x.id==id);
  return e==null?null:e.prefab;
 }
 public GameObject FindFarmingWork(bool female) => Find(female?"Female_Cultivation":"Male_Cultivation");

 public void ApplyFaction(GameObject instance, int faction)
 {
  if (!instance || factionMaterials == null || faction < 0 || faction >= factionMaterials.Length) return;
  var replacement = factionMaterials[faction];
  if (!replacement) return;
  foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
  {
   var materials = renderer.sharedMaterials;
   bool changed = false;
   for (int i = 0; i < materials.Length; i++)
   {
    var material = materials[i];
    if (!material || material == replacement) continue;
    string name = material.name;
    if (Array.IndexOf(factionMaterials, material) < 0 && !IsFactionRegion(name) &&
        !renderer.name.StartsWith("CanvasSail", StringComparison.Ordinal) &&
        renderer.name!="FactionBanner" && renderer.name!="FactionBanner_V2Mesh" &&
        !renderer.name.StartsWith("FactionBanner.", StringComparison.Ordinal)) continue;
    materials[i] = replacement;
    changed = true;
   }
   if (changed) renderer.sharedMaterials = materials;
  }
 }

 public static bool IsFactionRegion(string name) =>
    name.StartsWith("CF_TeamColor", StringComparison.Ordinal) ||
    name.StartsWith("CF_V3_Flag_Red", StringComparison.Ordinal) ||
    name.StartsWith("CF_V3_Flag_Blue", StringComparison.Ordinal) ||
    name.StartsWith("CF_V3_Flag_Green", StringComparison.Ordinal) ||
    name.StartsWith("CF_V3_Flag_Yellow", StringComparison.Ordinal) ||
    name.StartsWith("CF_RoyalBanner_Red", StringComparison.OrdinalIgnoreCase) ||
    name.StartsWith("CF_RoyalBanner_Blue", StringComparison.OrdinalIgnoreCase) ||
    name.StartsWith("CF_RoyalBanner_Green", StringComparison.OrdinalIgnoreCase) ||
    name.StartsWith("CF_RoyalBanner_Yellow", StringComparison.OrdinalIgnoreCase) ||
    name.StartsWith("CF_RoyalSail_", StringComparison.Ordinal) ||
    name.StartsWith("CF_MAT_013_Faction", StringComparison.Ordinal) ||
    name.StartsWith("CF_MAT_014_Faction", StringComparison.Ordinal) ||
    name.StartsWith("CF_MAT_015_Faction", StringComparison.Ordinal) ||
    name.StartsWith("CF_MAT_016_Faction", StringComparison.Ordinal) ||
    name.StartsWith("CF_FactionFabric", StringComparison.Ordinal) ||
    name.StartsWith("CF_NavalSail", StringComparison.Ordinal);
}
}
