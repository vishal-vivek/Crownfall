# Crownfall — Patch 01.4B.24

Status: manually accepted on 2026-12-19 for initial RTS gameplay development. Android device validation and production polish remain pending.

## First-release asset scope

- The active medieval catalog contains 191 entries. Sheep is the only active livestock; use ANI_005_Sheep_Idle for its Idle, Walk, and Graze states. Warhorses and mounted cavalry remain active and unchanged.
- Deer, wild boar, wolf, bear, and animated fish are deferred. Wild animal combat and predator encounters are disabled in the first-release catalog. Villager fishing and fishing boats remain available.
- Cultivation is the sole farming work animation for both villagers. Harvesting entries are inactive; the original harvesting sources and prefabs remain intact. Farm resource production and future food gathering were not changed.
- The 26 deferred entries are retained in the [editor-only archive](Assets/_Crownfall/GeneratedMedieval24/Editor/DeferredFirstRelease.asset). The active catalog stores only deferred IDs, not references to archived prefabs.

## Targeted corrections

- Military grips use the imported weapon mesh, its authored handle, string or blade material regions, and the animated hand pose. The per-unit Idle, Walk, Run, and Attack clips keep their source motion with calibrated prop bindings and, where applicable, adjusted support-hand poses. Shields and mounted weapons were not changed.
- Male and female hunting use the existing archer attack retargeted onto their humanoid rigs, with the existing hunting bow. Hunt_ArcherAttack triggers one pooled visual projectile at release. The emitter exposes arrival separately from damage so future combat can own hit authority.
- In the [showcase](Assets/_Crownfall/GeneratedMedieval24/Showcase.unity), select Male_Hunting or Female_Hunting and play Hunt_ArcherAttack to shoot at the preview target. First-release listings omit deferred entries.

## Validation and rollback

- The targeted Unity smoke checked Idle/Walk/Run/Attack poses, the hunting event and arrow travel, sheep, fishing, cavalry, and deferred dependencies of the active catalog, enabled build scenes, and Resources roots. Evidence is under Library/MedievalFirstRelease. No Android device run or APK-size measurement was performed.
- The verified pre-change snapshot and independent Rollback.ps1 are at D:/Projects/CrownfallBackups/MedievalFinalAcceptance_20261219. Run the script with -Mode Verify or -Mode Restore and that directory as -BackupPath, with Unity closed for restore.

## Deferred polish

- Wildlife deformation, hunting encounters, predator AI, and animated fish presentation.
- Harvesting pose refinement, should a separate harvesting take be restored later.
- Device performance and gameplay integration: authoritative projectile hits and damage, AI encounters, farm-cycle timing, and Android acceptance.
