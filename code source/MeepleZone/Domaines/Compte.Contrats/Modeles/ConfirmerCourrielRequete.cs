using System;

namespace MeepleZone.Domaines.Compte.Contrats.Modeles;

/// <summary>
/// L'identifiant est celui que porte le lien de vérification, une fois sa protection retirée (ADR 0017).
/// </summary>
public sealed record ConfirmerCourrielRequete(Guid DemandeId);
