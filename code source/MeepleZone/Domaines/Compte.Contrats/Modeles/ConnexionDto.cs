using System;

namespace MeepleZone.Domaines.Compte.Contrats.Modeles;

public sealed record ConnexionDto(
    Guid Id,
    string Fournisseur,
    string? Courriel,
    DateTimeOffset CreeLe
);
