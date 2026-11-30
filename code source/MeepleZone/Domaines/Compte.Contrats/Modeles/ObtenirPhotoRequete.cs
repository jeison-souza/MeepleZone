using System;

namespace MeepleZone.Domaines.Compte.Contrats.Modeles;

/// <summary>La réponse est vide si la photo n'existe pas ou si la personne connectée ne peut pas la voir.</summary>
public sealed record ObtenirPhotoRequete(Guid PhotoId);
