using MeepleZone.Systeme.Entites;

namespace MeepleZone.Systeme.Depots.Modeles;

/// <summary>
/// <paramref name="DemandeDuProprietaire"/> est la demande que le propriétaire de la photo a envoyée à la personne qui
/// regarde; <paramref name="DemandeAuProprietaire"/>, celle que cette personne lui a envoyée.
/// </summary>
public sealed record LiensPhoto(bool Amis, DemandeAmitie? DemandeDuProprietaire, DemandeAmitie? DemandeAuProprietaire);
