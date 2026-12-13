using System;
using Crownfall.Core;
using Crownfall.Players;
using UnityEngine;
namespace Crownfall.Match {
 public sealed class MatchPlayerConfiguration {
  public PlayerId Id { get; }
  public string DisplayName { get; }
  public PlayerType Type { get; }
  public int TeamId { get; }
  public Color PlayerColor { get; }
  public MatchPlayerConfiguration(PlayerId id,string displayName,PlayerType type,int teamId,Color playerColor) {
   if (!id.IsValid || string.IsNullOrWhiteSpace(displayName) || !Enum.IsDefined(typeof(PlayerType),type)) throw new ArgumentException("Invalid player configuration.");
   if(teamId<1 || teamId>GameConstants.MaxPlayers) throw new ArgumentOutOfRangeException(nameof(teamId));
   Id=id; DisplayName=displayName; Type=type; TeamId=teamId; PlayerColor=playerColor;
  }
  public PlayerState CreatePlayerState() => new PlayerState(Id,DisplayName,Type,TeamId,PlayerColor);
 }
}
