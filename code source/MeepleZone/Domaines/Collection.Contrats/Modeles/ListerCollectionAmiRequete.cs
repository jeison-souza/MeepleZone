using System;

namespace MeepleZone.Domaines.Collection.Contrats.Modeles;

public sealed record ListerCollectionAmiRequete(
    Guid AmiId,
    string? Recherche,
    int Page,
    int TaillePage,
    FiltreCollection? Filtre = null
);
