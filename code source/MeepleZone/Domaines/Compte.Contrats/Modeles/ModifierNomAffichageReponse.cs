using MeepleZone.Domaines.Compte.Contrats.Enums;

namespace MeepleZone.Domaines.Compte.Contrats.Modeles;

/// <summary>Résultat de la modification; <paramref name="NomAffichage"/> est le nom enregistré (sans espaces aux extrémités), seulement quand le statut est <c>Modifie</c>.</summary>
public sealed record ModifierNomAffichageReponse(StatutModificationNomAffichage Statut, string? NomAffichage);
