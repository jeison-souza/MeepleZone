using MeepleZone.Domaines.Collection.Contrats.Enums;
using System.Collections.Generic;

namespace MeepleZone.Domaines.Collection.Contrats.Modeles;

/// <summary>
/// Le nom de l'ami est vide et la liste ne contient rien quand la collection est indisponible.
/// </summary>
public sealed record ListerCollectionAmiReponse(
    StatutCollectionAmi Statut,
    string? NomAmi,
    IReadOnlyList<ItemCollectionDto> Items,
    int Total
);
