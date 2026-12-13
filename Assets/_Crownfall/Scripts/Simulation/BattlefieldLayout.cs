using System;
using Crownfall.Entities;
using Crownfall.Match;
using Crownfall.Players;
using UnityEngine;
namespace Crownfall.Simulation {
 public static class BattlefieldLayout {
  public const int UnitsPerPlayer=12;
  public const float MapSize=100f;
  public static void Populate(MatchManager manager){
   if(manager==null || manager.State!=MatchState.Initializing || manager.Simulation.EntityCount!=0) throw new InvalidOperationException("Requires an empty initializing match.");
   Vector3[] corners={new Vector3(-32,0,-32),new Vector3(32,0,32),new Vector3(-32,0,32),new Vector3(32,0,-32)};
   foreach(var player in manager.Configuration.Players){
    Vector3 center=corners[player.Id.Value-1];
    manager.SpawnEntity(player.Id,EntityType.Building,center);
    for(int i=0;i<UnitsPerPlayer;i++) manager.SpawnEntity(player.Id,EntityType.Unit,center+new Vector3((i%4-1.5f)*1.8f,0,6+(i/4)*1.8f));
   }
   var random=new System.Random(manager.Configuration.MapSeed);
   for(int i=0;i<16;i++) manager.SpawnEntity(PlayerId.Neutral,EntityType.Resource,new Vector3((float)(random.NextDouble()*30-15),0,(float)(random.NextDouble()*30-15)));
  }
 }
}
