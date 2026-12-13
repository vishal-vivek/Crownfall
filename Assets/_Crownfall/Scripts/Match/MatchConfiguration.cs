using System;
using System.Collections.Generic;
using Crownfall.Core;
using Crownfall.Players;
using UnityEngine;
namespace Crownfall.Match {
 public sealed class MatchConfiguration {
  public IReadOnlyList<MatchPlayerConfiguration> Players { get; }
  public int MapSeed { get; }
  public int PlayerCount => Players.Count;
  public MatchConfiguration(IEnumerable<MatchPlayerConfiguration> players,int mapSeed) {
   if(players==null) throw new ArgumentNullException(nameof(players));
   var list=new List<MatchPlayerConfiguration>(players);
   if(list.Count<GameConstants.MinPlayers || list.Count>GameConstants.MaxPlayers) throw new ArgumentException("Requires two to four players.");
   var ids=new HashSet<PlayerId>(); var teams=new HashSet<int>();
   foreach(var player in list) { if(player==null || !ids.Add(player.Id)) throw new ArgumentException("Null player or duplicate ID."); teams.Add(player.TeamId); }
   if(teams.Count<2) throw new ArgumentException("Requires two teams.");
   Players=list.AsReadOnly(); MapSeed=mapSeed;
  }
  public static MatchConfiguration CreateOffline(int cpuOpponentCount=1,int mapSeed=12345) {
   if(cpuOpponentCount<1 || cpuOpponentCount>=GameConstants.MaxPlayers) throw new ArgumentOutOfRangeException(nameof(cpuOpponentCount));
   Color[] colors={new Color(.18f,.42f,.85f),new Color(.82f,.20f,.18f),new Color(.16f,.65f,.30f),new Color(.90f,.72f,.12f)};
   var list=new List<MatchPlayerConfiguration>();
   for(int i=0;i<=cpuOpponentCount;i++) list.Add(new MatchPlayerConfiguration(new PlayerId(i+1),i==0?"Player":$"CPU {i}",i==0?PlayerType.Human:PlayerType.CPU,i+1,colors[i]));
   return new MatchConfiguration(list,mapSeed);
  }
 }
}
